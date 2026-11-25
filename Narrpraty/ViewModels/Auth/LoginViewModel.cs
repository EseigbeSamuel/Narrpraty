using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Narrpraty.ViewModels.Auth;

public partial class LoginViewModel : ViewModelBase
{
    private readonly Action<string> _onLoginSuccess;
    private readonly Action _onGoToSignUp;
    private readonly Action _onGoToForgotPassword;

    [ObservableProperty]
    public partial string Email { get; set; } = "alex.morgan@narrpraty.app";

    [ObservableProperty]
    public partial string Password { get; set; } = "••••••••";

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SuccessMessage { get; set; } = string.Empty;

    public LoginViewModel(
        Action<string> onLoginSuccess,
        Action onGoToSignUp,
        Action onGoToForgotPassword)
    {
        _onLoginSuccess = onLoginSuccess;
        _onGoToSignUp = onGoToSignUp;
        _onGoToForgotPassword = onGoToForgotPassword;
    }

    [RelayCommand]
    private void SignIn()
    {
        ErrorMessage = string.Empty;
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Please enter both your email and password.";
            return;
        }

        SuccessMessage = string.Empty;
        _onLoginSuccess(Email.Trim());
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
