using Microsoft.AspNetCore.Mvc;
using OmniAI.Core.Interfaces;
using OmniAI.Gateway.Services;

namespace OmniAI.Gateway.Controllers;

/// <summary>
/// Chat completions API controller (OpenAI compatible)
/// </summary>
[ApiController]
[Route("v1/chat")]
public class ChatController : ControllerBase
{
    private readonly GatewayService _gatewayService;
    private readonly IApiKeyService _apiKeyService;

    public ChatController(GatewayService gatewayService, IApiKeyService apiKeyService)
    {
        _gatewayService = gatewayService;
        _apiKeyService = apiKeyService;
    }

    /// <summary>
    /// Create a chat completion (non-streaming)
    /// </summary>
    [HttpPost("completions")]
    public async Task<ActionResult<ChatCompletionResponse>> CreateChatCompletion(
        [FromBody] ChatCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        var apiKey = ExtractApiKey();
        if (string.IsNullOrEmpty(apiKey))
        {
            return Unauthorized(new { error = new { message = "API key required", type = "invalid_request_error" } });
        }

        try
        {
            var response = await _gatewayService.HandleChatCompletionAsync(HttpContext, request, apiKey, cancellationToken);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = new { message = ex.Message, type = "invalid_request_error" } });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(503, new { error = new { message = ex.Message, type = "service_unavailable" } });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Create a streaming chat completion
    /// </summary>
    [HttpPost("completions/stream")]
    public async Task CreateChatCompletionStream(
        [FromBody] ChatCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        var apiKey = ExtractApiKey();
        if (string.IsNullOrEmpty(apiKey))
        {
            HttpContext.Response.StatusCode = 401;
            await HttpContext.Response.WriteAsJsonAsync(new { error = new { message = "API key required", type = "invalid_request_error" } }, cancellationToken);
            return;
        }

        request.Stream = true;
        HttpContext.Response.ContentType = "text/event-stream";
        HttpContext.Response.Headers["Cache-Control"] = "no-cache";
        HttpContext.Response.Headers["Connection"] = "keep-alive";

        try
        {
            await foreach (var chunk in _gatewayService.HandleChatCompletionStreamAsync(HttpContext, request, apiKey, cancellationToken))
            {
                var json = System.Text.Json.JsonSerializer.Serialize(chunk, new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                });
                
                await HttpContext.Response.WriteAsync($"data: {json}\n\n", cancellationToken);
                await HttpContext.Response.Body.FlushAsync(cancellationToken);
            }

            await HttpContext.Response.WriteAsync("data: [DONE]\n\n", cancellationToken);
        }
        catch (UnauthorizedAccessException ex)
        {
            HttpContext.Response.StatusCode = 401;
            var json = System.Text.Json.JsonSerializer.Serialize(new { error = new { message = ex.Message, type = "invalid_request_error" } });
            await HttpContext.Response.WriteAsync($"data: {json}\n\n", cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            HttpContext.Response.StatusCode = 503;
            var json = System.Text.Json.JsonSerializer.Serialize(new { error = new { message = ex.Message, type = "service_unavailable" } });
            await HttpContext.Response.WriteAsync($"data: {json}\n\n", cancellationToken);
        }
        catch (Exception ex)
        {
            HttpContext.Response.StatusCode = 500;
            var json = System.Text.Json.JsonSerializer.Serialize(new { error = new { message = ex.Message, type = "internal_error" } });
            await HttpContext.Response.WriteAsync($"data: {json}\n\n", cancellationToken);
        }
    }

    private string? ExtractApiKey()
    {
        // Check Authorization header
        if (HttpContext.Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            var authValue = authHeader.FirstOrDefault();
            if (!string.IsNullOrEmpty(authValue) && authValue.StartsWith("Bearer "))
            {
                return authValue.Substring("Bearer ".Length).Trim();
            }
        }

        // Check API key header (alternative)
        if (HttpContext.Request.Headers.TryGetValue("X-API-Key", out var apiKeyHeader))
        {
            return apiKeyHeader.FirstOrDefault();
        }

        // Check query parameter (less secure, for testing)
        if (HttpContext.Request.Query.TryGetValue("api_key", out var queryKey))
        {
            return queryKey.FirstOrDefault();
        }

        return null;
    }
}