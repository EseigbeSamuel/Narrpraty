using Avalonia.Controls;
using Avalonia.Input;
using Narrpraty.ViewModels;

namespace Narrpraty.Views;

public partial class PropertiesView : UserControl
{
    public PropertiesView()
    {
        InitializeComponent();
    }

    private void OnMobilePropertyTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: PropertyListItem item } && DataContext is PropertiesViewModel vm)
        {
            vm.OpenPropertyDetailCommand.Execute(item);
        }
    }
}
