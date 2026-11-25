using Avalonia.Controls;
using Avalonia.Input;
using Narrpraty.ViewModels;

namespace Narrpraty.Views;

public partial class TenantsView : UserControl
{
    public TenantsView()
    {
        InitializeComponent();
    }

    private void OnMobileTenantTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: TenantListItem item } && DataContext is TenantsViewModel vm)
        {
            vm.OpenTenantDetailCommand.Execute(item);
        }
    }
}
