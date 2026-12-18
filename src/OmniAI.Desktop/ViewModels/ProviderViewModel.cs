using System.Collections.ObjectModel;
using System.Net.Http.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace OmniAI.Desktop.ViewModels;

public partial class ProviderViewModel : ViewModelBase
{
    private readonly HttpClient _httpClient;

    [ObservableProperty]
    private ObservableCollection<ProviderDto> _providers = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _newProviderName = string.Empty;

    [ObservableProperty]
    private string _newProviderType = "OpenAI";

    [ObservableProperty]
    private string _newProviderBaseUrl = "https://api.openai.com/v1";

    [ObservableProperty]
    private string _newProviderApiKey = string.Empty;

    public ProviderViewModel(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    [RelayCommand]
    private async Task LoadProvidersAsync()
    {
        IsLoading = true;
        StatusMessage = "Loading providers...";
        try
        {
            var response = await _httpClient.GetFromJsonAsync<List<ProviderDto>>("/v1/admin/providers");
            Providers.Clear();
            if (response != null)
            {
                foreach (var p in response)
                    Providers.Add(p);
            }
            StatusMessage = $"Loaded {Providers.Count} providers";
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
    private async Task AddProviderAsync()
    {
        if (string.IsNullOrWhiteSpace(NewProviderName) || string.IsNullOrWhiteSpace(NewProviderApiKey))
        {
            StatusMessage = "Name and API Key are required";
            return;
        }

        IsLoading = true;
        StatusMessage = "Adding provider...";
        try
        {
            var request = new
            {
                name = NewProviderName,
                type = NewProviderType,
                baseUrl = NewProviderBaseUrl,
                apiKey = NewProviderApiKey,
                isEnabled = true
            };

            var response = await _httpClient.PostAsJsonAsync("/v1/admin/providers", request);
            if (response.IsSuccessStatusCode)
            {
                var provider = await response.Content.ReadFromJsonAsync<ProviderDto>();
                if (provider != null)
                    Providers.Add(provider);
                
                NewProviderName = string.Empty;
                NewProviderApiKey = string.Empty;
                StatusMessage = "Provider added successfully";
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
    private async Task DeleteProviderAsync(ProviderDto provider)
    {
        IsLoading = true;
        StatusMessage = "Deleting provider...";
        try
        {
            var response = await _httpClient.DeleteAsync($"/v1/admin/providers/{provider.Id}");
            if (response.IsSuccessStatusCode)
            {
                Providers.Remove(provider);
                StatusMessage = "Provider deleted";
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
    private async Task RefreshModelsAsync(ProviderDto provider)
    {
        IsLoading = true;
        StatusMessage = "Refreshing models...";
        try
        {
            var response = await _httpClient.PostAsync($"/v1/admin/providers/{provider.Id}/models/refresh", null);
            if (response.IsSuccessStatusCode)
            {
                StatusMessage = "Models refreshed";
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

public record ProviderDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string BaseUrl { get; init; } = string.Empty;
    public bool IsEnabled { get; init; }
    public int Priority { get; init; }
    public double Weight { get; init; }
    public TimeSpan Timeout { get; init; }
    public int MaxRetries { get; init; }
    public TimeSpan RetryDelay { get; init; }
    public DateTime CreatedAt { get; init; }
}