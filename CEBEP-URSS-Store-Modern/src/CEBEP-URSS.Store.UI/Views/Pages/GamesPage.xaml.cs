using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.UI.Views.Pages;

public sealed partial class GamesPage : Page
{
    public GamesViewModel ViewModel => (GamesViewModel)DataContext;

    public GamesPage()
    {
        InitializeComponent();
    }

    private void ChooseFolder_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        // Folder picker implementation
    }
}