using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Models;

namespace Narrpraty.ViewModels.Auth;

public partial class SignUpViewModel : ViewModelBase
{
    private readonly Action<string, string, string, UserRole> _onSignUpSubmitted;
    private readonly Action _onGoToLogin;

    [ObservableProperty]
    public partial UserRole SelectedRole { get; set; } = UserRole.Landlord;

    [ObservableProperty]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PortfolioName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ConfirmPassword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    public bool IsLandlord => SelectedRole == UserRole.Landlord;
    public bool IsTenant => SelectedRole == UserRole.Tenant;

    public SignUpViewModel(
        Action<string, string, string, UserRole> onSignUpSubmitted,
        Action onGoToLogin)
    {
        _onSignUpSubmitted = onSignUpSubmitted;
        _onGoToLogin = onGoToLogin;
    }

    partial void OnSelectedRoleChanged(UserRole value)
    {
        OnPropertyChanged(nameof(IsLandlord));
        OnPropertyChanged(nameof(IsTenant));
    }

    [RelayCommand]
    private void SelectLandlord() => SelectedRole = UserRole.Landlord;

    [RelayCommand]
    private void SelectTenant() => SelectedRole = UserRole.Tenant;

    [RelayCommand]
    private void CreateAccount()
    {
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Please fill in your name, email, and password.";
            return;
        }

        if (Password != ConfirmPassword)
        {
            ErrorMessage = "Passwords do not match.";
            return;
        }

        _onSignUpSubmitted(
            FullName.Trim(),
            Email.Trim(),
            string.IsNullOrWhiteSpace(PortfolioName) ? "My Portfolio" : PortfolioName.Trim(),
            SelectedRole);
    }

    [RelayCommand]
    private void GoToLogin()
    {
        ErrorMessage = string.Empty;
        _onGoToLogin();
    }
}
