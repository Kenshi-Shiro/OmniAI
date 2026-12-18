using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace OmniAI.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private ViewModelBase _currentView;

    public ProviderViewModel Providers { get; }
    public ApiKeyViewModel ApiKeys { get; }

    public MainViewModel(ProviderViewModel providers, ApiKeyViewModel apiKeys)
    {
        Providers = providers;
        ApiKeys = apiKeys;
        CurrentView = Providers;
    }

    [RelayCommand]
    private void ShowProviders()
    {
        CurrentView = Providers;
        Providers.LoadProvidersCommand.Execute(null);
    }

    [RelayCommand]
    private void ShowApiKeys()
    {
        CurrentView = ApiKeys;
        ApiKeys.LoadApiKeysCommand.Execute(null);
    }
}