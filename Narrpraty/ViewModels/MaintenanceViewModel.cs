using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Controls;
using Narrpraty.Models;
using Narrpraty.Services;

namespace Narrpraty.ViewModels;

public sealed record TicketListItem(
    MaintenanceTicket Model,
    string PropertyName,
    string UnitNumber,
    string CurrencySymbol)
{
    public string Location => UnitNumber == "-" ? PropertyName : $"{PropertyName} · Unit {UnitNumber}";
    public string CostFormatted => $"{CurrencySymbol}{Model.EstimatedCost:N0}";
    public string CreatedFormatted => Model.CreatedAt.ToLocalTime().ToString("MMM d, yyyy");
    public bool CanStart => Model.Status == MaintenanceStatus.Open;
    public bool CanResolve => Model.Status != MaintenanceStatus.Resolved;

    public string StatusLabel => Model.Status switch
    {
        MaintenanceStatus.Open => "Open",
        MaintenanceStatus.InProgress => "In Progress",
        MaintenanceStatus.Resolved => "Resolved",
        _ => Model.Status.ToString()
    };

    public BadgeTone StatusTone => Model.Status switch
    {
        MaintenanceStatus.Open => BadgeTone.Danger,
        MaintenanceStatus.InProgress => BadgeTone.Warning,
        MaintenanceStatus.Resolved => BadgeTone.Success,
        _ => BadgeTone.Neutral
    };

    public BadgeTone PriorityTone => Model.Priority switch
    {
        MaintenancePriority.Urgent => BadgeTone.Danger,
        MaintenancePriority.High => BadgeTone.Warning,
        MaintenancePriority.Normal => BadgeTone.Info,
        MaintenancePriority.Low => BadgeTone.Neutral,
        _ => BadgeTone.Neutral
    };
}

public partial class MaintenanceViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;

    [ObservableProperty]
    public partial string StatusFilter { get; set; } = "All";

    [ObservableProperty]
    public partial TicketListItem? SelectedTicket { get; set; }

    [ObservableProperty]
    public partial bool IsAddingTicket { get; set; }

    [ObservableProperty]
    public partial string NewTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewDescription { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewCategory { get; set; } = "Plumbing";

    [ObservableProperty]
    public partial MaintenancePriority NewPriority { get; set; } = MaintenancePriority.Normal;

    [ObservableProperty]
    public partial Property? SelectedPropertyForTicket { get; set; }

    [ObservableProperty]
    public partial string NewEstimatedCost { get; set; } = "150";

    [ObservableProperty]
    public partial bool IsWideLayout { get; set; } = true;

    [ObservableProperty]
    public partial bool IsMobileDetailOpen { get; set; }

    public bool ShowListPane => IsWideLayout || !IsMobileDetailOpen;
    public bool ShowDetailPane => IsWideLayout || IsMobileDetailOpen;

    public MaintenancePriority[] Priorities { get; } = Enum.GetValues<MaintenancePriority>();
    public string[] Categories { get; } = ["Plumbing", "Electrical", "HVAC", "Appliance", "General"];
    public ObservableCollection<Property> AvailableProperties { get; } = [];
    public ObservableCollection<TicketListItem> Tickets { get; } = [];

    public bool IsFilterAll => StatusFilter == "All";
    public bool IsFilterOpen => StatusFilter == "Open";
    public bool IsFilterInProgress => StatusFilter == "InProgress";
    public bool IsFilterResolved => StatusFilter == "Resolved";

    public MaintenanceViewModel(IPropertyRepository repository)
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
    private void OpenTicketDetail(TicketListItem? item)
    {
        if (item is null) return;
        SelectedTicket = item;
        if (!IsWideLayout) IsMobileDetailOpen = true;
    }

    [RelayCommand]
    private void BackToList() => IsMobileDetailOpen = false;

    partial void OnStatusFilterChanged(string value)
    {
        OnPropertyChanged(nameof(IsFilterAll));
        OnPropertyChanged(nameof(IsFilterOpen));
        OnPropertyChanged(nameof(IsFilterInProgress));
        OnPropertyChanged(nameof(IsFilterResolved));
        Refresh();
    }

    public void Refresh()
    {
        var prevId = SelectedTicket?.Model.Id;
        var cur = _repository.GetSettings().CurrencySymbol;

        AvailableProperties.Clear();
        foreach (var p in _repository.GetProperties())
            AvailableProperties.Add(p);
        SelectedPropertyForTicket ??= AvailableProperties.FirstOrDefault();

        var all = _repository.GetTickets();
        var filtered = StatusFilter switch
        {
            "Open" => all.Where(t => t.Status == MaintenanceStatus.Open),
            "InProgress" => all.Where(t => t.Status == MaintenanceStatus.InProgress),
            "Resolved" => all.Where(t => t.Status == MaintenanceStatus.Resolved),
            _ => all
        };

        Tickets.Clear();
        foreach (var t in filtered)
        {
            var prop = _repository.GetPropertyById(t.PropertyId);
            var unit = t.UnitId is { } uid ? _repository.GetUnitById(uid) : null;
            Tickets.Add(new TicketListItem(
                t,
                prop?.Name ?? "Property",
                unit?.UnitNumber ?? "-",
                cur));
        }

        SelectedTicket = Tickets.FirstOrDefault(t => t.Model.Id == prevId)
                         ?? Tickets.FirstOrDefault();
    }

    [RelayCommand]
    private void SetFilter(string filter) => StatusFilter = filter;

    [RelayCommand]
    private void ToggleAddTicket() => IsAddingTicket = !IsAddingTicket;

    [RelayCommand]
    private void SaveNewTicket()
    {
        if (string.IsNullOrWhiteSpace(NewTitle) || SelectedPropertyForTicket is null)
            return;

        decimal.TryParse(NewEstimatedCost, out var cost);

        var ticket = new MaintenanceTicket
        {
            PropertyId = SelectedPropertyForTicket.Id,
            Title = NewTitle.Trim(),
            Description = string.IsNullOrWhiteSpace(NewDescription) ? "Reported via Narrpraty." : NewDescription.Trim(),
            Category = NewCategory,
            Priority = NewPriority,
            Status = MaintenanceStatus.Open,
            EstimatedCost = cost > 0 ? cost : 150m
        };

        _repository.AddTicket(ticket);
        NewTitle = string.Empty;
        NewDescription = string.Empty;
        IsAddingTicket = false;
        SelectedTicket = Tickets.FirstOrDefault(t => t.Model.Id == ticket.Id);
    }

    [RelayCommand]
    private void StartWork()
    {
        if (SelectedTicket is null) return;
        _repository.UpdateTicketStatus(SelectedTicket.Model.Id, MaintenanceStatus.InProgress);
    }

    [RelayCommand]
    private void ResolveTicket()
    {
        if (SelectedTicket is null) return;
        _repository.UpdateTicketStatus(SelectedTicket.Model.Id, MaintenanceStatus.Resolved);
    }
}
