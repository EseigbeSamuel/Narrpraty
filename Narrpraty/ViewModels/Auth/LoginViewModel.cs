using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Models;

namespace Narrpraty.ViewModels.Auth;

public partial class LoginViewModel : ViewModelBase
{
    private readonly Action<string, UserRole> _onLoginSuccess;
    private readonly Action _onGoToSignUp;
    private readonly Action _onGoToForgotPassword;
    private readonly Dictionary<string, (string Password, UserRole Role)> _accounts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["landlord@narrparty.com"] = ("landlord123", UserRole.Landlord),
        ["tenant@narrparty.com"] = ("tenant123", UserRole.Tenant)
    };

    [ObservableProperty]
    public partial UserRole SelectedRole { get; set; } = UserRole.Landlord;

    [ObservableProperty]
    public partial string Email { get; set; } = "landlord@narrparty.com";

    [ObservableProperty]
    public partial string Password { get; set; } = "landlord123";

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SuccessMessage { get; set; } = string.Empty;

    public bool IsLandlord => SelectedRole == UserRole.Landlord;
    public bool IsTenant => SelectedRole == UserRole.Tenant;

    public LoginViewModel(
        Action<string, UserRole> onLoginSuccess,
        Action onGoToSignUp,
        Action onGoToForgotPassword)
    {
        _onLoginSuccess = onLoginSuccess;
        _onGoToSignUp = onGoToSignUp;
        _onGoToForgotPassword = onGoToForgotPassword;
    }

    public void RegisterAccount(string email, string password, UserRole role)
    {
        _accounts[email.Trim()] = (password, role);
    }

    partial void OnSelectedRoleChanged(UserRole value)
    {
        OnPropertyChanged(nameof(IsLandlord));
        OnPropertyChanged(nameof(IsTenant));
        ErrorMessage = string.Empty;

        if (value == UserRole.Tenant)
        {
            Email = "tenant@narrparty.com";
            Password = "tenant123";
        }
        else
        {
            Email = "landlord@narrparty.com";
            Password = "landlord123";
        }
    }

    [RelayCommand]
    private void SelectLandlord() => SelectedRole = UserRole.Landlord;

    [RelayCommand]
    private void SelectTenant() => SelectedRole = UserRole.Tenant;

    [RelayCommand]
    private void SignIn()
    {
        ErrorMessage = string.Empty;
        var email = Email.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Please enter both your email and password.";
            return;
        }

        if (!_accounts.TryGetValue(email, out var account) || account.Password != Password)
        {
            ErrorMessage = "Invalid email or password.";
            return;
        }

        SuccessMessage = string.Empty;
        _onLoginSuccess(email, account.Role);
    }

    [RelayCommand]
    private void GoToSignUp()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        _onGoToSignUp();
    }

    [RelayCommand]
    private void GoToForgotPassword()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        _onGoToForgotPassword();
    }
}
