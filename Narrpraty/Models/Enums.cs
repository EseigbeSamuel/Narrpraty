namespace Narrpraty.Models;

public enum PropertyType
{
    MultiFamily,
    SingleFamily,
    Commercial,
    MixedUse
}

public enum UnitStatus
{
    Occupied,
    Vacant,
    Maintenance
}

public enum LeaseStatus
{
    Active,
    ExpiringSoon,
    Ended
}

public enum PaymentStatus
{
    Paid,
    Pending,
    Overdue
}

public enum MaintenancePriority
{
    Urgent,
    High,
    Normal,
    Low
}

public enum MaintenanceStatus
{
    Open,
    InProgress,
    Resolved
}

public enum ThemePreference
{
    System,
    Light,
    Dark
}

public enum UserRole
{
    Landlord,
    Tenant
}
