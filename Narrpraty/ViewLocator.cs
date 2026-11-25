using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Narrpraty.ViewModels;
using Narrpraty.ViewModels.Auth;
using Narrpraty.Views;
using Narrpraty.Views.Auth;

namespace Narrpraty;

/// <summary>
/// AOT-safe explicit ViewLocator mapping ViewModels to Views without reflection.
/// </summary>
public sealed class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        return param switch
        {
            LoginViewModel => new LoginView(),
            SignUpViewModel => new SignUpView(),
            ForgotPasswordViewModel => new ForgotPasswordView(),
            OtpViewModel => new OtpView(),
            ResetPasswordViewModel => new ResetPasswordView(),
            DashboardViewModel => new DashboardView(),
            PropertiesViewModel => new PropertiesView(),
            TenantsViewModel => new TenantsView(),
            PortfolioMergedViewModel => new PortfolioMergedView(),
            PaymentsViewModel => new PaymentsView(),
            MaintenanceViewModel => new MaintenanceView(),
            SettingsViewModel => new SettingsView(),
            NotificationsViewModel => new NotificationsView(),
            ProfileViewModel => new ProfileView(),
            _ => new TextBlock { Text = $"View not registered for {param?.GetType().Name}" }
        };
    }

    public bool Match(object? data) => data is ViewModelBase;
}
