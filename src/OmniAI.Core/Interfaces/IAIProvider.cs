using System.Collections.Generic;
using System.Threading.Tasks;
using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Interface for AI provider implementations
/// </summary>
public interface IAIProvider
{
    /// <summary>
    /// Provider type identifier
    /// </summary>
    Enums.ProviderType ProviderType { get; }

    /// <summary>
    /// Provider display name
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Base URL for the provider API
    /// </summary>
    string BaseUrl { get; }

    /// <summary>
    /// Checks if the provider is healthy and accessible
    /// </summary>
    Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists available models from the provider
    /// </summary>
    Task<IReadOnlyList<Model>> ListModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a chat completion request
    /// </summary>
    Task<ChatCompletionResponse> CreateChatCompletionAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a streaming chat completion request
    /// </summary>
    IAsyncEnumerable<ChatCompletionStreamResponse> CreateChatCompletionStreamAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates embeddings
    /// </summary>
    Task<EmbeddingResponse> CreateEmbeddingsAsync(EmbeddingRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates the provider configuration
    /// </summary>
    Task<ProviderValidationResult> ValidateConfigurationAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Chat completion request
/// </summary>
public class ChatCompletionRequest
{
    public string Model { get; set; } = string.Empty;
    public IReadOnlyList<ChatMessage> Messages { get; set; } = Array.Empty<ChatMessage>();
    public double? Temperature { get; set; }
    public int? MaxTokens { get; set; }
    public double? TopP { get; set; }
    public int? N { get; set; }
    public bool Stream { get; set; } = false;
    public IReadOnlyList<string>? Stop { get; set; }
    public Dictionary<string, object>? Tools { get; set; }
    public string? ToolChoice { get; set; }
    public bool? LogProbs { get; set; }
    public int? TopLogProbs { get; set; }
    public string? User { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}

/// <summary>
/// Chat message
/// </summary>
public class ChatMessage
{
    public string Role { get; set; } = string.Empty;
    public string? Content { get; set; }
    public string? Name { get; set; }
    public IReadOnlyList<ChatMessageContent>? ContentParts { get; set; }
    public IReadOnlyList<ToolCall>? ToolCalls { get; set; }
    public string? ToolCallId { get; set; }
}

/// <summary>
/// Chat message content part
/// </summary>
public class ChatMessageContent
{
    public string Type { get; set; } = string.Empty;
    public string? Text { get; set; }
    public ImageUrl? ImageUrl { get; set; }
}

/// <summary>
/// Image URL for vision models
/// </summary>
public class ImageUrl
{
    public string Url { get; set; } = string.Empty;
    public string? Detail { get; set; }
}

/// <summary>
/// Tool call
/// </summary>
public class ToolCall
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = "function";
    public FunctionCall Function { get; set; } = new();
}

/// <summary>
/// Function call
/// </summary>
public class FunctionCall
{
    public string Name { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
}

/// <summary>
/// Chat completion response
/// </summary>
public class ChatCompletionResponse
{
    public string Id { get; set; } = string.Empty;
    public string Object { get; set; } = "chat.completion";
    public long Created { get; set; }
    public string Model { get; set; } = string.Empty;
    public IReadOnlyList<ChatChoice> Choices { get; set; } = Array.Empty<ChatChoice>();
    public Usage Usage { get; set; } = new();
    public string? SystemFingerprint { get; set; }
}

/// <summary>
/// Chat completion choice
/// </summary>
public class ChatChoice
{
    public int Index { get; set; }
    public ChatMessage Message { get; set; } = new();
    public string? FinishReason { get; set; }
    public LogProbs? LogProbs { get; set; }
}

/// <summary>
/// Log probabilities
/// </summary>
public class LogProbs
{
    public IReadOnlyList<TokenLogProb> Content { get; set; } = Array.Empty<TokenLogProb>();
}

/// <summary>
/// Token log probability
/// </summary>
public class TokenLogProb
{
    public string Token { get; set; } = string.Empty;
    public double LogProb { get; set; }
    public IReadOnlyList<TopLogProb> TopLogProbs { get; set; } = Array.Empty<TopLogProb>();
}

/// <summary>
/// Top log probability
/// </summary>
public class TopLogProb
{
    public string Token { get; set; } = string.Empty;
    public double LogProb { get; set; }
}

/// <summary>
/// Usage statistics
/// </summary>
public class Usage
{
    public long PromptTokens { get; set; }
    public long CompletionTokens { get; set; }
    public long TotalTokens { get; set; }
    public PromptTokensDetails? PromptTokensDetails { get; set; }
    public CompletionTokensDetails? CompletionTokensDetails { get; set; }
}

/// <summary>
/// Prompt tokens details
/// </summary>
public class PromptTokensDetails
{
    public long CachedTokens { get; set; }
    public long AudioTokens { get; set; }
}

/// <summary>
/// Completion tokens details
/// </summary>
public class CompletionTokensDetails
{
    public long ReasoningTokens { get; set; }
    public long AudioTokens { get; set; }
}

/// <summary>
/// Streaming chat completion response
/// </summary>
public class ChatCompletionStreamResponse
{
    public string Id { get; set; } = string.Empty;
    public string Object { get; set; } = "chat.completion.chunk";
    public long Created { get; set; }
    public string Model { get; set; } = string.Empty;
    public IReadOnlyList<ChatStreamChoice> Choices { get; set; } = Array.Empty<ChatStreamChoice>();
    public string? SystemFingerprint { get; set; }
}

/// <summary>
/// Streaming chat completion choice
/// </summary>
public class ChatStreamChoice
{
    public int Index { get; set; }
    public ChatDelta Delta { get; set; } = new();
    public string? FinishReason { get; set; }
    public LogProbs? LogProbs { get; set; }
}

/// <summary>
/// Chat delta for streaming
/// </summary>
public class ChatDelta
{
    public string? Role { get; set; }
    public string? Content { get; set; }
    public IReadOnlyList<ToolCall>? ToolCalls { get; set; }
}

/// <summary>
/// Embedding request
/// </summary>
public class EmbeddingRequest
{
    public string Model { get; set; } = string.Empty;
    public IReadOnlyList<string> Input { get; set; } = Array.Empty<string>();
    public string? EncodingFormat { get; set; }
    public int? Dimensions { get; set; }
    public string? User { get; set; }
}

/// <summary>
/// Embedding response
/// </summary>
public class EmbeddingResponse
{
    public string Object { get; set; } = "list";
    public IReadOnlyList<EmbeddingData> Data { get; set; } = Array.Empty<EmbeddingData>();
    public string Model { get; set; } = string.Empty;
    public Usage Usage { get; set; } = new();
}

/// <summary>
/// Embedding data
/// </summary>
public class EmbeddingData
{
    public string Object { get; set; } = "embedding";
    public IReadOnlyList<double> Embedding { get; set; } = Array.Empty<double>();
    public int Index { get; set; }
}

/// <summary>
/// Provider validation result
/// </summary>
public class ProviderValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    public IReadOnlyList<string> AvailableModels { get; set; } = Array.Empty<string>();
    public TimeSpan Latency { get; set; }
}