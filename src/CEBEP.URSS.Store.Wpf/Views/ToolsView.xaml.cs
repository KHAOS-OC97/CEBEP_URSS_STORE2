using System.Windows.Controls;
using CEBEP.URSS.Store.Wpf.ViewModels;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class ToolsView : UserControl
{
    public ToolsViewModel ViewModel => (ToolsViewModel)DataContext;

    public ToolsView()
    {
        InitializeComponent();
    }
}