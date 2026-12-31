using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.UI.Views.Pages;

public sealed partial class CleanupPage : Page
{
    public CleanupViewModel ViewModel => (CleanupViewModel)DataContext;

    public CleanupPage()
    {
        InitializeComponent();
    }
}