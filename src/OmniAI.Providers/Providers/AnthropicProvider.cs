using System.Net.Http.Headers;
using System.Text.Json;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;

namespace OmniAI.Providers.Providers;

/// <summary>
/// Anthropic provider implementation (Claude models)
/// </summary>
public class AnthropicProvider : AIProviderBase
{
    public override ProviderType ProviderType => ProviderType.Anthropic;
    public override string Name => "Anthropic";
    public override string BaseUrl => ProviderConfig.BaseUrl;

    public AnthropicProvider(HttpClient httpClient, Provider providerConfig, ICryptoService cryptoService) : base(httpClient, providerConfig, cryptoService)
    {
    }

    protected override void ConfigureHttpClient()
    {
        base.ConfigureHttpClient();
        HttpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        HttpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    }

    protected override void AddAuthentication(HttpRequestMessage request)
    {
        var apiKey = GetApiKey();
        if (!string.IsNullOrEmpty(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }
    }

    public override async Task<IReadOnlyList<Model>> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        // Anthropic doesn't have a public model listing endpoint, return common Claude models
        return new List<Model>
        {
            new Model
            {
                Name = "Claude 3 Opus",
                ModelId = "claude-3-opus-20240229",
                ProviderId = ProviderConfig.Id,
                Type = ModelType.Chat,
                IsEnabled = true,
                SupportsStreaming = true,
                SupportsFunctions = true,
                SupportsVision = false,
                SupportsJsonMode = false,
                ContextWindow = 200000,
                MaxOutputTokens = 4096,
                Capabilities = new Dictionary<string, object>
                {
                    ["supports_streaming"] = true,
                    ["supports_functions"] = true,
                    ["supports_vision"] = false
                }
            },
            new Model
            {
                Name = "Claude 3 Sonnet",
                ModelId = "claude-3-sonnet-20240229",
                ProviderId = ProviderConfig.Id,
                Type = ModelType.Chat,
                IsEnabled = true,
                SupportsStreaming = true,
                SupportsFunctions = true,
                SupportsVision = false,
                SupportsJsonMode = false,
                ContextWindow = 200000,
                MaxOutputTokens = 4096,
                Capabilities = new Dictionary<string, object>
                {
                    ["supports_streaming"] = true,
                    ["supports_functions"] = true,
                    ["supports_vision"] = false
                }
            },
            new Model
            {
                Name = "Claude 3 Haiku",
                ModelId = "claude-3-haiku-20240307",
                ProviderId = ProviderConfig.Id,
                Type = ModelType.Chat,
                IsEnabled = true,
                SupportsStreaming = true,
                SupportsFunctions = false,
                SupportsVision = false,
                SupportsJsonMode = false,
                ContextWindow = 200000,
                MaxOutputTokens = 4096,
                Capabilities = new Dictionary<string, object>
                {
                    ["supports_streaming"] = true,
                    ["supports_functions"] = false,
                    ["supports_vision"] = false
                }
            }
        } as IReadOnlyList<Model>;
    }

    public override async Task<ChatCompletionResponse> CreateChatCompletionAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default)
    {
        var anthropicRequest = MapToAnthropicRequest(request);
        var json = JsonSerializer.Serialize(anthropicRequest, JsonOptions);

        var endpoint = $"{ProviderConfig.BaseUrl}/v1/messages";
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
        AddAuthentication(httpRequest);

        var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var anthropicResponse = JsonSerializer.Deserialize<AnthropicChatCompletionResponse>(responseJson, JsonOptions);

        return MapFromAnthropicResponse(anthropicResponse!, request.Model);
    }

    public override async IAsyncEnumerable<ChatCompletionStreamResponse> CreateChatCompletionStreamAsync(ChatCompletionRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var anthropicRequest = MapToAnthropicRequest(request);
        anthropicRequest.Stream = true;
        var json = JsonSerializer.Serialize(anthropicRequest, JsonOptions);

        var endpoint = $"{ProviderConfig.BaseUrl}/v1/messages";
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
        AddAuthentication(httpRequest);

        var response = await HttpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new System.IO.StreamReader(stream);

        while (await reader.ReadLineAsync(cancellationToken) is { } line && !cancellationToken.IsCancellationRequested)
        {
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: "))
                continue;

            var data = line.Substring(6);
            if (data == "[DONE]")
                yield break;

            ChatCompletionStreamResponse? chunkResponse = null;
            try
            {
                var chunk = JsonSerializer.Deserialize<AnthropicChatCompletionStreamResponse>(data, JsonOptions);
                if (chunk != null)
                {
                    chunkResponse = MapFromAnthropicStreamResponse(chunk, request.Model);
                }
            }
            catch
            {
                // Skip malformed chunks
            }

            if (chunkResponse != null)
            {
                yield return chunkResponse;
            }
        }
    }

    private AnthropicChatCompletionRequest MapToAnthropicRequest(ChatCompletionRequest request)
    {
        var messages = new List<AnthropicMessage>();
        string? systemPrompt = null;
        
        foreach (var msg in request.Messages)
        {
            if (msg.Role == "system")
            {
                systemPrompt = msg.Content;
            }
            else
            {
                messages.Add(new AnthropicMessage
                {
                    Role = msg.Role == "assistant" ? "assistant" : "user",
                    Content = msg.Content
                });
            }
        }

        return new AnthropicChatCompletionRequest
        {
            Model = request.Model,
            MaxTokens = request.MaxTokens,
            Temperature = request.Temperature,
            TopP = request.TopP,
            Stream = request.Stream,
            Messages = messages,
            System = systemPrompt,
            StopSequences = request.Stop?.ToList()
        };
    }

    private ChatCompletionResponse MapFromAnthropicResponse(AnthropicChatCompletionResponse response, string model)
    {
        var message = response.Content?.Text ?? "No response";

        return new ChatCompletionResponse
        {
            Id = Guid.NewGuid().ToString(),
            Object = "chat.completion",
            Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Model = model,
            Choices = new[]
            {
                new ChatChoice
                {
                    Index = 0,
                    Message = new ChatMessage
                    {
                        Role = "assistant",
                        Content = message
                    },
                    FinishReason = response.StopSequence != null ? "stop" : null
                }
            },
            Usage = new Core.Interfaces.Usage
            {
                PromptTokens = response.Usage?.InputTokens ?? 0,
                CompletionTokens = response.Usage?.OutputTokens ?? 0,
                TotalTokens = (response.Usage?.InputTokens ?? 0) + (response.Usage?.OutputTokens ?? 0)
            }
        };
    }

    private ChatCompletionStreamResponse MapFromAnthropicStreamResponse(AnthropicChatCompletionStreamResponse response, string model)
    {
        var text = response.Content?.Text ?? "";

        return new ChatCompletionStreamResponse
        {
            Id = Guid.NewGuid().ToString(),
            Object = "chat.completion.chunk",
            Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Model = model,
            Choices = new[]
            {
                new ChatStreamChoice
                {
                    Index = 0,
                    Delta = new Core.Interfaces.ChatDelta
                    {
                        Role = "assistant",
                        Content = text
                    },
                    FinishReason = response.StopSequence != null ? "stop" : null
                }
            }
        };
    }

    // DTOs for Anthropic API
    private record AnthropicChatCompletionResponse(string Id, string? Type, string? Model, Usage? Usage, Content? Content, string? StopSequence);

    private record Usage
    {
        public long? InputTokens { get; set; }
        public long? OutputTokens { get; set; }
    };

    private record Content(string? Role, string? Text);

    private record AnthropicChatCompletionStreamResponse(string? Id, string? Type, string? Model, Usage? Usage, Content? Content, string? StopSequence);

    private record AnthropicChatCompletionRequest
    {
        public string Model { get; set; } = string.Empty;
        public int? MaxTokens { get; set; }
        public double? Temperature { get; set; }
        public double? TopP { get; set; }
        public bool Stream { get; set; }
        public List<AnthropicMessage> Messages { get; set; } = new();
        public string? System { get; set; }
        public List<string>? StopSequences { get; set; }
    }

    private record AnthropicMessage
    {
        public string Role { get; init; } = string.Empty;
        public string? Content { get; init; }
    }
}