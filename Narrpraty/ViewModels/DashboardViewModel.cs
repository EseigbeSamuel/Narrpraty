using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Controls;
using Narrpraty.Models;
using Narrpraty.Services;

namespace Narrpraty.ViewModels;

public sealed record DashboardAlertItem(
    string Title,
    string Subtitle,
    string BadgeText,
    BadgeTone Tone);

public partial class DashboardViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    public partial string PortfolioTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TotalPropertiesValue { get; set; } = "0";

    [ObservableProperty]
    public partial string TotalPropertiesSub { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OccupancyRateValue { get; set; } = "0%";

    [ObservableProperty]
    public partial string OccupancyRateSub { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MonthlyRentValue { get; set; } = "$0";

    [ObservableProperty]
    public partial string MonthlyRentSub { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string OpenTicketsValue { get; set; } = "0";

    [ObservableProperty]
    public partial string OpenTicketsSub { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsWideLayout { get; set; } = true;

    public ObservableCollection<DashboardAlertItem> AttentionItems { get; } = [];
    public ObservableCollection<DashboardAlertItem> UpcomingExpirations { get; } = [];

    public DashboardViewModel(IPropertyRepository repository, INavigationService navigation)
    {
        _repository = repository;
        _navigation = navigation;
        _repository.DataChanged += Refresh;
        Refresh();
    }

    public void Refresh()
    {
        var settings = _repository.GetSettings();
        var cur = settings.CurrencySymbol;
        PortfolioTitle = settings.PortfolioName;

        var properties = _repository.GetProperties();
        var units = _repository.GetUnits();
        var tenants = _repository.GetTenants();
        var payments = _repository.GetPayments();
        var tickets = _repository.GetTickets();

        TotalPropertiesValue = properties.Count.ToString();
        TotalPropertiesSub = $"{units.Count} total units across portfolio";

        var occupiedCount = units.Count(u => u.Status == UnitStatus.Occupied);
        var vacantCount = units.Count(u => u.Status == UnitStatus.Vacant);
        var occupancyPct = units.Count == 0 ? 0 : (int)Math.Round(occupiedCount * 100.0 / units.Count);
        OccupancyRateValue = $"{occupancyPct}%";
        OccupancyRateSub = $"{occupiedCount} occupied · {vacantCount} vacant";

        var collected = payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount);
        var expected = payments.Sum(p => p.Amount);
        var overdueCount = payments.Count(p => p.Status == PaymentStatus.Overdue);
        MonthlyRentValue = $"{cur}{collected:N0}";
        MonthlyRentSub = $"of {cur}{expected:N0} billed ({overdueCount} overdue)";

        var activeTickets = tickets.Where(t => t.Status != MaintenanceStatus.Resolved).ToList();
        var urgentCount = activeTickets.Count(t => t.Priority == MaintenancePriority.Urgent);
        OpenTicketsValue = activeTickets.Count.ToString();
        OpenTicketsSub = urgentCount > 0 ? $"{urgentCount} urgent attention needed" : "No urgent issues";

        AttentionItems.Clear();
        foreach (var payment in payments.Where(p => p.Status == PaymentStatus.Overdue))
        {
            var tenant = _repository.GetTenantById(payment.TenantId);
            var prop = _repository.GetPropertyById(payment.PropertyId);
            AttentionItems.Add(new DashboardAlertItem(
                $"Overdue Rent: {tenant?.FullName ?? "Tenant"}",
                $"{prop?.Name ?? "Property"} · {cur}{payment.Amount:N0} due {payment.DueDate:MMM d}",
                "Overdue",
                BadgeTone.Danger));
        }

        foreach (var ticket in activeTickets.Where(t => t.Priority is MaintenancePriority.Urgent or MaintenancePriority.High))
        {
            var prop = _repository.GetPropertyById(ticket.PropertyId);
            AttentionItems.Add(new DashboardAlertItem(
                ticket.Title,
                $"{prop?.Name ?? "Property"} · {ticket.Category}",
                ticket.Priority.ToString(),
                ticket.Priority == MaintenancePriority.Urgent ? BadgeTone.Danger : BadgeTone.Warning));
        }

        if (AttentionItems.Count == 0)
        {
            AttentionItems.Add(new DashboardAlertItem(
                "All caught up",
                "No overdue rent or urgent maintenance tickets.",
                "Healthy",
                BadgeTone.Success));
        }

        UpcomingExpirations.Clear();
        foreach (var tenant in tenants.Where(t => t.LeaseStatus == LeaseStatus.ExpiringSoon || (t.LeaseEnd - DateTime.Today).TotalDays <= 60))
        {
            var prop = _repository.GetPropertyById(tenant.PropertyId ?? Guid.Empty);
            var unit = _repository.GetUnitById(tenant.UnitId ?? Guid.Empty);
            UpcomingExpirations.Add(new DashboardAlertItem(
                tenant.FullName,
                $"{prop?.Name ?? "Property"} Unit {unit?.UnitNumber ?? "-"} · Ends {tenant.LeaseEnd:MMM d, yyyy}",
                "Expiring Soon",
                BadgeTone.Warning));
        }

        if (UpcomingExpirations.Count == 0)
        {
            UpcomingExpirations.Add(new DashboardAlertItem(
                "No leases expiring soon",
                "All active leases are valid beyond 60 days.",
                "Stable",
                BadgeTone.Info));
        }
    }

    [RelayCommand]
    private void GoToProperties() => _navigation.NavigateTo(AppSection.Properties);

    [RelayCommand]
    private void GoToPayments() => _navigation.NavigateTo(AppSection.Payments);

    [RelayCommand]
    private void GoToMaintenance() => _navigation.NavigateTo(AppSection.Maintenance);

    [RelayCommand]
    private void GoToTenants() => _navigation.NavigateTo(AppSection.Tenants);
}
