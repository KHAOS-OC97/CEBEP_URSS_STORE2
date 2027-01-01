using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using CEBEP.URSS.Store.Wpf.ViewModels;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class GamesView : UserControl
{
    public GamesViewModel ViewModel => (GamesViewModel)DataContext;

    public GamesView()
    {
        InitializeComponent();
    }

    private void ChooseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog();
        if (dialog.ShowDialog() == true)
        {
            ViewModel.TargetPath = dialog.FolderName;
        }
    }
}