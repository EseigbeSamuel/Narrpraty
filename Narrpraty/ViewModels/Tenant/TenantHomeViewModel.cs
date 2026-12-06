using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Controls;
using Narrpraty.Models;
using Narrpraty.Services;

namespace Narrpraty.ViewModels.Tenant;

public partial class TenantHomeViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;
    private readonly INavigationService _navigation;
    private Guid _tenantId;

    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome back";

    [ObservableProperty]
    public partial string ResidenceTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ResidenceAddress { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string LeaseStatusText { get; set; } = "Active";

    [ObservableProperty]
    public partial BadgeTone LeaseStatusTone { get; set; } = BadgeTone.Success;

    [ObservableProperty]
    public partial string MonthlyRentValue { get; set; } = "$0";

    [ObservableProperty]
    public partial string MonthlyRentSub { get; set; } = "Due 1st of month";

    [ObservableProperty]
    public partial string BalanceDueValue { get; set; } = "$0";

    [ObservableProperty]
    public partial string BalanceDueSub { get; set; } = "All caught up";

    [ObservableProperty]
    public partial string OpenRequestsValue { get; set; } = "0";

    [ObservableProperty]
    public partial string OpenRequestsSub { get; set; } = "No open tickets";

    [ObservableProperty]
    public partial string LeaseRemainingValue { get; set; } = "0d";

    [ObservableProperty]
    public partial string LeaseRemainingSub { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsWideLayout { get; set; } = true;

    public ObservableCollection<DashboardAlertItem> RecentUpdates { get; } = [];

    public TenantHomeViewModel(IPropertyRepository repository, INavigationService navigation)
    {
        _repository = repository;
        _navigation = navigation;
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

        var cur = _repository.GetSettings().CurrencySymbol;
        var prop = tenant.PropertyId is { } pid ? _repository.GetPropertyById(pid) : null;
        var unit = tenant.UnitId is { } uid ? _repository.GetUnitById(uid) : null;

        var firstName = tenant.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? tenant.FullName;
        Greeting = $"Welcome back, {firstName}";
        ResidenceTitle = prop is not null && unit is not null
            ? $"{prop.Name} · Unit {unit.UnitNumber}"
            : "Unassigned Residence";
        ResidenceAddress = prop is not null ? $"{prop.Address}, {prop.CityStateZip}" : string.Empty;

        (LeaseStatusText, LeaseStatusTone) = tenant.LeaseStatus switch
        {
            LeaseStatus.ExpiringSoon => ("Expiring Soon", BadgeTone.Warning),
            LeaseStatus.Ended => ("Ended", BadgeTone.Neutral),
            _ => ("Active Lease", BadgeTone.Success)
        };

        MonthlyRentValue = $"{cur}{tenant.MonthlyRent:N0}";
        MonthlyRentSub = $"Security deposit: {cur}{tenant.SecurityDeposit:N0}";

        var tenantPayments = _repository.GetPayments().Where(p => p.TenantId == tenant.Id).ToList();
        var unpaid = tenantPayments.Where(p => p.Status != PaymentStatus.Paid).ToList();
        var balance = unpaid.Sum(p => p.Amount);
        BalanceDueValue = $"{cur}{balance:N0}";
        BalanceDueSub = unpaid.Any(p => p.Status == PaymentStatus.Overdue)
            ? "Overdue — please pay now"
            : balance > 0 ? "Pending for current period" : "Paid in full";

        var tickets = _repository.GetTickets()
            .Where(t => t.TenantId == tenant.Id && t.Status != MaintenanceStatus.Resolved)
            .ToList();
        OpenRequestsValue = tickets.Count.ToString();
        OpenRequestsSub = tickets.Count == 0 ? "No active requests" : $"{tickets.Count} active repair request(s)";

        var daysLeft = Math.Max(0, (tenant.LeaseEnd.Date - DateTime.Today).Days);
        LeaseRemainingValue = $"{daysLeft}d";
        LeaseRemainingSub = $"Ends {tenant.LeaseEnd:MMM d, yyyy}";

        RecentUpdates.Clear();
        foreach (var p in unpaid)
        {
            RecentUpdates.Add(new DashboardAlertItem(
                p.Status == PaymentStatus.Overdue ? "Rent Payment Overdue" : "Upcoming Rent Due",
                $"{p.PeriodLabel} · {cur}{p.Amount:N0} due {p.DueDate:MMM d, yyyy}",
                p.Status.ToString(),
                p.Status == PaymentStatus.Overdue ? BadgeTone.Danger : BadgeTone.Warning));
        }

        foreach (var t in tickets)
        {
            RecentUpdates.Add(new DashboardAlertItem(
                t.Title,
                $"{t.Category} · Submitted {t.CreatedAt.ToLocalTime():MMM d}",
                t.Status == MaintenanceStatus.InProgress ? "In Progress" : "Open",
                t.Status == MaintenanceStatus.InProgress ? BadgeTone.Warning : BadgeTone.Info));
        }

        if (RecentUpdates.Count == 0)
        {
            RecentUpdates.Add(new DashboardAlertItem(
                "Everything looks good",
                "Your rent is paid and you have no open maintenance requests.",
                "Up to Date",
                BadgeTone.Success));
        }
    }

    [RelayCommand]
    private void GoToPayRent() => _navigation.NavigateTo(AppSection.TenantPayments);

    [RelayCommand]
    private void GoToRequestRepair() => _navigation.NavigateTo(AppSection.TenantMaintenance);

    [RelayCommand]
    private void GoToLease() => _navigation.NavigateTo(AppSection.TenantLease);
}
