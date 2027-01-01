using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class CleanupView : UserControl
{
    public CleanupViewModel ViewModel => (CleanupViewModel)DataContext;

    public CleanupView()
    {
        InitializeComponent();
    }
}