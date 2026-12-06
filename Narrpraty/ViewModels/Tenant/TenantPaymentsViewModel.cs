using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Models;
using Narrpraty.Services;

namespace Narrpraty.ViewModels.Tenant;

public partial class TenantPaymentsViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;
    private Guid _tenantId;

    [ObservableProperty]
    public partial string AmountDueFormatted { get; set; } = "$0";

    [ObservableProperty]
    public partial string PaidTotalFormatted { get; set; } = "$0";

    [ObservableProperty]
    public partial bool HasBalanceDue { get; set; }

    [ObservableProperty]
    public partial string SelectedPaymentMethod { get; set; } = "ACH Transfer";

    [ObservableProperty]
    public partial string ConfirmationMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsWideLayout { get; set; } = true;

    public string[] PaymentMethods { get; } = ["ACH Transfer", "Debit / Credit Card", "Bank Wire"];
    public ObservableCollection<PaymentRowItem> Payments { get; } = [];

    public TenantPaymentsViewModel(IPropertyRepository repository)
    {
        _repository = repository;
        _repository.DataChanged += Refresh;
    }

    public void SetTenant(Guid tenantId)
    {
        _tenantId = tenantId;
        ConfirmationMessage = string.Empty;
        Refresh();
    }

    public void Refresh()
    {
        var tenant = _repository.GetTenantById(_tenantId) ?? _repository.GetTenants().FirstOrDefault();
        if (tenant is null) return;

        var cur = _repository.GetSettings().CurrencySymbol;
        var all = _repository.GetPayments().Where(p => p.TenantId == tenant.Id).ToList();

        var due = all.Where(p => p.Status != PaymentStatus.Paid).Sum(p => p.Amount);
        var paid = all.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount);

        AmountDueFormatted = $"{cur}{due:N0}";
        PaidTotalFormatted = $"{cur}{paid:N0}";
        HasBalanceDue = due > 0;

        Payments.Clear();
        foreach (var p in all)
        {
            var prop = _repository.GetPropertyById(p.PropertyId);
            var unit = _repository.GetUnitById(p.UnitId);
            Payments.Add(new PaymentRowItem(
                p,
                string.IsNullOrWhiteSpace(p.PeriodLabel) ? "Monthly Rent" : p.PeriodLabel,
                $"{prop?.Name ?? "Property"} · Unit {unit?.UnitNumber ?? "-"}",
                cur));
        }
    }

    [RelayCommand]
    private void PayNow(PaymentRowItem? item)
    {
        if (item is null) return;
        _repository.MarkPaymentPaid(item.Model.Id, SelectedPaymentMethod);
        ConfirmationMessage = $"Payment of {item.AmountFormatted} via {SelectedPaymentMethod} confirmed.";
    }

    [RelayCommand]
    private void PayAllDue()
    {
        var unpaid = Payments.Where(p => p.CanMarkPaid).ToList();
        foreach (var item in unpaid)
        {
            _repository.MarkPaymentPaid(item.Model.Id, SelectedPaymentMethod);
        }

        if (unpaid.Count > 0)
        {
            ConfirmationMessage = $"All due rent settled via {SelectedPaymentMethod}.";
        }
    }
}
