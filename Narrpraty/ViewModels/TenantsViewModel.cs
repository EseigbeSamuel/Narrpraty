using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Controls;
using Narrpraty.Models;
using Narrpraty.Services;
using TenantModel = Narrpraty.Models.Tenant;

namespace Narrpraty.ViewModels;

public sealed record TenantListItem(
    TenantModel Model,
    string PropertyName,
    string UnitNumber,
    string CurrencySymbol)
{
    public string Location => $"{PropertyName} · Unit {UnitNumber}";
    public string RentFormatted => $"{CurrencySymbol}{Model.MonthlyRent:N0}/mo";
    public string DepositFormatted => $"{CurrencySymbol}{Model.SecurityDeposit:N0}";
    public string LeasePeriod => $"{Model.LeaseStart:MMM d, yyyy} – {Model.LeaseEnd:MMM d, yyyy}";
    public string StatusLabel => Model.LeaseStatus switch
    {
        LeaseStatus.Active => "Active",
        LeaseStatus.ExpiringSoon => "Expiring Soon",
        LeaseStatus.Ended => "Ended",
        _ => Model.LeaseStatus.ToString()
    };

    public BadgeTone StatusTone => Model.LeaseStatus switch
    {
        LeaseStatus.Active => BadgeTone.Success,
        LeaseStatus.ExpiringSoon => BadgeTone.Warning,
        LeaseStatus.Ended => BadgeTone.Neutral,
        _ => BadgeTone.Neutral
    };
}

public sealed record VacantUnitOption(Unit Unit, string DisplayName);

public partial class TenantsViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;

    [ObservableProperty]
    public partial string SearchQuery { get; set; } = string.Empty;

    [ObservableProperty]
    public partial TenantListItem? SelectedTenant { get; set; }

    [ObservableProperty]
    public partial bool IsAddingTenant { get; set; }

    [ObservableProperty]
    public partial string NewFullName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewEmail { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewPhone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial VacantUnitOption? SelectedVacantUnit { get; set; }

    [ObservableProperty]
    public partial bool IsWideLayout { get; set; } = true;

    [ObservableProperty]
    public partial bool IsMobileDetailOpen { get; set; }

    public bool ShowListPane => IsWideLayout || !IsMobileDetailOpen;
    public bool ShowDetailPane => IsWideLayout || IsMobileDetailOpen;

    public ObservableCollection<TenantListItem> Tenants { get; } = [];
    public ObservableCollection<VacantUnitOption> VacantUnits { get; } = [];

    public TenantsViewModel(IPropertyRepository repository)
    {
        _repository = repository;
        _repository.DataChanged += Refresh;
        Refresh();
    }

    partial void OnIsWideLayoutChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowListPane));
        OnPropertyChanged(nameof(ShowDetailPane));
    }

    partial void OnIsMobileDetailOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowListPane));
        OnPropertyChanged(nameof(ShowDetailPane));
    }

    [RelayCommand]
    private void OpenTenantDetail(TenantListItem? item)
    {
        if (item is null) return;
        SelectedTenant = item;
        if (!IsWideLayout) IsMobileDetailOpen = true;
    }

    [RelayCommand]
    private void BackToList() => IsMobileDetailOpen = false;

    partial void OnSearchQueryChanged(string value) => Refresh();

    public void Refresh()
    {
        var prevId = SelectedTenant?.Model.Id;
        var cur = _repository.GetSettings().CurrencySymbol;

        var filtered = _repository.GetTenants()
            .Where(t => string.IsNullOrWhiteSpace(SearchQuery) ||
                        t.FullName.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) ||
                        t.Email.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Tenants.Clear();
        foreach (var t in filtered)
        {
            var prop = t.PropertyId is { } pid ? _repository.GetPropertyById(pid) : null;
            var unit = t.UnitId is { } uid ? _repository.GetUnitById(uid) : null;
            Tenants.Add(new TenantListItem(
                t,
                prop?.Name ?? "Unassigned",
                unit?.UnitNumber ?? "-",
                cur));
        }

        VacantUnits.Clear();
        foreach (var unit in _repository.GetUnits().Where(u => u.Status == UnitStatus.Vacant))
        {
            var prop = _repository.GetPropertyById(unit.PropertyId);
            VacantUnits.Add(new VacantUnitOption(
                unit,
                $"{prop?.Name ?? "Property"} · Unit {unit.UnitNumber} ({cur}{unit.MonthlyRent:N0}/mo)"));
        }
        SelectedVacantUnit = VacantUnits.FirstOrDefault();

        SelectedTenant = Tenants.FirstOrDefault(t => t.Model.Id == prevId)
                         ?? Tenants.FirstOrDefault();
    }

    [RelayCommand]
    private void ToggleAddTenant() => IsAddingTenant = !IsAddingTenant;

    [RelayCommand]
    private void SaveNewTenant()
    {
        if (string.IsNullOrWhiteSpace(NewFullName) || string.IsNullOrWhiteSpace(NewEmail))
            return;

        var unit = SelectedVacantUnit?.Unit;
        var tenant = new TenantModel
        {
            FullName = NewFullName.Trim(),
            Email = NewEmail.Trim(),
            Phone = string.IsNullOrWhiteSpace(NewPhone) ? "(555) 010-0000" : NewPhone.Trim(),
            PropertyId = unit?.PropertyId,
            UnitId = unit?.Id,
            LeaseStart = DateTime.Today,
            LeaseEnd = DateTime.Today.AddYears(1),
            MonthlyRent = unit?.MonthlyRent ?? 1800m,
            SecurityDeposit = unit?.MonthlyRent ?? 1800m,
            LeaseStatus = LeaseStatus.Active
        };

        _repository.AddTenant(tenant);
        NewFullName = string.Empty;
        NewEmail = string.Empty;
        NewPhone = string.Empty;
        IsAddingTenant = false;
        SelectedTenant = Tenants.FirstOrDefault(t => t.Model.Id == tenant.Id);
    }
}
