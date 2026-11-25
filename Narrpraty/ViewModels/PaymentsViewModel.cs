using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Controls;
using Narrpraty.Models;
using Narrpraty.Services;

namespace Narrpraty.ViewModels;

public sealed record PaymentRowItem(
    RentPayment Model,
    string TenantName,
    string PropertyUnitLabel,
    string CurrencySymbol)
{
    public string AmountFormatted => $"{CurrencySymbol}{Model.Amount:N0}";
    public string DueDateFormatted => Model.DueDate.ToString("MMM d, yyyy");
    public string PaidDateFormatted => Model.PaidDate?.ToString("MMM d, yyyy") ?? "—";
    public bool CanMarkPaid => Model.Status != PaymentStatus.Paid;

    public BadgeTone StatusTone => Model.Status switch
    {
        PaymentStatus.Paid => BadgeTone.Success,
        PaymentStatus.Pending => BadgeTone.Warning,
        PaymentStatus.Overdue => BadgeTone.Danger,
        _ => BadgeTone.Neutral
    };
}

public partial class PaymentsViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;

    [ObservableProperty]
    public partial string SelectedFilter { get; set; } = "All";

    [ObservableProperty]
    public partial string CollectedTotal { get; set; } = "$0";

    [ObservableProperty]
    public partial string PendingTotal { get; set; } = "$0";

    [ObservableProperty]
    public partial string OverdueTotal { get; set; } = "$0";

    [ObservableProperty]
    public partial bool IsWideLayout { get; set; } = true;

    public ObservableCollection<PaymentRowItem> Payments { get; } = [];

    public bool IsFilterAll => SelectedFilter == "All";
    public bool IsFilterPaid => SelectedFilter == "Paid";
    public bool IsFilterPending => SelectedFilter == "Pending";
    public bool IsFilterOverdue => SelectedFilter == "Overdue";

    public PaymentsViewModel(IPropertyRepository repository)
    {
        _repository = repository;
        _repository.DataChanged += Refresh;
        Refresh();
    }

    partial void OnSelectedFilterChanged(string value)
    {
        OnPropertyChanged(nameof(IsFilterAll));
        OnPropertyChanged(nameof(IsFilterPaid));
        OnPropertyChanged(nameof(IsFilterPending));
        OnPropertyChanged(nameof(IsFilterOverdue));
        Refresh();
    }

    public void Refresh()
    {
        var cur = _repository.GetSettings().CurrencySymbol;
        var all = _repository.GetPayments();

        CollectedTotal = $"{cur}{all.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount):N0}";
        PendingTotal = $"{cur}{all.Where(p => p.Status == PaymentStatus.Pending).Sum(p => p.Amount):N0}";
        OverdueTotal = $"{cur}{all.Where(p => p.Status == PaymentStatus.Overdue).Sum(p => p.Amount):N0}";

        var filtered = SelectedFilter switch
        {
            "Paid" => all.Where(p => p.Status == PaymentStatus.Paid),
            "Pending" => all.Where(p => p.Status == PaymentStatus.Pending),
            "Overdue" => all.Where(p => p.Status == PaymentStatus.Overdue),
            _ => all
        };

        Payments.Clear();
        foreach (var p in filtered)
        {
            var tenant = _repository.GetTenantById(p.TenantId);
            var prop = _repository.GetPropertyById(p.PropertyId);
            var unit = _repository.GetUnitById(p.UnitId);
            Payments.Add(new PaymentRowItem(
                p,
                tenant?.FullName ?? "Tenant",
                $"{prop?.Name ?? "Property"} · Unit {unit?.UnitNumber ?? "-"}",
                cur));
        }
    }

    [RelayCommand]
    private void SetFilter(string filter) => SelectedFilter = filter;

    [RelayCommand]
    private void MarkAsPaid(PaymentRowItem? item)
    {
        if (item is null)
            return;

        _repository.MarkPaymentPaid(item.Model.Id);
    }
}
