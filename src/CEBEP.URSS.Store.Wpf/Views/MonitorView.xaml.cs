using System.Windows.Controls;
using CEBEP.URSS.Store.Wpf.ViewModels;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class MonitorView : UserControl
{
    public MonitorViewModel ViewModel => (MonitorViewModel)DataContext;

    public MonitorView()
    {
        InitializeComponent();
    }
}