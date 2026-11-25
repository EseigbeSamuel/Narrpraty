using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Narrpraty.ViewModels;

/// <summary>
/// Mobile-only merged screen combining Properties and Tenants functionalities.
/// </summary>
public partial class PortfolioMergedViewModel : ViewModelBase
{
    public PropertiesViewModel Properties { get; }
    public TenantsViewModel Tenants { get; }

    [ObservableProperty]
    public partial bool IsPropertiesTab { get; set; } = true;

    public bool IsTenantsTab => !IsPropertiesTab;

    public PortfolioMergedViewModel(PropertiesViewModel properties, TenantsViewModel tenants)
    {
        Properties = properties;
        Tenants = tenants;
    }

    partial void OnIsPropertiesTabChanged(bool value)
    {
        OnPropertyChanged(nameof(IsTenantsTab));
    }

    [RelayCommand]
    private void ShowProperties() => IsPropertiesTab = true;

    [RelayCommand]
    private void ShowTenants() => IsPropertiesTab = false;
}
