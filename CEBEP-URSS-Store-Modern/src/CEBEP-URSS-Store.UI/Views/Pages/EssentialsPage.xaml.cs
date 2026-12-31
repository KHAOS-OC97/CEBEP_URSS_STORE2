using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.UI.Views.Pages;

public sealed partial class EssentialsPage : Page
{
    public EssentialsViewModel ViewModel => (EssentialsViewModel)DataContext;

    public EssentialsPage()
    {
        InitializeComponent();
    }

    private void Refresh_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        ViewModel.RefreshAsync();
    }
}