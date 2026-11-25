using Avalonia;
using Avalonia.Controls;
using Narrpraty.ViewModels;

namespace Narrpraty.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        SizeChanged += OnSizeChanged;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdateLayoutMode(Bounds.Width);
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateLayoutMode(e.NewSize.Width);
    }

    private void UpdateLayoutMode(double width)
    {
        if (double.IsNaN(width) || width <= 0)
            return;

        var isWide = width >= 720;
        Classes.Set("mobile", !isWide);

        if (DataContext is MainViewModel vm)
        {
            vm.IsWideLayout = isWide;
        }
    }
}
