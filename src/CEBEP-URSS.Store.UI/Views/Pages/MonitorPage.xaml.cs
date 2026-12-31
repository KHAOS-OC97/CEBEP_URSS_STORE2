using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.UI.Views.Pages;

public sealed partial class MonitorPage : Page
{
    public MonitorViewModel ViewModel => (MonitorViewModel)DataContext;

    public MonitorPage()
    {
        InitializeComponent();
    }
}