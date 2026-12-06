using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Models;
using Narrpraty.Services;
using Narrpraty.ViewModels.Auth;
using Narrpraty.ViewModels.Tenant;

namespace Narrpraty.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;
    private readonly INavigationService _navigation;
    private AppSection _currentSection = AppSection.Dashboard;
    private UserRole _currentRole = UserRole.Landlord;
    private string _pendingName = string.Empty;
    private string _pendingPortfolio = string.Empty;
    private UserRole _pendingSignUpRole = UserRole.Landlord;

    // Landlord ViewModels
    public DashboardViewModel Dashboard { get; }
    public PropertiesViewModel Properties { get; }
    public TenantsViewModel Tenants { get; }
    public PortfolioMergedViewModel PortfolioMerged { get; }
    public PaymentsViewModel Payments { get; }
    public MaintenanceViewModel Maintenance { get; }

    // Tenant ViewModels
    public TenantHomeViewModel TenantHome { get; }
    public TenantLeaseViewModel TenantLease { get; }
    public TenantPaymentsViewModel TenantPayments { get; }
    public TenantMaintenanceViewModel TenantMaintenance { get; }

    // Shared ViewModels
    public SettingsViewModel Settings { get; }
    public NotificationsViewModel Notifications { get; }
    public ProfileViewModel Profile { get; }

    // Auth ViewModels
    public LoginViewModel Login { get; }
    public SignUpViewModel SignUp { get; }
    public ForgotPasswordViewModel ForgotPassword { get; }
    public OtpViewModel Otp { get; }
    public ResetPasswordViewModel ResetPassword { get; }

    [ObservableProperty]
    public partial bool IsAuthenticated { get; set; }

    [ObservableProperty]
    public partial ViewModelBase CurrentAuthPage { get; set; }

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; }

    [ObservableProperty]
    public partial string PortfolioName { get; set; } = "Narrpraty";

    [ObservableProperty]
    public partial bool IsWideLayout { get; set; } = true;

    public ObservableCollection<NavigationItem> NavigationItems { get; } = [];
    public ObservableCollection<NavigationItem> MobileNavigationItems { get; } = [];

    public MainViewModel(IPropertyRepository repository, INavigationService navigation)
    {
        _repository = repository;
        _navigation = navigation;

        Dashboard = new DashboardViewModel(repository, navigation);
        Properties = new PropertiesViewModel(repository);
        Tenants = new TenantsViewModel(repository);
        PortfolioMerged = new PortfolioMergedViewModel(Properties, Tenants);
        Payments = new PaymentsViewModel(repository);
        Maintenance = new MaintenanceViewModel(repository);

        TenantHome = new TenantHomeViewModel(repository, navigation);
        TenantLease = new TenantLeaseViewModel(repository);
        TenantPayments = new TenantPaymentsViewModel(repository);
        TenantMaintenance = new TenantMaintenanceViewModel(repository);

        Settings = new SettingsViewModel(repository);
        Notifications = new NotificationsViewModel(repository, navigation);
        Profile = new ProfileViewModel(repository, navigation, Settings, SignOut);

        Login = new LoginViewModel(
            onLoginSuccess: (email, role) =>
            {
                EnterSession(role, email);
            },
            onGoToSignUp: () => CurrentAuthPage = SignUp!,
            onGoToForgotPassword: () => CurrentAuthPage = ForgotPassword!);

        SignUp = new SignUpViewModel(
            onSignUpSubmitted: (name, email, portfolio, role) =>
            {
                _pendingName = name;
                _pendingPortfolio = portfolio;
                _pendingSignUpRole = role;
                Otp!.Configure(email, OtpPurpose.SignUpVerification);
                CurrentAuthPage = Otp;
            },
            onGoToLogin: () => CurrentAuthPage = Login);

        ForgotPassword = new ForgotPasswordViewModel(
            onCodeRequested: email =>
            {
                Otp!.Configure(email, OtpPurpose.PasswordReset);
                CurrentAuthPage = Otp;
            },
            onBackToLogin: () => CurrentAuthPage = Login);

        Otp = new OtpViewModel(
            onVerified: () =>
            {
                if (Otp!.Purpose == OtpPurpose.SignUpVerification)
                {
                    if (_pendingSignUpRole == UserRole.Tenant)
                    {
                        var vacantUnit = _repository.GetUnits().FirstOrDefault(u => u.Status == UnitStatus.Vacant);
                        var newTenant = new Models.Tenant
                        {
                            FullName = _pendingName,
                            Email = Otp.TargetEmail,
                            Phone = "(555) 010-2040",
                            PropertyId = vacantUnit?.PropertyId,
                            UnitId = vacantUnit?.Id,
                            LeaseStart = DateTime.Today,
                            LeaseEnd = DateTime.Today.AddYears(1),
                            MonthlyRent = vacantUnit?.MonthlyRent ?? 1800m,
                            SecurityDeposit = vacantUnit?.MonthlyRent ?? 1800m,
                            LeaseStatus = LeaseStatus.Active
                        };
                        _repository.AddTenant(newTenant);
                        EnterSession(UserRole.Tenant, Otp.TargetEmail, newTenant.Id);
                    }
                    else
                    {
                        var s = _repository.GetSettings();
                        s.PortfolioName = _pendingPortfolio;
                        _repository.UpdateSettings(s);
                        EnterSession(UserRole.Landlord, Otp.TargetEmail, overrideName: _pendingName);
                    }
                }
                else
                {
                    CurrentAuthPage = ResetPassword!;
                }
            },
            onBack: () =>
            {
                CurrentAuthPage = Otp!.Purpose == OtpPurpose.SignUpVerification ? SignUp : ForgotPassword;
            });

        ResetPassword = new ResetPasswordViewModel(
            onPasswordReset: () =>
            {
                Login.SuccessMessage = "Password reset successfully. Sign in with your new password.";
                CurrentAuthPage = Login;
            },
            onBackToLogin: () => CurrentAuthPage = Login);

        CurrentAuthPage = Login;
        CurrentPage = Dashboard;

        _navigation.NavigationRequested += NavigateToSection;
        _repository.DataChanged += SyncPortfolioName;

        SyncPortfolioName();
        RebuildNavigation(UserRole.Landlord);
        NavigateToSection(AppSection.Dashboard);
        SettingsViewModel.ApplyTheme(_repository.GetSettings().Theme);
    }

    private void EnterSession(UserRole role, string email, Guid? explicitTenantId = null, string? overrideName = null)
    {
        _currentRole = role;
        RebuildNavigation(role);

        if (role == UserRole.Tenant)
        {
            var matchedTenant = (explicitTenantId is { } id ? _repository.GetTenantById(id) : null)
                                ?? _repository.GetTenants().FirstOrDefault(t =>
                                    t.Email.Equals(email, StringComparison.OrdinalIgnoreCase))
                                ?? _repository.GetTenants().FirstOrDefault();

            if (matchedTenant is not null)
            {
                TenantHome.SetTenant(matchedTenant.Id);
                TenantLease.SetTenant(matchedTenant.Id);
                TenantPayments.SetTenant(matchedTenant.Id);
                TenantMaintenance.SetTenant(matchedTenant.Id);
                Notifications.ConfigureForRole(UserRole.Tenant, matchedTenant.Id);

                Profile.ManagerName = matchedTenant.FullName;
                Profile.ManagerRole = "Tenant";
                Profile.ManagerEmail = matchedTenant.Email;
                Profile.Initials = GetInitials(matchedTenant.FullName);
            }

            NavigateToSection(AppSection.TenantHome);
        }
        else
        {
            var displayName = string.IsNullOrWhiteSpace(overrideName) ? "Alex Morgan" : overrideName;
            Profile.ManagerName = displayName;
            Profile.ManagerRole = "Portfolio Manager";
            Profile.ManagerEmail = email;
            Profile.Initials = GetInitials(displayName);
            Notifications.ConfigureForRole(UserRole.Landlord);

            NavigateToSection(AppSection.Dashboard);
        }

        IsAuthenticated = true;
    }

    private void RebuildNavigation(UserRole role)
    {
        NavigationItems.Clear();
        MobileNavigationItems.Clear();

        if (role == UserRole.Tenant)
        {
            NavigationItems.Add(new NavigationItem(AppSection.TenantHome, "Home", "M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z"));
            NavigationItems.Add(new NavigationItem(AppSection.TenantLease, "My Lease", "M14,2H6A2,2 0 0,0 4,4V20A2,2 0 0,0 6,22H18A2,2 0 0,0 20,20V8L14,2M18,20H6V4H13V9H18V20Z"));
            NavigationItems.Add(new NavigationItem(AppSection.TenantPayments, "Payments", "M11.8,10.9C9.53,10.31 8.8,9.7 8.8,8.75C8.8,7.66 9.81,6.9 11.5,6.9C13.28,6.9 13.94,7.75 14,9H16.21C16.14,7.28 15.09,5.7 13,5.19V3H10V5.16C8.06,5.58 6.5,6.84 6.5,8.77C6.5,11.08 8.41,12.23 11.2,12.9C13.7,13.5 14.2,14.38 14.2,15.31C14.2,16 13.71,17.1 11.5,17.1C9.44,17.1 8.63,16.18 8.5,15H6.32C6.44,17.19 8.08,18.42 10,18.83V21H13V18.85C14.95,18.5 16.5,17.35 16.5,15.3C16.5,12.46 14.07,11.5 11.8,10.9Z"));
            NavigationItems.Add(new NavigationItem(AppSection.TenantMaintenance, "Repairs", "M22.7,19L13.6,9.9C14.5,7.6 14,4.9 12.1,3C10.1,1 7.1,0.6 4.7,1.7L9,6L6,9L1.6,4.7C0.4,7.1 0.9,10.1 2.9,12.1C4.8,14 7.5,14.5 9.8,13.6L18.9,22.7C19.3,23.1 19.9,23.1 20.3,22.7L22.6,20.4C23.1,20 23.1,19.3 22.7,19Z"));
            NavigationItems.Add(new NavigationItem(AppSection.Settings, "Settings", "M12,15.5A3.5,3.5 0 0,1 8.5,12A3.5,3.5 0 0,1 12,8.5A3.5,3.5 0 0,1 15.5,12A3.5,3.5 0 0,1 12,15.5M19.43,12.97C19.47,12.65 19.5,12.33 19.5,12C19.5,11.67 19.47,11.34 19.43,11L21.54,9.37C21.73,9.22 21.78,8.95 21.66,8.73L19.66,5.27C19.54,5.05 19.27,4.96 19.05,5.05L16.56,6.05C16.04,5.66 15.5,5.32 14.87,5.07L14.5,2.42C14.46,2.18 14.25,2 14,2H10C9.75,2 9.54,2.18 9.5,2.42L9.13,5.07C8.5,5.32 7.96,5.66 7.44,6.05L4.95,5.05C4.73,4.96 4.46,5.05 4.34,5.27L2.34,8.73C2.21,8.95 2.27,9.22 2.46,9.37L4.57,11C4.53,11.34 4.5,11.67 4.5,12C4.5,12.33 4.53,12.65 4.57,12.97L2.46,14.63C2.27,14.78 2.21,15.05 2.34,15.27L4.34,18.73C4.46,18.95 4.73,19.03 4.95,18.95L7.44,17.94C7.96,18.34 8.5,18.68 9.13,18.93L9.5,21.58C9.54,21.82 9.75,22 10,22H14C14.25,22 14.46,21.82 14.5,21.58L14.87,18.93C15.5,18.67 16.04,18.34 16.56,17.94L19.05,18.95C19.27,19.03 19.54,18.95 19.66,18.73L21.66,15.27C21.78,15.05 21.73,14.78 21.54,14.63L19.43,12.97Z"));

            MobileNavigationItems.Add(new NavigationItem(AppSection.TenantHome, "Home", "M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z"));
            MobileNavigationItems.Add(new NavigationItem(AppSection.TenantLease, "Lease", "M14,2H6A2,2 0 0,0 4,4V20A2,2 0 0,0 6,22H18A2,2 0 0,0 20,20V8L14,2M18,20H6V4H13V9H18V20Z"));
            MobileNavigationItems.Add(new NavigationItem(AppSection.TenantPayments, "Payments", "M11.8,10.9C9.53,10.31 8.8,9.7 8.8,8.75C8.8,7.66 9.81,6.9 11.5,6.9C13.28,6.9 13.94,7.75 14,9H16.21C16.14,7.28 15.09,5.7 13,5.19V3H10V5.16C8.06,5.58 6.5,6.84 6.5,8.77C6.5,11.08 8.41,12.23 11.2,12.9C13.7,13.5 14.2,14.38 14.2,15.31C14.2,16 13.71,17.1 11.5,17.1C9.44,17.1 8.63,16.18 8.5,15H6.32C6.44,17.19 8.08,18.42 10,18.83V21H13V18.85C14.95,18.5 16.5,17.35 16.5,15.3C16.5,12.46 14.07,11.5 11.8,10.9Z"));
            MobileNavigationItems.Add(new NavigationItem(AppSection.TenantMaintenance, "Repairs", "M22.7,19L13.6,9.9C14.5,7.6 14,4.9 12.1,3C10.1,1 7.1,0.6 4.7,1.7L9,6L6,9L1.6,4.7C0.4,7.1 0.9,10.1 2.9,12.1C4.8,14 7.5,14.5 9.8,13.6L18.9,22.7C19.3,23.1 19.9,23.1 20.3,22.7L22.6,20.4C23.1,20 23.1,19.3 22.7,19Z"));
        }
        else
        {
            NavigationItems.Add(new NavigationItem(AppSection.Dashboard, "Dashboard", "M3,13H11V3H3V13M3,21H11V15H3V21M13,21H21V11H13V21M13,3V9H21V3H13Z"));
            NavigationItems.Add(new NavigationItem(AppSection.Properties, "Properties", "M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z"));
            NavigationItems.Add(new NavigationItem(AppSection.Tenants, "Tenants", "M16,13C15.71,13 15.38,13 15.03,13.05C16.19,13.89 17,15 17,16.5V19H23V16.5C23,14.17 18.33,13 16,13M8,13C5.67,13 1,14.17 1,16.5V19H15V16.5C15,14.17 10.33,13 8,13M8,11A3,3 0 0,0 11,8A3,3 0 0,0 8,5A3,3 0 0,0 5,8A3,3 0 0,0 8,11M16,11A3,3 0 0,0 19,8A3,3 0 0,0 16,5A3,3 0 0,0 13,8A3,3 0 0,0 16,11Z"));
            NavigationItems.Add(new NavigationItem(AppSection.Payments, "Payments", "M11.8,10.9C9.53,10.31 8.8,9.7 8.8,8.75C8.8,7.66 9.81,6.9 11.5,6.9C13.28,6.9 13.94,7.75 14,9H16.21C16.14,7.28 15.09,5.7 13,5.19V3H10V5.16C8.06,5.58 6.5,6.84 6.5,8.77C6.5,11.08 8.41,12.23 11.2,12.9C13.7,13.5 14.2,14.38 14.2,15.31C14.2,16 13.71,17.1 11.5,17.1C9.44,17.1 8.63,16.18 8.5,15H6.32C6.44,17.19 8.08,18.42 10,18.83V21H13V18.85C14.95,18.5 16.5,17.35 16.5,15.3C16.5,12.46 14.07,11.5 11.8,10.9Z"));
            NavigationItems.Add(new NavigationItem(AppSection.Maintenance, "Maintenance", "M22.7,19L13.6,9.9C14.5,7.6 14,4.9 12.1,3C10.1,1 7.1,0.6 4.7,1.7L9,6L6,9L1.6,4.7C0.4,7.1 0.9,10.1 2.9,12.1C4.8,14 7.5,14.5 9.8,13.6L18.9,22.7C19.3,23.1 19.9,23.1 20.3,22.7L22.6,20.4C23.1,20 23.1,19.3 22.7,19Z"));
            NavigationItems.Add(new NavigationItem(AppSection.Settings, "Settings", "M12,15.5A3.5,3.5 0 0,1 8.5,12A3.5,3.5 0 0,1 12,8.5A3.5,3.5 0 0,1 15.5,12A3.5,3.5 0 0,1 12,15.5M19.43,12.97C19.47,12.65 19.5,12.33 19.5,12C19.5,11.67 19.47,11.34 19.43,11L21.54,9.37C21.73,9.22 21.78,8.95 21.66,8.73L19.66,5.27C19.54,5.05 19.27,4.96 19.05,5.05L16.56,6.05C16.04,5.66 15.5,5.32 14.87,5.07L14.5,2.42C14.46,2.18 14.25,2 14,2H10C9.75,2 9.54,2.18 9.5,2.42L9.13,5.07C8.5,5.32 7.96,5.66 7.44,6.05L4.95,5.05C4.73,4.96 4.46,5.05 4.34,5.27L2.34,8.73C2.21,8.95 2.27,9.22 2.46,9.37L4.57,11C4.53,11.34 4.5,11.67 4.5,12C4.5,12.33 4.53,12.65 4.57,12.97L2.46,14.63C2.27,14.78 2.21,15.05 2.34,15.27L4.34,18.73C4.46,18.95 4.73,19.03 4.95,18.95L7.44,17.94C7.96,18.34 8.5,18.68 9.13,18.93L9.5,21.58C9.54,21.82 9.75,22 10,22H14C14.25,22 14.46,21.82 14.5,21.58L14.87,18.93C15.5,18.67 16.04,18.34 16.56,17.94L19.05,18.95C19.27,19.03 19.54,18.95 19.66,18.73L21.66,15.27C21.78,15.05 21.73,14.78 21.54,14.63L19.43,12.97Z"));

            MobileNavigationItems.Add(new NavigationItem(AppSection.Dashboard, "Dashboard", "M3,13H11V3H3V13M3,21H11V15H3V21M13,21H21V11H13V21M13,3V9H21V3H13Z"));
            MobileNavigationItems.Add(new NavigationItem(AppSection.Portfolio, "Portfolio", "M10,20V14H14V20H19V12H22L12,3L2,12H5V20H10Z"));
            MobileNavigationItems.Add(new NavigationItem(AppSection.Payments, "Payments", "M11.8,10.9C9.53,10.31 8.8,9.7 8.8,8.75C8.8,7.66 9.81,6.9 11.5,6.9C13.28,6.9 13.94,7.75 14,9H16.21C16.14,7.28 15.09,5.7 13,5.19V3H10V5.16C8.06,5.58 6.5,6.84 6.5,8.77C6.5,11.08 8.41,12.23 11.2,12.9C13.7,13.5 14.2,14.38 14.2,15.31C14.2,16 13.71,17.1 11.5,17.1C9.44,17.1 8.63,16.18 8.5,15H6.32C6.44,17.19 8.08,18.42 10,18.83V21H13V18.85C14.95,18.5 16.5,17.35 16.5,15.3C16.5,12.46 14.07,11.5 11.8,10.9Z"));
            MobileNavigationItems.Add(new NavigationItem(AppSection.Maintenance, "Repairs", "M22.7,19L13.6,9.9C14.5,7.6 14,4.9 12.1,3C10.1,1 7.1,0.6 4.7,1.7L9,6L6,9L1.6,4.7C0.4,7.1 0.9,10.1 2.9,12.1C4.8,14 7.5,14.5 9.8,13.6L18.9,22.7C19.3,23.1 19.9,23.1 20.3,22.7L22.6,20.4C23.1,20 23.1,19.3 22.7,19Z"));
        }
    }

    private void SignOut()
    {
        CurrentAuthPage = Login;
        IsAuthenticated = false;
    }

    private static string GetInitials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            ? $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}"
            : name.Length > 0 ? char.ToUpperInvariant(name[0]).ToString() : "NP";
    }

    partial void OnIsWideLayoutChanged(bool value)
    {
        Properties.IsWideLayout = value;
        Tenants.IsWideLayout = value;
        Maintenance.IsWideLayout = value;
        Payments.IsWideLayout = value;
        Dashboard.IsWideLayout = value;
        TenantHome.IsWideLayout = value;
        TenantPayments.IsWideLayout = value;
        Profile.ShowMergedSettings = !value;

        if (!value && _currentSection is AppSection.Properties or AppSection.Tenants)
        {
            PortfolioMerged.IsPropertiesTab = _currentSection == AppSection.Properties;
            NavigateToSection(AppSection.Portfolio);
        }
        else if (!value && _currentSection == AppSection.Settings)
        {
            NavigateToSection(AppSection.Profile);
        }
        else if (value && _currentSection == AppSection.Portfolio)
        {
            NavigateToSection(PortfolioMerged.IsPropertiesTab ? AppSection.Properties : AppSection.Tenants);
        }
    }

    private void SyncPortfolioName()
    {
        PortfolioName = _repository.GetSettings().PortfolioName;
    }

    [RelayCommand]
    private void SelectNavigationItem(NavigationItem? item)
    {
        if (item is not null)
        {
            NavigateToSection(item.Section);
        }
    }

    [RelayCommand]
    private void OpenNotifications() => NavigateToSection(AppSection.Notifications);

    [RelayCommand]
    private void OpenProfile() => NavigateToSection(AppSection.Profile);

    private void NavigateToSection(AppSection section)
    {
        if (!IsWideLayout)
        {
            if (section == AppSection.Properties)
            {
                PortfolioMerged.IsPropertiesTab = true;
                section = AppSection.Portfolio;
            }
            else if (section == AppSection.Tenants)
            {
                PortfolioMerged.IsPropertiesTab = false;
                section = AppSection.Portfolio;
            }
            else if (section == AppSection.Settings)
            {
                section = AppSection.Profile;
            }
        }

        _currentSection = section;

        foreach (var nav in NavigationItems)
            nav.IsSelected = nav.Section == section;

        foreach (var nav in MobileNavigationItems)
            nav.IsSelected = nav.Section == section;

        CurrentPage = section switch
        {
            AppSection.Dashboard => Dashboard,
            AppSection.Properties => Properties,
            AppSection.Tenants => Tenants,
            AppSection.Portfolio => PortfolioMerged,
            AppSection.Payments => Payments,
            AppSection.Maintenance => Maintenance,
            AppSection.TenantHome => TenantHome,
            AppSection.TenantLease => TenantLease,
            AppSection.TenantPayments => TenantPayments,
            AppSection.TenantMaintenance => TenantMaintenance,
            AppSection.Settings => Settings,
            AppSection.Notifications => Notifications,
            AppSection.Profile => Profile,
            _ => _currentRole == UserRole.Tenant ? TenantHome : Dashboard
        };
    }
}
