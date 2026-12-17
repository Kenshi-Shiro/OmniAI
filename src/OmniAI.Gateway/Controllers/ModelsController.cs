using Microsoft.AspNetCore.Mvc;
using OmniAI.Gateway.Services;

namespace OmniAI.Gateway.Controllers;

/// <summary>
/// Models API controller (OpenAI compatible)
/// </summary>
[ApiController]
[Route("v1/models")]
public class ModelsController : ControllerBase
{
    private readonly GatewayService _gatewayService;

    public ModelsController(GatewayService gatewayService)
    {
        _gatewayService = gatewayService;
    }

    /// <summary>
    /// List available models
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ModelsListResponse>> ListModels(
        CancellationToken cancellationToken = default)
    {
        var apiKey = ExtractApiKey();
        if (string.IsNullOrEmpty(apiKey))
        {
            return Unauthorized(new { error = new { message = "API key required", type = "invalid_request_error" } });
        }

        try
        {
            var response = await _gatewayService.HandleListModelsAsync(apiKey, cancellationToken);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = new { message = ex.Message, type = "invalid_request_error" } });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Retrieve a specific model
    /// </summary>
    [HttpGet("{modelId}")]
    public async Task<ActionResult<ModelInfo>> RetrieveModel(
        string modelId,
        CancellationToken cancellationToken = default)
    {
        var apiKey = ExtractApiKey();
        if (string.IsNullOrEmpty(apiKey))
        {
            return Unauthorized(new { error = new { message = "API key required", type = "invalid_request_error" } });
        }

        try
        {
            var model = await _gatewayService.HandleRetrieveModelAsync(modelId, apiKey, cancellationToken);
            if (model == null)
            {
                return NotFound(new { error = new { message = $"Model '{modelId}' not found", type = "invalid_request_error" } });
            }
            return Ok(model);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = new { message = ex.Message, type = "invalid_request_error" } });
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