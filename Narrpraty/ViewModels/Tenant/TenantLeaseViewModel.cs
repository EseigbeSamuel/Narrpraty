using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Narrpraty.Controls;
using Narrpraty.Models;
using Narrpraty.Services;

namespace Narrpraty.ViewModels.Tenant;

public partial class TenantLeaseViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;
    private Guid _tenantId;

    [ObservableProperty]
    public partial string PropertyName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PropertyAddress { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UnitNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UnitSpecs { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string LeaseTerm { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MonthlyRent { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SecurityDeposit { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string LeaseStatusLabel { get; set; } = "Active";

    [ObservableProperty]
    public partial BadgeTone LeaseStatusTone { get; set; } = BadgeTone.Success;

    [ObservableProperty]
    public partial string ManagerName { get; set; } = "Alex Morgan";

    [ObservableProperty]
    public partial string ManagerEmail { get; set; } = "alex.morgan@narrpraty.app";

    [ObservableProperty]
    public partial string ManagerPhone { get; set; } = "(512) 555-0100";

    [ObservableProperty]
    public partial string PortfolioName { get; set; } = string.Empty;

    public TenantLeaseViewModel(IPropertyRepository repository)
    {
        _repository = repository;
        _repository.DataChanged += Refresh;
    }

    public void SetTenant(Guid tenantId)
    {
        _tenantId = tenantId;
        Refresh();
    }

    public void Refresh()
    {
        var tenant = _repository.GetTenantById(_tenantId) ?? _repository.GetTenants().FirstOrDefault();
        if (tenant is null) return;

        var settings = _repository.GetSettings();
        var cur = settings.CurrencySymbol;
        PortfolioName = settings.PortfolioName;

        var prop = tenant.PropertyId is { } pid ? _repository.GetPropertyById(pid) : null;
        var unit = tenant.UnitId is { } uid ? _repository.GetUnitById(uid) : null;

        PropertyName = prop?.Name ?? "Assigned Property";
        PropertyAddress = prop is not null ? $"{prop.Address}, {prop.CityStateZip}" : "—";
        UnitNumber = unit is not null ? $"Unit {unit.UnitNumber}" : "—";
        UnitSpecs = unit is not null
            ? (unit.Bedrooms == 0 ? $"Commercial · {unit.SquareFeet:N0} sq ft" : $"{unit.Bedrooms} bd · {unit.Bathrooms:0.#} ba · {unit.SquareFeet:N0} sq ft")
            : "—";

        LeaseTerm = $"{tenant.LeaseStart:MMM d, yyyy} – {tenant.LeaseEnd:MMM d, yyyy}";
        MonthlyRent = $"{cur}{tenant.MonthlyRent:N0}/mo";
        SecurityDeposit = $"{cur}{tenant.SecurityDeposit:N0}";

        (LeaseStatusLabel, LeaseStatusTone) = tenant.LeaseStatus switch
        {
            LeaseStatus.ExpiringSoon => ("Expiring Soon", BadgeTone.Warning),
            LeaseStatus.Ended => ("Ended", BadgeTone.Neutral),
            _ => ("Active", BadgeTone.Success)
        };
    }
}
