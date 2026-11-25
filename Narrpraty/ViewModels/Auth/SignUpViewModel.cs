using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Narrpraty.ViewModels.Auth;

public partial class SignUpViewModel : ViewModelBase
{
    private readonly Action<string, string, string> _onSignUpSubmitted;
    private readonly Action _onGoToLogin;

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

    public SignUpViewModel(
        Action<string, string, string> onSignUpSubmitted,
        Action onGoToLogin)
    {
        _onSignUpSubmitted = onSignUpSubmitted;
        _onGoToLogin = onGoToLogin;
    }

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
            string.IsNullOrWhiteSpace(PortfolioName) ? "My Portfolio" : PortfolioName.Trim());
    }

    [RelayCommand]
    private void GoToLogin()
    {
        ErrorMessage = string.Empty;
        _onGoToLogin();
    }
}
