using System;

namespace Narrpraty.Models;

public sealed class RentPayment
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid PropertyId { get; init; }
    public Guid UnitId { get; init; }
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? PaidDate { get; set; }
    public PaymentStatus Status { get; set; }
    public string PaymentMethod { get; set; } = "ACH Transfer";
    public string PeriodLabel { get; set; } = string.Empty;
}
