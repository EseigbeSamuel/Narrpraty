using CommunityToolkit.Mvvm.ComponentModel;
using Narrpraty.Services;

namespace Narrpraty.ViewModels;

public partial class NavigationItem : ObservableObject
{
    public AppSection Section { get; }
    public string Title { get; }
    public string IconData { get; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public NavigationItem(AppSection section, string title, string iconData)
    {
        Section = section;
        Title = title;
        IconData = iconData;
    }
}
