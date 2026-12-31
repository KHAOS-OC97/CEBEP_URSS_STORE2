using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.UI.Views.Pages;

public sealed partial class ToolsPage : Page
{
    public ToolsViewModel ViewModel => (ToolsViewModel)DataContext;

    public ToolsPage()
    {
        InitializeComponent();
    }
}