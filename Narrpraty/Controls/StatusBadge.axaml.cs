using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Narrpraty.Controls;

public enum BadgeTone
{
    Neutral,
    Success,
    Warning,
    Danger,
    Info
}

public partial class StatusBadge : UserControl
{
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<StatusBadge, string>(nameof(Text), string.Empty);

    public static readonly StyledProperty<BadgeTone> ToneProperty =
        AvaloniaProperty.Register<StatusBadge, BadgeTone>(nameof(Tone), BadgeTone.Neutral);

    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public BadgeTone Tone
    {
        get => GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public StatusBadge()
    {
        InitializeComponent();
        ApplyTone(Tone);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ToneProperty)
        {
            ApplyTone(Tone);
        }
    }

    private void ApplyTone(BadgeTone tone)
    {
        var (bgKey, fgKey) = tone switch
        {
            BadgeTone.Success => ("SuccessSubtleBrush", "SuccessBrush"),
            BadgeTone.Warning => ("WarningSubtleBrush", "WarningBrush"),
            BadgeTone.Danger => ("DangerSubtleBrush", "DangerBrush"),
            BadgeTone.Info => ("InfoSubtleBrush", "InfoBrush"),
            _ => ("CardSubtleBackgroundBrush", "TextSecondaryBrush")
        };

        if (Application.Current is not null)
        {
            BadgeBorder.Bind(Border.BackgroundProperty, this.GetResourceObservable(bgKey));
            BadgeText.Bind(TextBlock.ForegroundProperty, this.GetResourceObservable(fgKey));
        }
    }
}
