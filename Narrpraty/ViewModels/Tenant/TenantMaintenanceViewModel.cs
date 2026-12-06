using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Models;
using Narrpraty.Services;

namespace Narrpraty.ViewModels.Tenant;

public partial class TenantMaintenanceViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;
    private Guid _tenantId;

    [ObservableProperty]
    public partial bool IsAddingRequest { get; set; }

    [ObservableProperty]
    public partial string NewTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewDescription { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewCategory { get; set; } = "Plumbing";

    [ObservableProperty]
    public partial MaintenancePriority NewPriority { get; set; } = MaintenancePriority.Normal;

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    public string[] Categories { get; } = ["Plumbing", "Electrical", "HVAC", "Appliance", "General"];
    public MaintenancePriority[] Priorities { get; } = Enum.GetValues<MaintenancePriority>();
    public ObservableCollection<TicketListItem> Tickets { get; } = [];

    public TenantMaintenanceViewModel(IPropertyRepository repository)
    {
        _repository = repository;
        _repository.DataChanged += Refresh;
    }

    public void SetTenant(Guid tenantId)
    {
        _tenantId = tenantId;
        StatusMessage = string.Empty;
        Refresh();
    }

    public void Refresh()
    {
        var tenant = _repository.GetTenantById(_tenantId) ?? _repository.GetTenants().FirstOrDefault();
        if (tenant is null) return;

        var cur = _repository.GetSettings().CurrencySymbol;
        var list = _repository.GetTickets()
            .Where(t => t.TenantId == tenant.Id)
            .ToList();

        Tickets.Clear();
        foreach (var t in list)
        {
            var prop = _repository.GetPropertyById(t.PropertyId);
            var unit = t.UnitId is { } uid ? _repository.GetUnitById(uid) : null;
            Tickets.Add(new TicketListItem(
                t,
                prop?.Name ?? "Property",
                unit?.UnitNumber ?? "-",
                cur));
        }
    }

    [RelayCommand]
    private void ToggleAddRequest()
    {
        IsAddingRequest = !IsAddingRequest;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private void SubmitRequest()
    {
        var tenant = _repository.GetTenantById(_tenantId) ?? _repository.GetTenants().FirstOrDefault();
        if (tenant is null || string.IsNullOrWhiteSpace(NewTitle))
            return;

        var ticket = new MaintenanceTicket
        {
            PropertyId = tenant.PropertyId ?? _repository.GetProperties().FirstOrDefault()?.Id ?? Guid.Empty,
            UnitId = tenant.UnitId,
            TenantId = tenant.Id,
            Title = NewTitle.Trim(),
            Description = string.IsNullOrWhiteSpace(NewDescription) ? "Submitted by tenant." : NewDescription.Trim(),
            Category = NewCategory,
            Priority = NewPriority,
            Status = MaintenanceStatus.Open,
            EstimatedCost = 0m
        };

        _repository.AddTicket(ticket);
        NewTitle = string.Empty;
        NewDescription = string.Empty;
        IsAddingRequest = false;
        StatusMessage = "Repair request submitted to your property manager.";
    }
}
