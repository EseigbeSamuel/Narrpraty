using Avalonia.Controls;
using Avalonia.Input;
using Narrpraty.ViewModels;

namespace Narrpraty.Views;

public partial class MaintenanceView : UserControl
{
    public MaintenanceView()
    {
        InitializeComponent();
    }

    private void OnMobileTicketTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: TicketListItem item } && DataContext is MaintenanceViewModel vm)
        {
            vm.OpenTicketDetailCommand.Execute(item);
        }
    }
}
