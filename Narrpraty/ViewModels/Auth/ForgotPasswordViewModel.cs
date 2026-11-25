using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Narrpraty.ViewModels.Auth;

public partial class ForgotPasswordViewModel : ViewModelBase
{
    private readonly Action<string> _onCodeRequested;
    private readonly Action _onBackToLogin;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    public ForgotPasswordViewModel(Action<string> onCodeRequested, Action onBackToLogin)
    {
        _onCodeRequested = onCodeRequested;
        _onBackToLogin = onBackToLogin;
    }

    [RelayCommand]
    private void SendCode()
    {
        ErrorMessage = string.Empty;
        if (string.IsNullOrWhiteSpace(Email))
        {
            ErrorMessage = "Please enter the email address associated with your account.";
            return;
        }

        _onCodeRequested(Email.Trim());
    }

    [RelayCommand]
    private void BackToLogin()
    {
        ErrorMessage = string.Empty;
        _onBackToLogin();
    }
}
