using System;

namespace Narrpraty.Models;

public sealed class Unit
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid PropertyId { get; init; }
    public required string UnitNumber { get; set; }
    public int Bedrooms { get; set; }
    public double Bathrooms { get; set; }
    public int SquareFeet { get; set; }
    public decimal MonthlyRent { get; set; }
    public UnitStatus Status { get; set; } = UnitStatus.Vacant;
}
