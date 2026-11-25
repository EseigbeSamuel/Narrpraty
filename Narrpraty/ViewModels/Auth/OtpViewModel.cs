using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Narrpraty.ViewModels.Auth;

public enum OtpPurpose
{
    SignUpVerification,
    PasswordReset
}

public partial class OtpViewModel : ViewModelBase
{
    private readonly Action _onVerified;
    private readonly Action _onBack;

    [ObservableProperty]
    public partial string TargetEmail { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Code { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string InfoMessage { get; set; } = string.Empty;

    public OtpPurpose Purpose { get; set; } = OtpPurpose.PasswordReset;

    public OtpViewModel(Action onVerified, Action onBack)
    {
        _onVerified = onVerified;
        _onBack = onBack;
    }

    public void Configure(string email, OtpPurpose purpose)
    {
        TargetEmail = email;
        Purpose = purpose;
        Code = string.Empty;
        ErrorMessage = string.Empty;
        InfoMessage = string.Empty;
    }

    [RelayCommand]
    private void Verify()
    {
        ErrorMessage = string.Empty;
        var trimmed = Code.Trim();
        if (trimmed.Length < 4)
        {
            ErrorMessage = "Enter the 4–6 digit verification code sent to your email.";
            return;
        }

        _onVerified();
    }

    [RelayCommand]
    private void ResendCode()
    {
        ErrorMessage = string.Empty;
        InfoMessage = $"A new verification code was sent to {TargetEmail}.";
    }

    [RelayCommand]
    private void Back()
    {
        ErrorMessage = string.Empty;
        InfoMessage = string.Empty;
        _onBack();
    }
}
