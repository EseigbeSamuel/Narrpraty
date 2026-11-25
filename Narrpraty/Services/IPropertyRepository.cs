using System;
using System.Collections.Generic;
using Narrpraty.Models;

namespace Narrpraty.Services;

public interface IPropertyRepository
{
    event Action? DataChanged;

    IReadOnlyList<Property> GetProperties();
    IReadOnlyList<Unit> GetUnits(Guid? propertyId = null);
    IReadOnlyList<Tenant> GetTenants();
    IReadOnlyList<RentPayment> GetPayments();
    IReadOnlyList<MaintenanceTicket> GetTickets();
    AppSettings GetSettings();

    Property? GetPropertyById(Guid id);
    Unit? GetUnitById(Guid id);
    Tenant? GetTenantById(Guid id);

    void AddProperty(Property property);
    void AddUnit(Unit unit);
    void AddTenant(Tenant tenant);
    void MarkPaymentPaid(Guid paymentId, string method = "ACH Transfer");
    void AddPayment(RentPayment payment);
    void AddTicket(MaintenanceTicket ticket);
    void UpdateTicketStatus(Guid ticketId, MaintenanceStatus status);
    void UpdateSettings(AppSettings settings);
    void ResetDemoData();
}
