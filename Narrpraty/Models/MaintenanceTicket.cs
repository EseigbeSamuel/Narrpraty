using System;

namespace Narrpraty.Models;

public sealed class MaintenanceTicket
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid PropertyId { get; init; }
    public Guid? UnitId { get; set; }
    public Guid? TenantId { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public string Category { get; set; } = "General";
    public MaintenancePriority Priority { get; set; } = MaintenancePriority.Normal;
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Open;
    public decimal EstimatedCost { get; set; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}
