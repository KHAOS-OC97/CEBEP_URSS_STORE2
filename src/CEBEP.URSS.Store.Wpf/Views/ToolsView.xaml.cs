using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class ToolsView : UserControl
{
    public ToolsViewModel ViewModel => (ToolsViewModel)DataContext;

    public ToolsView()
    {
        InitializeComponent();
    }
}