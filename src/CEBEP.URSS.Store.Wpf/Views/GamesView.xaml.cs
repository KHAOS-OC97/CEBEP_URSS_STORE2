using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class GamesView : UserControl
{
    public GamesViewModel ViewModel => (GamesViewModel)DataContext;

    public GamesView()
    {
        InitializeComponent();
    }

    private void ChooseFolder_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog();
        if (dialog.ShowDialog() == true)
        {
            ViewModel.TargetPath = dialog.FolderName;
        }
    }
}