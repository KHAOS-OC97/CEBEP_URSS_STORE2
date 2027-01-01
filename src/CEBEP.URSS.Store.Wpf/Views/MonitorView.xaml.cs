using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class MonitorView : UserControl
{
    public MonitorViewModel ViewModel => (MonitorViewModel)DataContext;

    public MonitorView()
    {
        InitializeComponent();
    }
}