using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Services;

namespace Narrpraty.ViewModels;

public partial class ProfileViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;
    private readonly INavigationService _navigation;
    private readonly Action _onSignOut;

    public SettingsViewModel Settings { get; }

    [ObservableProperty]
    public partial string ManagerName { get; set; } = "Alex Morgan";

    [ObservableProperty]
    public partial string ManagerRole { get; set; } = "Portfolio Manager";

    [ObservableProperty]
    public partial string ManagerEmail { get; set; } = "alex.morgan@narrpraty.app";

    [ObservableProperty]
    public partial string Initials { get; set; } = "AM";

    [ObservableProperty]
    public partial string PortfolioSummary { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool ShowMergedSettings { get; set; }

    public ProfileViewModel(
        IPropertyRepository repository,
        INavigationService navigation,
        SettingsViewModel settings,
        Action onSignOut)
    {
        _repository = repository;
        _navigation = navigation;
        Settings = settings;
        _onSignOut = onSignOut;
        _repository.DataChanged += Refresh;
        Refresh();
    }

    public void Refresh()
    {
        var props = _repository.GetProperties().Count;
        var units = _repository.GetUnits().Count;
        var tenants = _repository.GetTenants().Count;
        PortfolioSummary = $"{props} Properties · {units} Units · {tenants} Tenants";
    }

    [RelayCommand]
    private void OpenSettings() => _navigation.NavigateTo(AppSection.Settings);

    [RelayCommand]
    private void SignOut() => _onSignOut();
}
