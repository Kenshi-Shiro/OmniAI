using Microsoft.AspNetCore.Mvc;
using OmniAI.Gateway.Services;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;

namespace OmniAI.Gateway.Controllers;

/// <summary>
/// Embeddings API controller (OpenAI compatible)
/// </summary>
[ApiController]
[Route("v1/embeddings")]
public class EmbeddingsController : ControllerBase
{
    private readonly GatewayService _gatewayService;

    public EmbeddingsController(GatewayService gatewayService)
    {
        _gatewayService = gatewayService;
    }

    /// <summary>
    /// Create embeddings
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<EmbeddingResponse>> CreateEmbeddings(
        [FromBody] EmbeddingRequest request,
        CancellationToken cancellationToken = default)
    {
        var apiKey = ExtractApiKey();
        if (string.IsNullOrEmpty(apiKey))
        {
            return Unauthorized(new { error = new { message = "API key required", type = "invalid_request_error" } });
        }

        try
        {
            var response = await _gatewayService.HandleEmbeddingsAsync(HttpContext, request, apiKey, cancellationToken);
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

    private string? ExtractApiKey()
    {
        if (HttpContext.Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            var authValue = authHeader.FirstOrDefault();
            if (!string.IsNullOrEmpty(authValue) && authValue.StartsWith("Bearer "))
            {
                return authValue.Substring("Bearer ".Length).Trim();
            }
        }

        if (HttpContext.Request.Headers.TryGetValue("X-API-Key", out var apiKeyHeader))
        {
            return apiKeyHeader.FirstOrDefault();
        }

        if (HttpContext.Request.Query.TryGetValue("api_key", out var queryKey))
        {
            return queryKey.FirstOrDefault();
        }

        return null;
    }
}