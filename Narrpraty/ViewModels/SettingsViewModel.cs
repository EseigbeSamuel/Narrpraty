using System;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Models;
using Narrpraty.Services;

namespace Narrpraty.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;

    [ObservableProperty]
    public partial string PortfolioName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CurrencySymbol { get; set; } = "$";

    [ObservableProperty]
    public partial ThemePreference SelectedTheme { get; set; } = ThemePreference.System;

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    public string PersistenceInfo { get; }
    public ThemePreference[] Themes { get; } = Enum.GetValues<ThemePreference>();
    public string[] CurrencyOptions { get; } = ["$", "€", "£", "₦", "C$"];

    public SettingsViewModel(IPropertyRepository repository)
    {
        _repository = repository;
        PersistenceInfo = repository is InMemoryPropertyRepository { IsPersistenceAvailable: true }
            ? "Local JSON persistence active (saved automatically in AppData)."
            : "Running in memory-only mode (sandboxed/browser environment).";

        LoadFromRepository();
    }

    private void LoadFromRepository()
    {
        var s = _repository.GetSettings();
        PortfolioName = s.PortfolioName;
        CurrencySymbol = s.CurrencySymbol;
        SelectedTheme = s.Theme;
    }

    partial void OnSelectedThemeChanged(ThemePreference value)
    {
        ApplyTheme(value);
    }

    public static void ApplyTheme(ThemePreference preference)
    {
        if (Application.Current is null)
            return;

        Application.Current.RequestedThemeVariant = preference switch
        {
            ThemePreference.Light => ThemeVariant.Light,
            ThemePreference.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }

    [RelayCommand]
    private void SaveSettings()
    {
        _repository.UpdateSettings(new AppSettings
        {
            PortfolioName = string.IsNullOrWhiteSpace(PortfolioName) ? "Narrpraty Portfolio" : PortfolioName.Trim(),
            CurrencySymbol = string.IsNullOrWhiteSpace(CurrencySymbol) ? "$" : CurrencySymbol.Trim(),
            Theme = SelectedTheme
        });
        StatusMessage = "Preferences saved.";
    }

    [RelayCommand]
    private void ResetDemoData()
    {
        _repository.ResetDemoData();
        LoadFromRepository();
        ApplyTheme(SelectedTheme);
        StatusMessage = "Demo portfolio restored.";
    }
}
