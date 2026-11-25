using System;

namespace Narrpraty.Models;

public sealed class Tenant
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string Phone { get; set; }
    public Guid? PropertyId { get; set; }
    public Guid? UnitId { get; set; }
    public DateTime LeaseStart { get; set; }
    public DateTime LeaseEnd { get; set; }
    public decimal MonthlyRent { get; set; }
    public decimal SecurityDeposit { get; set; }
    public LeaseStatus LeaseStatus { get; set; } = LeaseStatus.Active;
}
