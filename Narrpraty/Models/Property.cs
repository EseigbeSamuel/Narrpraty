using System;

namespace Narrpraty.Models;

public sealed class Property
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string Address { get; set; }
    public required string CityStateZip { get; set; }
    public PropertyType Type { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}
