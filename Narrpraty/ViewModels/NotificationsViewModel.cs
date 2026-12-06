using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Controls;
using Narrpraty.Models;
using Narrpraty.Services;

namespace Narrpraty.ViewModels;

public sealed record NotificationItem(
    string Title,
    string Message,
    string TimeLabel,
    string Category,
    BadgeTone Tone,
    AppSection TargetSection);

public partial class NotificationsViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;
    private readonly INavigationService _navigation;
    private UserRole _role = UserRole.Landlord;
    private Guid? _tenantId;

    [ObservableProperty]
    public partial int UnreadCount { get; set; }

    public ObservableCollection<NotificationItem> Notifications { get; } = [];

    public NotificationsViewModel(IPropertyRepository repository, INavigationService navigation)
    {
        _repository = repository;
        _navigation = navigation;
        _repository.DataChanged += Refresh;
        Refresh();
    }

    public void ConfigureForRole(UserRole role, Guid? tenantId = null)
    {
        _role = role;
        _tenantId = tenantId;
        Refresh();
    }

    public void Refresh()
    {
        var cur = _repository.GetSettings().CurrencySymbol;
        Notifications.Clear();

        if (_role == UserRole.Tenant)
        {
            var tenant = (_tenantId is { } tid ? _repository.GetTenantById(tid) : null)
                         ?? _repository.GetTenants().FirstOrDefault();
            if (tenant is null)
            {
                UnreadCount = 0;
                return;
            }

            foreach (var payment in _repository.GetPayments().Where(p => p.TenantId == tenant.Id && p.Status != PaymentStatus.Paid))
            {
                Notifications.Add(new NotificationItem(
                    payment.Status == PaymentStatus.Overdue ? "Rent Payment Overdue" : "Rent Payment Due",
                    $"{payment.PeriodLabel}: {cur}{payment.Amount:N0} due {payment.DueDate:MMM d, yyyy}.",
                    $"Due {payment.DueDate:MMM d}",
                    payment.Status.ToString(),
                    payment.Status == PaymentStatus.Overdue ? BadgeTone.Danger : BadgeTone.Warning,
                    AppSection.TenantPayments));
            }

            foreach (var ticket in _repository.GetTickets().Where(t => t.TenantId == tenant.Id && t.Status != MaintenanceStatus.Resolved))
            {
                Notifications.Add(new NotificationItem(
                    $"Repair Update: {ticket.Title}",
                    $"Status: {ticket.Status} · {ticket.Category}",
                    ticket.CreatedAt.ToLocalTime().ToString("MMM d"),
                    ticket.Status == MaintenanceStatus.InProgress ? "In Progress" : "Open",
                    ticket.Status == MaintenanceStatus.InProgress ? BadgeTone.Warning : BadgeTone.Info,
                    AppSection.TenantMaintenance));
            }

            if (tenant.LeaseStatus == LeaseStatus.ExpiringSoon)
            {
                Notifications.Add(new NotificationItem(
                    "Lease Renewal Reminder",
                    $"Your current lease ends on {tenant.LeaseEnd:MMM d, yyyy}. Contact your manager to renew.",
                    "Lease",
                    "Expiring Soon",
                    BadgeTone.Info,
                    AppSection.TenantLease));
            }
        }
        else
        {
            foreach (var payment in _repository.GetPayments().Where(p => p.Status == PaymentStatus.Overdue))
            {
                var tenant = _repository.GetTenantById(payment.TenantId);
                var prop = _repository.GetPropertyById(payment.PropertyId);
                Notifications.Add(new NotificationItem(
                    "Overdue Rent Payment",
                    $"{tenant?.FullName ?? "Tenant"} owes {cur}{payment.Amount:N0} for {prop?.Name ?? "Property"}.",
                    $"Due {payment.DueDate:MMM d}",
                    "Rent",
                    BadgeTone.Danger,
                    AppSection.Payments));
            }

            foreach (var ticket in _repository.GetTickets().Where(t => t.Status != MaintenanceStatus.Resolved))
            {
                var prop = _repository.GetPropertyById(ticket.PropertyId);
                Notifications.Add(new NotificationItem(
                    $"Maintenance: {ticket.Title}",
                    $"{prop?.Name ?? "Property"} · {ticket.Category} ({ticket.Priority})",
                    ticket.CreatedAt.ToLocalTime().ToString("MMM d"),
                    ticket.Priority.ToString(),
                    ticket.Priority == MaintenancePriority.Urgent ? BadgeTone.Danger : BadgeTone.Warning,
                    AppSection.Maintenance));
            }

            foreach (var tenant in _repository.GetTenants().Where(t => t.LeaseStatus == LeaseStatus.ExpiringSoon))
            {
                var prop = _repository.GetPropertyById(tenant.PropertyId ?? Guid.Empty);
                Notifications.Add(new NotificationItem(
                    "Lease Expiring Soon",
                    $"{tenant.FullName} at {prop?.Name ?? "Property"} ends on {tenant.LeaseEnd:MMM d, yyyy}.",
                    "Renewal",
                    "Lease",
                    BadgeTone.Info,
                    AppSection.Tenants));
            }
        }

        UnreadCount = Notifications.Count;
    }

    [RelayCommand]
    private void OpenItem(NotificationItem? item)
    {
        if (item is not null)
        {
            _navigation.NavigateTo(item.TargetSection);
        }
    }

    [RelayCommand]
    private void MarkAllRead()
    {
        UnreadCount = 0;
    }
}
