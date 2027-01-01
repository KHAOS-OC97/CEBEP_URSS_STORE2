using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class EssentialsView : UserControl
{
    public EssentialsViewModel ViewModel => (EssentialsViewModel)DataContext;

    public EssentialsView()
    {
        InitializeComponent();
    }

    private void Refresh_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        ViewModel.RefreshAsync();
    }
}