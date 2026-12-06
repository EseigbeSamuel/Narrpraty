using System;
using System.Collections.Generic;
using System.Linq;
using Narrpraty.Models;

namespace Narrpraty.Services;

public sealed class InMemoryPropertyRepository : IPropertyRepository
{
    private readonly JsonPersistenceService _persistence;
    private PortfolioSnapshot _snapshot;

    public event Action? DataChanged;

    public bool IsPersistenceAvailable => _persistence.IsFilePersistenceAvailable;

    public InMemoryPropertyRepository(JsonPersistenceService persistence)
    {
        _persistence = persistence;
        _snapshot = _persistence.Load() ?? CreateDemoSnapshot();
    }

    public IReadOnlyList<Property> GetProperties() => _snapshot.Properties;

    public IReadOnlyList<Unit> GetUnits(Guid? propertyId = null) =>
        propertyId is null
            ? _snapshot.Units
            : _snapshot.Units.Where(u => u.PropertyId == propertyId.Value).ToList();

    public IReadOnlyList<Tenant> GetTenants() => _snapshot.Tenants;

    public IReadOnlyList<RentPayment> GetPayments() => _snapshot.Payments;

    public IReadOnlyList<MaintenanceTicket> GetTickets() => _snapshot.Tickets;

    public AppSettings GetSettings() => _snapshot.Settings;

    public Property? GetPropertyById(Guid id) =>
        _snapshot.Properties.FirstOrDefault(p => p.Id == id);

    public Unit? GetUnitById(Guid id) =>
        _snapshot.Units.FirstOrDefault(u => u.Id == id);

    public Tenant? GetTenantById(Guid id) =>
        _snapshot.Tenants.FirstOrDefault(t => t.Id == id);

    public void AddProperty(Property property)
    {
        _snapshot.Properties.Insert(0, property);
        PersistAndNotify();
    }

    public void AddUnit(Unit unit)
    {
        _snapshot.Units.Add(unit);
        PersistAndNotify();
    }

    public void AddTenant(Tenant tenant)
    {
        _snapshot.Tenants.Insert(0, tenant);
        if (tenant.UnitId is { } unitId)
        {
            var unit = _snapshot.Units.FirstOrDefault(u => u.Id == unitId);
            if (unit is not null)
                unit.Status = UnitStatus.Occupied;
        }
        PersistAndNotify();
    }

    public void MarkPaymentPaid(Guid paymentId, string method = "ACH Transfer")
    {
        var payment = _snapshot.Payments.FirstOrDefault(p => p.Id == paymentId);
        if (payment is null)
            return;

        payment.Status = PaymentStatus.Paid;
        payment.PaidDate = DateTime.Today;
        payment.PaymentMethod = method;
        PersistAndNotify();
    }

    public void AddPayment(RentPayment payment)
    {
        _snapshot.Payments.Insert(0, payment);
        PersistAndNotify();
    }

    public void AddTicket(MaintenanceTicket ticket)
    {
        _snapshot.Tickets.Insert(0, ticket);
        PersistAndNotify();
    }

    public void UpdateTicketStatus(Guid ticketId, MaintenanceStatus status)
    {
        var ticket = _snapshot.Tickets.FirstOrDefault(t => t.Id == ticketId);
        if (ticket is null)
            return;

        ticket.Status = status;
        ticket.ResolvedAt = status == MaintenanceStatus.Resolved ? DateTime.UtcNow : null;
        PersistAndNotify();
    }

    public void UpdateSettings(AppSettings settings)
    {
        _snapshot.Settings = settings;
        PersistAndNotify();
    }

    public void ResetDemoData()
    {
        _persistence.Clear();
        _snapshot = CreateDemoSnapshot();
        PersistAndNotify();
    }

    private void PersistAndNotify()
    {
        _persistence.Save(_snapshot);
        DataChanged?.Invoke();
    }

    private static PortfolioSnapshot CreateDemoSnapshot()
    {
        var now = DateTime.Today;
        var period = now.ToString("MMMM yyyy");

        var prop1 = new Property
        {
            Name = "Oakwood Residences",
            Address = "412 Oakwood Ave",
            CityStateZip = "Austin, TX 78704",
            Type = PropertyType.MultiFamily,
            Notes = "4-unit boutique apartment building near South Congress."
        };
        var prop2 = new Property
        {
            Name = "Harborview Lofts",
            Address = "88 Marina Blvd",
            CityStateZip = "Seattle, WA 98101",
            Type = PropertyType.MixedUse,
            Notes = "Ground-floor retail plus 3 residential lofts."
        };
        var prop3 = new Property
        {
            Name = "Maple Crest Villa",
            Address = "1905 Maple St",
            CityStateZip = "Denver, CO 80205",
            Type = PropertyType.SingleFamily,
            Notes = "Renovated 3BR single-family home with detached garage."
        };

        var u101 = new Unit { PropertyId = prop1.Id, UnitNumber = "101", Bedrooms = 2, Bathrooms = 1, SquareFeet = 880, MonthlyRent = 1850m, Status = UnitStatus.Occupied };
        var u102 = new Unit { PropertyId = prop1.Id, UnitNumber = "102", Bedrooms = 2, Bathrooms = 2, SquareFeet = 960, MonthlyRent = 2050m, Status = UnitStatus.Occupied };
        var u103 = new Unit { PropertyId = prop1.Id, UnitNumber = "201", Bedrooms = 1, Bathrooms = 1, SquareFeet = 690, MonthlyRent = 1550m, Status = UnitStatus.Vacant };
        var u104 = new Unit { PropertyId = prop1.Id, UnitNumber = "202", Bedrooms = 2, Bathrooms = 2, SquareFeet = 980, MonthlyRent = 2100m, Status = UnitStatus.Occupied };

        var u201 = new Unit { PropertyId = prop2.Id, UnitNumber = "Suite A", Bedrooms = 0, Bathrooms = 1, SquareFeet = 1400, MonthlyRent = 3400m, Status = UnitStatus.Occupied };
        var u202 = new Unit { PropertyId = prop2.Id, UnitNumber = "Loft 2B", Bedrooms = 1, Bathrooms = 1.5, SquareFeet = 920, MonthlyRent = 2350m, Status = UnitStatus.Occupied };
        var u203 = new Unit { PropertyId = prop2.Id, UnitNumber = "Loft 3A", Bedrooms = 2, Bathrooms = 2, SquareFeet = 1150, MonthlyRent = 2750m, Status = UnitStatus.Maintenance };

        var u301 = new Unit { PropertyId = prop3.Id, UnitNumber = "Main", Bedrooms = 3, Bathrooms = 2.5, SquareFeet = 1850, MonthlyRent = 2900m, Status = UnitStatus.Occupied };

        var t1 = new Tenant
        {
            FullName = "Elena Rostova",
            Email = "elena.rostova@email.com",
            Phone = "(512) 555-0142",
            PropertyId = prop1.Id,
            UnitId = u101.Id,
            LeaseStart = now.AddMonths(-8),
            LeaseEnd = now.AddMonths(4),
            MonthlyRent = u101.MonthlyRent,
            SecurityDeposit = 1850m,
            LeaseStatus = LeaseStatus.Active
        };
        var t2 = new Tenant
        {
            FullName = "Marcus Vance",
            Email = "tenant@narrparty.com",
            Phone = "(512) 555-0198",
            PropertyId = prop1.Id,
            UnitId = u102.Id,
            LeaseStart = now.AddMonths(-11),
            LeaseEnd = now.AddDays(22),
            MonthlyRent = u102.MonthlyRent,
            SecurityDeposit = 2050m,
            LeaseStatus = LeaseStatus.ExpiringSoon
        };
        var t3 = new Tenant
        {
            FullName = "Priya Nair",
            Email = "priya.nair@email.com",
            Phone = "(512) 555-0174",
            PropertyId = prop1.Id,
            UnitId = u104.Id,
            LeaseStart = now.AddMonths(-3),
            LeaseEnd = now.AddMonths(9),
            MonthlyRent = u104.MonthlyRent,
            SecurityDeposit = 2100m,
            LeaseStatus = LeaseStatus.Active
        };
        var t4 = new Tenant
        {
            FullName = "Northwind Roasters LLC",
            Email = "billing@northwindcoffee.co",
            Phone = "(206) 555-0115",
            PropertyId = prop2.Id,
            UnitId = u201.Id,
            LeaseStart = now.AddMonths(-18),
            LeaseEnd = now.AddMonths(18),
            MonthlyRent = u201.MonthlyRent,
            SecurityDeposit = 6800m,
            LeaseStatus = LeaseStatus.Active
        };
        var t5 = new Tenant
        {
            FullName = "Daniel Kim",
            Email = "daniel.kim@email.com",
            Phone = "(206) 555-0163",
            PropertyId = prop2.Id,
            UnitId = u202.Id,
            LeaseStart = now.AddMonths(-6),
            LeaseEnd = now.AddMonths(6),
            MonthlyRent = u202.MonthlyRent,
            SecurityDeposit = 2350m,
            LeaseStatus = LeaseStatus.Active
        };
        var t6 = new Tenant
        {
            FullName = "Sofia Alvarez",
            Email = "sofia.alvarez@email.com",
            Phone = "(303) 555-0189",
            PropertyId = prop3.Id,
            UnitId = u301.Id,
            LeaseStart = now.AddMonths(-10),
            LeaseEnd = now.AddDays(28),
            MonthlyRent = u301.MonthlyRent,
            SecurityDeposit = 2900m,
            LeaseStatus = LeaseStatus.ExpiringSoon
        };

        var payments = new List<RentPayment>
        {
            new() { TenantId = t1.Id, PropertyId = prop1.Id, UnitId = u101.Id, Amount = t1.MonthlyRent, DueDate = new DateTime(now.Year, now.Month, 1), PaidDate = new DateTime(now.Year, now.Month, 1), Status = PaymentStatus.Paid, PaymentMethod = "ACH Transfer", PeriodLabel = period },
            new() { TenantId = t2.Id, PropertyId = prop1.Id, UnitId = u102.Id, Amount = t2.MonthlyRent, DueDate = new DateTime(now.Year, now.Month, 1), PaidDate = null, Status = PaymentStatus.Overdue, PaymentMethod = "Pending", PeriodLabel = period },
            new() { TenantId = t3.Id, PropertyId = prop1.Id, UnitId = u104.Id, Amount = t3.MonthlyRent, DueDate = new DateTime(now.Year, now.Month, 1), PaidDate = new DateTime(now.Year, now.Month, 2), Status = PaymentStatus.Paid, PaymentMethod = "ACH Transfer", PeriodLabel = period },
            new() { TenantId = t4.Id, PropertyId = prop2.Id, UnitId = u201.Id, Amount = t4.MonthlyRent, DueDate = new DateTime(now.Year, now.Month, 1), PaidDate = new DateTime(now.Year, now.Month, 1), Status = PaymentStatus.Paid, PaymentMethod = "Wire", PeriodLabel = period },
            new() { TenantId = t5.Id, PropertyId = prop2.Id, UnitId = u202.Id, Amount = t5.MonthlyRent, DueDate = new DateTime(now.Year, now.Month, 5), PaidDate = null, Status = PaymentStatus.Pending, PaymentMethod = "Pending", PeriodLabel = period },
            new() { TenantId = t6.Id, PropertyId = prop3.Id, UnitId = u301.Id, Amount = t6.MonthlyRent, DueDate = new DateTime(now.Year, now.Month, 1), PaidDate = new DateTime(now.Year, now.Month, 3), Status = PaymentStatus.Paid, PaymentMethod = "Card", PeriodLabel = period }
        };

        var tickets = new List<MaintenanceTicket>
        {
            new()
            {
                PropertyId = prop1.Id,
                UnitId = u102.Id,
                TenantId = t2.Id,
                Title = "Kitchen sink slow drain & leak under P-trap",
                Description = "Water pools in the basin and drips slowly into the cabinet below.",
                Category = "Plumbing",
                Priority = MaintenancePriority.Urgent,
                Status = MaintenanceStatus.Open,
                EstimatedCost = 280m,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            },
            new()
            {
                PropertyId = prop2.Id,
                UnitId = u203.Id,
                Title = "HVAC compressor inspection before re-leasing",
                Description = "Scheduled seasonal tune-up and filter replacement while unit is vacant.",
                Category = "HVAC",
                Priority = MaintenancePriority.High,
                Status = MaintenanceStatus.InProgress,
                EstimatedCost = 450m,
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            },
            new()
            {
                PropertyId = prop3.Id,
                UnitId = u301.Id,
                TenantId = t6.Id,
                Title = "Garage door keypad battery & sensor alignment",
                Description = "Exterior keypad intermittently unresponsive; safety sensor needs alignment.",
                Category = "General",
                Priority = MaintenancePriority.Normal,
                Status = MaintenanceStatus.Open,
                EstimatedCost = 120m,
                CreatedAt = DateTime.UtcNow.AddDays(-5)
            },
            new()
            {
                PropertyId = prop2.Id,
                UnitId = u201.Id,
                TenantId = t4.Id,
                Title = "Replace hallway LED recessed fixture",
                Description = "Flickering driver in main entrance corridor.",
                Category = "Electrical",
                Priority = MaintenancePriority.Low,
                Status = MaintenanceStatus.Resolved,
                EstimatedCost = 95m,
                CreatedAt = DateTime.UtcNow.AddDays(-12),
                ResolvedAt = DateTime.UtcNow.AddDays(-9)
            }
        };

        return new PortfolioSnapshot
        {
            Properties = [prop1, prop2, prop3],
            Units = [u101, u102, u103, u104, u201, u202, u203, u301],
            Tenants = [t1, t2, t3, t4, t5, t6],
            Payments = payments,
            Tickets = tickets,
            Settings = new AppSettings()
        };
    }
}
