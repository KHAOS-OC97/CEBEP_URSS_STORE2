using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using CEBEP.URSS.Store.Wpf.ViewModels;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class RuntimesView : UserControl
{
    public RuntimesViewModel ViewModel => (RuntimesViewModel)DataContext;

    public RuntimesView()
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

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.RefreshPackageStates();
    }

    private void OpenBackups_Click(object sender, RoutedEventArgs e)
    {
        // Open backups folder
    }

    private void Filter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string filter)
        {
            ViewModel.Filter = filter;
        }
    }

    private async void ReinstallProfile_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.ReinstallProfileAsync();
    }
}