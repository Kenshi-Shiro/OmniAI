using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OmniAI.Application.Services;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Providers.Providers;

// Use namespace alias to resolve ambiguous RoutingResult
using RoutingResult = OmniAI.Application.Services.RoutingResult;

namespace OmniAI.Gateway.Services;

/// <summary>
/// Main gateway service handling API requests
/// </summary>
public class GatewayService : IGatewayService
{
    private readonly OmniAI.Core.Interfaces.IApiKeyService _apiKeyService;
    private readonly OmniAI.Core.Interfaces.IProviderService _providerService;
    private readonly OmniAI.Application.Services.IRoutingService _routingService;
    private readonly IProviderFactory _providerFactory;
    private readonly IRequestLogRepository _requestLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<GatewayService> _logger;
    private readonly GatewaySettings _settings;

    private bool _isRunning;
    private int _port;
    private string _host = "localhost";
    private CancellationTokenSource? _cancellationTokenSource;

    public bool IsRunning => _isRunning;
    public string BaseUrl => $"http://{_host}:{_port}";
    public int Port => _port;

    public GatewayService(
        OmniAI.Core.Interfaces.IApiKeyService apiKeyService,
        OmniAI.Core.Interfaces.IProviderService providerService,
        OmniAI.Application.Services.IRoutingService routingService,
        IProviderFactory providerFactory,
        IRequestLogRepository requestLogRepository,
        IUnitOfWork unitOfWork,
        ILogger<GatewayService> logger,
        GatewaySettings settings)
    {
        _apiKeyService = apiKeyService;
        _providerService = providerService;
        _routingService = routingService;
        _providerFactory = providerFactory;
        _requestLogRepository = requestLogRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _settings = settings;
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_isRunning)
            return;

        _port = _settings.Port;
        _host = _settings.Host;
        _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _isRunning = true;

        _logger.LogInformation("Gateway started on {BaseUrl}", BaseUrl);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (!_isRunning)
            return;

        _isRunning = false;
        _cancellationTokenSource?.Cancel();
        _logger.LogInformation("Gateway stopped");
    }

    public async Task ReloadConfigurationAsync(CancellationToken cancellationToken = default)
    {
        // Reload providers, models, routing rules
        _logger.LogInformation("Gateway configuration reloaded");
    }

    public async Task<GatewayStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        // This would typically come from a metrics collector
        return new GatewayStats
        {
            IsRunning = _isRunning,
            Port = _port,
            Host = _host,
            StartedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Handle chat completions request
    /// </summary>
    public async Task<ChatCompletionResponse> HandleChatCompletionAsync(
        HttpContext context,
        ChatCompletionRequest request,
        string apiKey,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString();
        
        try
        {
            // Validate API key
            var validatedKey = await _apiKeyService.ValidateApiKeyAsync(apiKey, cancellationToken);
            if (validatedKey == null)
            {
                await LogRequestAsync(requestId, apiKey, request.Model, 401, 0, 0, stopwatch.Elapsed, "Invalid API key", cancellationToken);
                throw new UnauthorizedAccessException("Invalid API key");
            }

            // Check model/provider permissions
            var modelAllowed = await _apiKeyService.IsModelAllowedAsync(validatedKey.Id, request.Model, cancellationToken);
            if (!modelAllowed)
            {
                await LogRequestAsync(requestId, validatedKey.Id.ToString(), request.Model, 403, 0, 0, stopwatch.Elapsed, "Model not allowed for this API key", cancellationToken);
                throw new UnauthorizedAccessException("Model not allowed for this API key");
            }

            // Route request
            var routingRequest = new OmniAI.Application.Services.RoutingRequest
            {
                Model = request.Model,
                UserId = request.User,
                ApiKeyId = validatedKey.Id.ToString(),
                Temperature = request.Temperature,
                MaxTokens = request.MaxTokens
            };

            var routingResult = await _routingService.RouteWithFallbackAsync(routingRequest, cancellationToken);
            if (!routingResult.Success || routingResult.Provider == null)
            {
                await LogRequestAsync(requestId, validatedKey.Id.ToString(), request.Model, 503, 0, 0, stopwatch.Elapsed, routingResult.ErrorMessage ?? "No provider available", cancellationToken);
                throw new InvalidOperationException(routingResult.ErrorMessage ?? "No provider available for the requested model");
            }

            // Create provider instance
            var provider = _providerFactory.CreateProvider(routingResult.Provider);
            
            // Execute request with fallback
            ChatCompletionResponse? response = null;
            var providersToTry = new List<Provider> { routingResult.Provider };
            
            if (routingResult.FallbackProviders.Any())
            {
                var fallbackProviders = await _providerService.GetAllProvidersAsync(cancellationToken);
                providersToTry.AddRange(fallbackProviders.Where(p => routingResult.FallbackProviders.Contains(p.Id)));
            }

            Exception? lastException = null;
            RoutingResult finalRoutingResult = routingResult;
            foreach (var p in providersToTry)
            {
                try
                {
                    var aiProvider = _providerFactory.CreateProvider(p);
                    response = await aiProvider.CreateChatCompletionAsync(request, cancellationToken);
                    finalRoutingResult = finalRoutingResult with
                    {
                        ProviderId = p.Id,
                        Provider = p
                    };
                    break;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    _logger.LogWarning(ex, "Provider {ProviderId} failed, trying fallback", p.Id);
                    continue;
                }
            }

            if (response == null)
            {
                throw lastException ?? new InvalidOperationException("All providers failed");
            }

            stopwatch.Stop();
            
            // Use finalRoutingResult for logging
            routingResult = finalRoutingResult;

            // Update usage stats
            await _apiKeyService.GetUsageStatsAsync(validatedKey.Id, cancellationToken);

            // Log successful request
            await LogRequestAsync(
                requestId, 
                validatedKey.Id.ToString(), 
                request.Model, 
                200, 
                response.Usage.PromptTokens, 
                response.Usage.CompletionTokens, 
                stopwatch.Elapsed, 
                null, 
                cancellationToken);

            // Add gateway metadata
            response.Id = requestId;
            response.Model = routingResult.ModelId ?? request.Model;

            return response;
        }
        catch (Exception ex) when (ex is not UnauthorizedAccessException and not InvalidOperationException)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Error handling chat completion");
            
            await LogRequestAsync(requestId, apiKey, request.Model, 500, 0, 0, stopwatch.Elapsed, ex.Message, cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Handle streaming chat completions request
    /// </summary>
    public async IAsyncEnumerable<ChatCompletionStreamResponse> HandleChatCompletionStreamAsync(
        HttpContext context,
        ChatCompletionRequest request,
        string apiKey,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString();
        
        // Validate API key
        var validatedKey = await _apiKeyService.ValidateApiKeyAsync(apiKey, cancellationToken);
        if (validatedKey == null)
        {
            await LogRequestAsync(requestId, apiKey, request.Model, 401, 0, 0, stopwatch.Elapsed, "Invalid API key", cancellationToken);
            throw new UnauthorizedAccessException("Invalid API key");
        }

        // Check model permissions
        var modelAllowed = await _apiKeyService.IsModelAllowedAsync(validatedKey.Id, request.Model, cancellationToken);
        if (!modelAllowed)
        {
            await LogRequestAsync(requestId, validatedKey.Id.ToString(), request.Model, 403, 0, 0, stopwatch.Elapsed, "Model not allowed", cancellationToken);
            throw new UnauthorizedAccessException("Model not allowed for this API key");
        }

        // Route request
        var routingRequest = new OmniAI.Application.Services.RoutingRequest
        {
            Model = request.Model,
            UserId = request.User,
            ApiKeyId = validatedKey.Id.ToString(),
            Temperature = request.Temperature,
            MaxTokens = request.MaxTokens
        };

        var routingResult = await _routingService.RouteWithFallbackAsync(routingRequest, cancellationToken);
        if (!routingResult.Success || routingResult.Provider == null)
        {
            await LogRequestAsync(requestId, validatedKey.Id.ToString(), request.Model, 503, 0, 0, stopwatch.Elapsed, routingResult.ErrorMessage ?? "No provider available", cancellationToken);
            throw new InvalidOperationException(routingResult.ErrorMessage ?? "No provider available");
        }

        // Create provider instance
        var provider = _providerFactory.CreateProvider(routingResult.Provider);
        
        long totalPromptTokens = 0;
        long totalCompletionTokens = 0;
        bool firstChunk = true;
        Exception? streamException = null;

        // Stream chunks - no try-catch around yield
        await foreach (var chunk in provider.CreateChatCompletionStreamAsync(request, cancellationToken))
        {
            if (firstChunk)
            {
                chunk.Id = requestId;
                chunk.Model = routingResult.ModelId ?? request.Model;
                firstChunk = false;
            }

            // Track usage from chunks if available
            if (chunk.Choices.Any() && chunk.Choices.First().FinishReason != null)
            {
                // Last chunk, log the request
                stopwatch.Stop();
                await LogRequestAsync(
                    requestId, 
                    validatedKey.Id.ToString(), 
                    request.Model, 
                    200, 
                    totalPromptTokens, 
                    totalCompletionTokens, 
                    stopwatch.Elapsed, 
                    null, 
                    cancellationToken);
            }

            yield return chunk;
        }

        // Handle exceptions after the iterator completes
        if (streamException != null)
        {
            stopwatch.Stop();
            _logger.LogError(streamException, "Error handling streaming chat completion");
            await LogRequestAsync(requestId, apiKey, request.Model, 500, 0, 0, stopwatch.Elapsed, streamException.Message, cancellationToken);
            throw streamException;
        }
    }

    /// <summary>
    /// Handle embeddings request
    /// </summary>
    public async Task<EmbeddingResponse> HandleEmbeddingsAsync(
        HttpContext context,
        EmbeddingRequest request,
        string apiKey,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString();
        
        try
        {
            // Validate API key
            var validatedKey = await _apiKeyService.ValidateApiKeyAsync(apiKey, cancellationToken);
            if (validatedKey == null)
            {
                await LogRequestAsync(requestId, apiKey, request.Model, 401, 0, 0, stopwatch.Elapsed, "Invalid API key", cancellationToken);
                throw new UnauthorizedAccessException("Invalid API key");
            }

            // Route request (simplified for embeddings)
            var routingRequest = new OmniAI.Application.Services.RoutingRequest
            {
                Model = request.Model,
                ApiKeyId = validatedKey.Id.ToString()
            };

            var routingResult = await _routingService.RouteAsync(routingRequest, cancellationToken);
            if (!routingResult.Success || routingResult.Provider == null)
            {
                await LogRequestAsync(requestId, validatedKey.Id.ToString(), request.Model, 503, 0, 0, stopwatch.Elapsed, routingResult.ErrorMessage ?? "No provider available", cancellationToken);
                throw new InvalidOperationException(routingResult.ErrorMessage ?? "No provider available");
            }

            // Create provider instance
            var provider = _providerFactory.CreateProvider(routingResult.Provider);
            var response = await provider.CreateEmbeddingsAsync(request, cancellationToken);

            stopwatch.Stop();

            await LogRequestAsync(
                requestId, 
                validatedKey.Id.ToString(), 
                request.Model, 
                200, 
                response.Usage.PromptTokens, 
                0, 
                stopwatch.Elapsed, 
                null, 
                cancellationToken);

            return response;
        }
        catch (Exception ex) when (ex is not UnauthorizedAccessException and not InvalidOperationException)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Error handling embeddings");
            await LogRequestAsync(requestId, apiKey, request.Model, 500, 0, 0, stopwatch.Elapsed, ex.Message, cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Handle list models request
    /// </summary>
    public async Task<ModelsListResponse> HandleListModelsAsync(
        string apiKey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validatedKey = await _apiKeyService.ValidateApiKeyAsync(apiKey, cancellationToken);
            if (validatedKey == null)
                throw new UnauthorizedAccessException("Invalid API key");

            var providers = await _providerService.GetEnabledProvidersAsync(cancellationToken);
            var allModels = new List<ModelInfo>();

            foreach (var provider in providers)
            {
                var models = await _providerService.GetProviderModelsAsync(provider.Id, cancellationToken);
                foreach (var model in models.Where(m => m.IsEnabled))
                {
                    var allowed = await _apiKeyService.IsModelAllowedAsync(validatedKey.Id, model.ModelId, cancellationToken);
                    if (allowed)
                    {
                        allModels.Add(new ModelInfo
                        {
                            Id = model.ModelId,
                            Object = "model",
                            Created = ((DateTimeOffset)model.CreatedAt).ToUnixTimeSeconds(),
                            OwnedBy = provider.Name,
                            Provider = provider.Name,
                            ProviderType = provider.Type.ToString(),
                            ContextWindow = model.ContextWindow,
                            MaxOutputTokens = model.MaxOutputTokens,
                            SupportsStreaming = model.SupportsStreaming,
                            SupportsFunctions = model.SupportsFunctions,
                            SupportsVision = model.SupportsVision,
                            SupportsJsonMode = model.SupportsJsonMode
                        });
                    }
                }
            }

            return new ModelsListResponse
            {
                Object = "list",
                Data = allModels
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing models");
            throw;
        }
    }

    /// <summary>
    /// Handle retrieve model request
    /// </summary>
    public async Task<ModelInfo?> HandleRetrieveModelAsync(
        string modelId,
        string apiKey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validatedKey = await _apiKeyService.ValidateApiKeyAsync(apiKey, cancellationToken);
            if (validatedKey == null)
                throw new UnauthorizedAccessException("Invalid API key");

            var providers = await _providerService.GetEnabledProvidersAsync(cancellationToken);
            
            foreach (var provider in providers)
            {
                var models = await _providerService.GetProviderModelsAsync(provider.Id, cancellationToken);
                var model = models.FirstOrDefault(m => m.ModelId.Equals(modelId, StringComparison.OrdinalIgnoreCase) && m.IsEnabled);
                
                if (model != null)
                {
                    var allowed = await _apiKeyService.IsModelAllowedAsync(validatedKey.Id, model.ModelId, cancellationToken);
                    if (!allowed)
                        return null;

                    return new ModelInfo
                    {
                        Id = model.ModelId,
                        Object = "model",
                        Created = ((DateTimeOffset)model.CreatedAt).ToUnixTimeSeconds(),
                        OwnedBy = provider.Name,
                        Provider = provider.Name,
                        ProviderType = provider.Type.ToString(),
                        ContextWindow = model.ContextWindow,
                        MaxOutputTokens = model.MaxOutputTokens,
                        SupportsStreaming = model.SupportsStreaming,
                        SupportsFunctions = model.SupportsFunctions,
                        SupportsVision = model.SupportsVision,
                        SupportsJsonMode = model.SupportsJsonMode
                    };
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving model {ModelId}", modelId);
            throw;
        }
    }

    private async Task LogRequestAsync(
        string requestId,
        string apiKeyId,
        string model,
        int statusCode,
        long promptTokens,
        long completionTokens,
        TimeSpan latency,
        string? errorMessage,
        CancellationToken cancellationToken)
    {
        var log = new RequestLog
        {
            RequestId = requestId,
            ApiKeyId = Guid.TryParse(apiKeyId, out var keyId) ? keyId : null,
            Model = model,
            StatusCode = statusCode,
            PromptTokens = promptTokens,
            CompletionTokens = completionTokens,
            TotalTokens = promptTokens + completionTokens,
            LatencyMs = (long)latency.TotalMilliseconds,
            ErrorMessage = errorMessage,
            Timestamp = DateTime.UtcNow
        };

        await _requestLogRepository.AddAsync(log, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// Gateway settings
/// </summary>
public class GatewaySettings
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5000;
    public bool EnableCors { get; set; } = true;
    public bool EnableSwagger { get; set; } = true;
    public string CorsPolicyName { get; set; } = "AllowAll";
}

/// <summary>
/// Models list response
/// </summary>
public record ModelsListResponse
{
    public string Object { get; init; } = "list";
    public List<ModelInfo> Data { get; init; } = new();
}

/// <summary>
/// Model info for API responses
/// </summary>
public record ModelInfo
{
    public string Id { get; init; } = string.Empty;
    public string Object { get; init; } = "model";
    public long Created { get; init; }
    public string OwnedBy { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
    public string ProviderType { get; init; } = string.Empty;
    public int ContextWindow { get; init; }
    public int MaxOutputTokens { get; init; }
    public bool SupportsStreaming { get; init; }
    public bool SupportsFunctions { get; init; }
    public bool SupportsVision { get; init; }
    public bool SupportsJsonMode { get; init; }
}