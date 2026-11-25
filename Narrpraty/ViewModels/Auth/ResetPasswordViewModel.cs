using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Narrpraty.ViewModels.Auth;

public partial class ResetPasswordViewModel : ViewModelBase
{
    private readonly Action _onPasswordReset;
    private readonly Action _onBackToLogin;

    [ObservableProperty]
    public partial string NewPassword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ConfirmPassword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    public ResetPasswordViewModel(Action onPasswordReset, Action onBackToLogin)
    {
        _onPasswordReset = onPasswordReset;
        _onBackToLogin = onBackToLogin;
    }

    [RelayCommand]
    private void ResetPassword()
    {
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(NewPassword) || NewPassword.Length < 6)
        {
            ErrorMessage = "Password must be at least 6 characters.";
            return;
        }

        if (NewPassword != ConfirmPassword)
        {
            ErrorMessage = "Passwords do not match.";
            return;
        }

        NewPassword = string.Empty;
        ConfirmPassword = string.Empty;
        _onPasswordReset();
    }

    [RelayCommand]
    private void BackToLogin()
    {
        ErrorMessage = string.Empty;
        _onBackToLogin();
    }
}
