using System.Collections.ObjectModel;
using System.Net.Http.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace OmniAI.Desktop.ViewModels;

public partial class ApiKeyViewModel : ViewModelBase
{
    private readonly HttpClient _httpClient;

    [ObservableProperty]
    private ObservableCollection<ApiKeyDto> _apiKeys = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _newKeyName = string.Empty;

    [ObservableProperty]
    private string _newKeyDescription = string.Empty;

    [ObservableProperty]
    private string _generatedKey = string.Empty;

    public ApiKeyViewModel(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    [RelayCommand]
    private async Task LoadApiKeysAsync()
    {
        IsLoading = true;
        StatusMessage = "Loading API keys...";
        try
        {
            var response = await _httpClient.GetFromJsonAsync<List<ApiKeyDto>>("/v1/admin/api-keys");
            ApiKeys.Clear();
            if (response != null)
            {
                foreach (var k in response)
                    ApiKeys.Add(k);
            }
            StatusMessage = $"Loaded {ApiKeys.Count} API keys";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task CreateApiKeyAsync()
    {
        if (string.IsNullOrWhiteSpace(NewKeyName))
        {
            StatusMessage = "Key name is required";
            return;
        }

        IsLoading = true;
        StatusMessage = "Creating API key...";
        GeneratedKey = string.Empty;
        try
        {
            var request = new
            {
                name = NewKeyName,
                description = NewKeyDescription
            };

            var response = await _httpClient.PostAsJsonAsync("/v1/admin/api-keys", request);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ApiKeyCreateResponse>();
                if (result != null)
                {
                    ApiKeys.Add(new ApiKeyDto
                    {
                        Id = result.Id,
                        Name = result.Name,
                        Description = result.Description,
                        KeyPrefix = result.KeyPrefix,
                        IsEnabled = result.IsEnabled,
                        CreatedAt = result.CreatedAt
                    });
                    GeneratedKey = result.PlainKey;
                    NewKeyName = string.Empty;
                    NewKeyDescription = string.Empty;
                    StatusMessage = "API key created! Save the key below - it won't be shown again.";
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                StatusMessage = $"Error: {error}";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task DeleteApiKeyAsync(ApiKeyDto key)
    {
        IsLoading = true;
        StatusMessage = "Deleting API key...";
        try
        {
            var response = await _httpClient.DeleteAsync($"/v1/admin/api-keys/{key.Id}");
            if (response.IsSuccessStatusCode)
            {
                ApiKeys.Remove(key);
                StatusMessage = "API key deleted";
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                StatusMessage = $"Error: {error}";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task RevokeApiKeyAsync(ApiKeyDto key)
    {
        IsLoading = true;
        StatusMessage = "Revoking API key...";
        try
        {
            var response = await _httpClient.PostAsync($"/v1/admin/api-keys/{key.Id}/revoke", null);
            if (response.IsSuccessStatusCode)
            {
                key.IsEnabled = false;
                StatusMessage = "API key revoked";
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                StatusMessage = $"Error: {error}";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}

public record ApiKeyDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string KeyPrefix { get; init; } = string.Empty;
    public bool IsEnabled { get; init; }
    public DateTime CreatedAt { get; init; }
}

public record ApiKeyCreateResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string KeyPrefix { get; init; } = string.Empty;
    public string PlainKey { get; init; } = string.Empty;
    public bool IsEnabled { get; init; }
    public DateTime CreatedAt { get; init; }
}