using CommunityToolkit.Mvvm.ComponentModel;

namespace OmniAI.Desktop.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string _greeting = "Welcome to OmniAI!";
}