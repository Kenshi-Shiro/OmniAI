using System.Net.Http.Headers;
using System.Text.Json;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;

namespace OmniAI.Providers.Providers;

/// <summary>
/// Custom/OpenAI-compatible provider implementation (Ollama, LM Studio, LocalAI, etc.)
/// </summary>
public class CustomProvider : AIProviderBase
{
    public override ProviderType ProviderType => ProviderType.Custom;
    public override string Name => ProviderConfig.Name;
    public override string BaseUrl => ProviderConfig.BaseUrl;

    public CustomProvider(HttpClient httpClient, Provider providerConfig, ICryptoService cryptoService) 
        : base(httpClient, providerConfig, cryptoService)
    {
    }

    protected override void ConfigureHttpClient()
    {
        base.ConfigureHttpClient();
        HttpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public override async Task<IReadOnlyList<Model>> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        // Try multiple common endpoints for model listing
        var endpoints = new[]
        {
            "/api/models",
            "/v1/models",
            "/models"
        };

        foreach (var endpoint in endpoints)
        {
            try
            {
                var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
                AddAuthentication(request);

                var response = await HttpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    continue;

                var json = await response.Content.ReadAsStringAsync(cancellationToken);
                var modelsResponse = JsonSerializer.Deserialize<CustomModelsResponse>(json, JsonOptions);

                if (modelsResponse?.Data != null)
                {
                    return modelsResponse.Data.Select(m => new Model
                    {
                        Name = m.Name,
                        ModelId = m.Id,
                        ProviderId = ProviderConfig.Id,
                        Type = ModelType.Chat,
                        IsEnabled = true,
                        SupportsStreaming = true,
                        SupportsFunctions = false,
                        SupportsVision = false,
                        SupportsJsonMode = false,
                        ContextWindow = 4096,
                        MaxOutputTokens = 4096,
                        Capabilities = new Dictionary<string, object>
                        {
                            ["supports_streaming"] = true,
                            ["supports_functions"] = false,
                            ["supports_vision"] = false
                        }
                    }).ToList() as IReadOnlyList<Model>;
                }
            }
            catch
            {
                // Try next endpoint
            }
        }

        // Return empty list if no endpoint works
        return new List<Model>();
    }

    public override async Task<ChatCompletionResponse> CreateChatCompletionAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default)
    {
        var openAIRequest = MapToOpenAIRequest(request);
        var json = JsonSerializer.Serialize(openAIRequest, JsonOptions);

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/v1/chat/completions")
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
        AddAuthentication(httpRequest);

        var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var openAIResponse = JsonSerializer.Deserialize<OpenAIChatCompletionResponse>(responseJson, JsonOptions);

        return MapFromOpenAIResponse(openAIResponse!);
    }

    public override async IAsyncEnumerable<ChatCompletionStreamResponse> CreateChatCompletionStreamAsync(ChatCompletionRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var openAIRequest = MapToOpenAIRequest(request);
        openAIRequest.Stream = true;
        var json = JsonSerializer.Serialize(openAIRequest, JsonOptions);

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/v1/chat/completions")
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
                var chunk = JsonSerializer.Deserialize<OpenAIChatCompletionStreamResponse>(data, JsonOptions);
                if (chunk != null)
                {
                    chunkResponse = MapFromOpenAIStreamResponse(chunk);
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

    private OpenAIChatCompletionRequest MapToOpenAIRequest(ChatCompletionRequest request)
    {
        return new OpenAIChatCompletionRequest
        {
            Model = request.Model,
            Messages = request.Messages.Select(m => new OpenAIChatMessage
            {
                Role = m.Role,
                Content = m.Content,
                Name = m.Name,
                ToolCalls = m.ToolCalls?.Select(tc => new OpenAIToolCall
                {
                    Id = tc.Id,
                    Type = tc.Type,
                    Function = new OpenAIFunctionCall
                    {
                        Name = tc.Function.Name,
                        Arguments = tc.Function.Arguments
                    }
                }).ToList(),
                ToolCallId = m.ToolCallId
            }).ToList(),
            Temperature = request.Temperature,
            MaxTokens = request.MaxTokens,
            TopP = request.TopP,
            N = request.N,
            Stream = request.Stream,
            Stop = request.Stop?.ToList(),
            Tools = request.Tools?.Select(t => new OpenAITool
            {
                Type = "function",
                Function = new OpenAIFunction
                {
                    Name = t.Key,
                    Description = t.Value?.ToString() ?? "",
                    Parameters = JsonSerializer.Deserialize<JsonElement>(t.Value?.ToString() ?? "{}")
                }
            }).ToList(),
            ToolChoice = request.ToolChoice,
            LogProbs = request.LogProbs,
            TopLogProbs = request.TopLogProbs,
            User = request.User
        };
    }

    private ChatCompletionResponse MapFromOpenAIResponse(OpenAIChatCompletionResponse response)
    {
        return new ChatCompletionResponse
        {
            Id = response.Id,
            Object = response.Object,
            Created = response.Created,
            Model = response.Model,
            Choices = response.Choices.Select(c => new ChatChoice
            {
                Index = c.Index,
                Message = new ChatMessage
                {
                    Role = c.Message.Role,
                    Content = c.Message.Content,
                    ToolCalls = c.Message.ToolCalls?.Select(tc => new ToolCall
                    {
                        Id = tc.Id,
                        Type = tc.Type,
                        Function = new FunctionCall
                        {
                            Name = tc.Function.Name,
                            Arguments = tc.Function.Arguments
                        }
                    }).ToList()
                },
                FinishReason = c.FinishReason
            }).ToList(),
            Usage = new Usage
            {
                PromptTokens = response.Usage.PromptTokens,
                CompletionTokens = response.Usage.CompletionTokens,
                TotalTokens = response.Usage.TotalTokens
            },
            SystemFingerprint = response.SystemFingerprint
        };
    }

    private ChatCompletionStreamResponse MapFromOpenAIStreamResponse(OpenAIChatCompletionStreamResponse response)
    {
        return new ChatCompletionStreamResponse
        {
            Id = response.Id,
            Object = response.Object,
            Created = response.Created,
            Model = response.Model,
            Choices = response.Choices.Select(c => new ChatStreamChoice
            {
                Index = c.Index,
                Delta = new ChatDelta
                {
                    Role = c.Delta.Role,
                    Content = c.Delta.Content,
                    ToolCalls = c.Delta.ToolCalls?.Select(tc => new ToolCall
                    {
                        Id = tc.Id,
                        Type = tc.Type,
                        Function = new FunctionCall
                        {
                            Name = tc.Function.Name,
                            Arguments = tc.Function.Arguments
                        }
                    }).ToList()
                },
                FinishReason = c.FinishReason
            }).ToList(),
            SystemFingerprint = response.SystemFingerprint
        };
    }

    // DTOs for OpenAI API
    private record CustomModelsResponse
    {
        public CustomModel[] Data { get; init; } = Array.Empty<CustomModel>();
    }

    private record CustomModel
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
    }

    private record OpenAIChatCompletionRequest
    {
        public string Model { get; set; } = string.Empty;
        public List<OpenAIChatMessage> Messages { get; set; } = new();
        public double? Temperature { get; set; }
        public int? MaxTokens { get; set; }
        public double? TopP { get; set; }
        public int? N { get; set; }
        public bool Stream { get; set; }
        public List<string>? Stop { get; set; }
        public List<OpenAITool>? Tools { get; set; }
        public string? ToolChoice { get; set; }
        public bool? LogProbs { get; set; }
        public int? TopLogProbs { get; set; }
        public string? User { get; set; }
    }

    private record OpenAIChatMessage
    {
        public string Role { get; init; } = string.Empty;
        public string? Content { get; init; }
        public string? Name { get; init; }
        public List<OpenAIToolCall>? ToolCalls { get; init; }
        public string? ToolCallId { get; init; }
    }

    private record OpenAIToolCall
    {
        public string Id { get; init; } = string.Empty;
        public string Type { get; init; } = "function";
        public OpenAIFunctionCall Function { get; init; } = new();
    }

    private record OpenAIFunctionCall
    {
        public string Name { get; init; } = string.Empty;
        public string Arguments { get; init; } = string.Empty;
    }

    private record OpenAITool
    {
        public string Type { get; init; } = "function";
        public OpenAIFunction Function { get; init; } = new();
    }

    private record OpenAIFunction
    {
        public string Name { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public JsonElement Parameters { get; init; }
    }

    private record OpenAIChatCompletionResponse
    {
        public string Id { get; init; } = string.Empty;
        public string Object { get; init; } = string.Empty;
        public long Created { get; init; }
        public string Model { get; init; } = string.Empty;
        public OpenAIChatChoice[] Choices { get; init; } = Array.Empty<OpenAIChatChoice>();
        public OpenAIUsage Usage { get; init; } = new();
        public string? SystemFingerprint { get; init; }
    }

    private record OpenAIChatChoice
    {
        public int Index { get; init; }
        public OpenAIChatMessage Message { get; init; } = new();
        public string? FinishReason { get; init; }
    }

    private record OpenAIUsage
    {
        public long PromptTokens { get; init; }
        public long CompletionTokens { get; init; }
        public long TotalTokens { get; init; }
    }

    private record OpenAIChatCompletionStreamResponse
    {
        public string Id { get; init; } = string.Empty;
        public string Object { get; init; } = string.Empty;
        public long Created { get; init; }
        public string Model { get; init; } = string.Empty;
        public OpenAIStreamChoice[] Choices { get; init; } = Array.Empty<OpenAIStreamChoice>();
        public string? SystemFingerprint { get; init; }
    }

    private record OpenAIStreamChoice
    {
        public int Index { get; init; }
        public OpenAIChatDelta Delta { get; init; } = new();
        public string? FinishReason { get; init; }
    }

    private record OpenAIChatDelta
    {
        public string? Role { get; init; }
        public string? Content { get; init; }
        public List<OpenAIToolCall>? ToolCalls { get; init; }
    }

    private record OpenAIEmbeddingRequest
    {
        public string Model { get; init; } = string.Empty;
        public List<string> Input { get; init; } = new();
        public string EncodingFormat { get; init; } = "float";
        public int? Dimensions { get; init; }
        public string? User { get; init; }
    }

    private record OpenAIEmbeddingResponse
    {
        public string Object { get; init; } = string.Empty;
        public OpenAIEmbeddingData[] Data { get; init; } = Array.Empty<OpenAIEmbeddingData>();
        public string Model { get; init; } = string.Empty;
        public OpenAIUsage Usage { get; init; } = new();
    }

    private record OpenAIEmbeddingData
    {
        public string Object { get; init; } = string.Empty;
        public List<double> Embedding { get; init; } = new();
        public int Index { get; init; }
    }
}