namespace Narrpraty.Services;

public enum AppSection
{
    Dashboard,
    Properties,
    Tenants,
    Portfolio,
    Payments,
    Maintenance,
    Settings,
    Notifications,
    Profile,
    TenantHome,
    TenantLease,
    TenantPayments,
    TenantMaintenance
}

public interface INavigationService
{
    event System.Action<AppSection>? NavigationRequested;
    void NavigateTo(AppSection section);
}

public sealed class NavigationService : INavigationService
{
    public event System.Action<AppSection>? NavigationRequested;

    public void NavigateTo(AppSection section)
    {
        NavigationRequested?.Invoke(section);
    }
}
