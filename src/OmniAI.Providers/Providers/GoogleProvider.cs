using System.Net.Http.Headers;
using System.Text.Json;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;

namespace OmniAI.Providers.Providers;

/// <summary>
/// Google Gemini provider implementation
/// </summary>
public class GoogleProvider : AIProviderBase
{
    public override ProviderType ProviderType => ProviderType.Gemini;
    public override string Name => "Google Gemini";
    public override string BaseUrl => ProviderConfig.BaseUrl;

    public GoogleProvider(HttpClient httpClient, Provider providerConfig, ICryptoService cryptoService) 
        : base(httpClient, providerConfig, cryptoService)
    {
    }

    protected override void ConfigureHttpClient()
    {
        base.ConfigureHttpClient();
        HttpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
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
        // Try Google's model listing endpoint
        var endpoint = $"{ProviderConfig.BaseUrl}/v1/models";
        var requestMsg = new HttpRequestMessage(HttpMethod.Get, endpoint);
        AddAuthentication(requestMsg);

        try
        {
            var response = await HttpClient.SendAsync(requestMsg, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new List<Model>();
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var modelsResponse = JsonSerializer.Deserialize<GoogleModelsResponse>(json, JsonOptions);

            if (modelsResponse?.Models != null)
            {
                return modelsResponse.Models.Select(m => new Model
                {
                    Name = m.Name,
                    ModelId = m.Name,
                    ProviderId = ProviderConfig.Id,
                    Type = ModelType.Chat,
                    IsEnabled = true,
                    SupportsStreaming = true,
                    SupportsFunctions = false,
                    SupportsVision = m.Name.Contains("vision") || m.Name.Contains("multimodal"),
                    SupportsJsonMode = false,
                    ContextWindow = 32768,
                    MaxOutputTokens = 8192,
                    Capabilities = new Dictionary<string, object>
                    {
                        ["supports_streaming"] = true,
                        ["supports_functions"] = false,
                        ["supports_vision"] = m.Name.Contains("vision") || m.Name.Contains("multimodal")
                    }
                }).ToList() as IReadOnlyList<Model>;
            }
        }
        catch
        {
            // Return empty list if endpoint fails
        }

        return new List<Model>();
    }

    public override async Task<ChatCompletionResponse> CreateChatCompletionAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default)
    {
        // Map to a simple request format and call Gemini API
        var geminiRequest = new
        {
            model = request.Model,
            contents = request.Messages.Select(m => new
            {
                role = m.Role,
                parts = new[] { new { text = m.Content } }
            }),
            stream = false
        };

        var json = JsonSerializer.Serialize(geminiRequest, JsonOptions);

        var endpoint = $"{ProviderConfig.BaseUrl}/v1/models/{request.Model}:generateContent?key={GetApiKey()}";
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
        AddAuthentication(httpRequest);

        var response = await HttpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var geminiResponse = JsonSerializer.Deserialize<GoogleChatCompletionResponse>(responseJson, JsonOptions);

        return MapFromGeminiResponse(geminiResponse!, request.Model);
    }

    public override async IAsyncEnumerable<ChatCompletionStreamResponse> CreateChatCompletionStreamAsync(ChatCompletionRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Map to a simple request format and call Gemini API with streaming
        var geminiRequest = new
        {
            model = request.Model,
            contents = request.Messages.Select(m => new
            {
                role = m.Role,
                parts = new[] { new { text = m.Content } }
            }),
            stream = true
        };

        var json = JsonSerializer.Serialize(geminiRequest, JsonOptions);

        var endpoint = $"{ProviderConfig.BaseUrl}/v1/models/{request.Model}:streamGenerateContent?alt=sse";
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
                var chunk = JsonSerializer.Deserialize<GoogleChatCompletionStreamResponse>(data, JsonOptions);
                if (chunk != null)
                {
                    chunkResponse = MapFromGeminiStreamResponse(chunk, request.Model);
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

    private ChatCompletionResponse MapFromGeminiResponse(GoogleChatCompletionResponse response, string model)
    {
        var candidate = response.Candidates?[0] 
            ?? new GoogleCandidate(null, new GoogleContent(new List<GooglePart> { new GooglePart("No response") }));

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
                        Content = candidate.Content?.Parts?[0].Text
                    },
                    FinishReason = candidate.FinishReason ?? "stop"
                }
            },
            Usage = new Usage
            {
                PromptTokens = 0,
                CompletionTokens = 0,
                TotalTokens = 0
            }
        };
    }

    private ChatCompletionStreamResponse MapFromGeminiStreamResponse(GoogleChatCompletionStreamResponse response, string model)
    {
        var candidate = response.Candidates?[0] 
            ?? new GoogleCandidate(null, new GoogleContent(new List<GooglePart> { new GooglePart("No response") }));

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
                    Delta = new ChatDelta
                    {
                        Role = "assistant",
                        Content = candidate.Content?.Parts?[0].Text
                    },
                    FinishReason = candidate.FinishReason
                }
            }
        };
    }

    // DTOs for Gemini API
    private record GoogleModelsResponse(GoogleModel[] Models);

    private record GoogleModel(string Name, string DisplayName, string Description);

    private record GoogleCandidate(string? FinishReason, GoogleContent? Content);

    private record GoogleContent(List<GooglePart>? Parts);

    private record GooglePart(string? Text);

    private record GoogleChatCompletionResponse(string? Id, string? Object, long? Created, string? Model, GoogleCandidate[] Candidates);

    private record GoogleChatCompletionStreamResponse(string? Id, string? Object, long? Created, string? Model, GoogleCandidate[] Candidates);

    private record GoogleUsage(long PromptTokens, long CandidatesTokens, long TotalTokens);
}