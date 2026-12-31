using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using CEBEP.URSS.Store.UI.ViewModels;

namespace CEBEP.URSS.Store.UI.Views.Pages;

public sealed partial class RuntimesPage : Page
{
    public RuntimesViewModel ViewModel => (RuntimesViewModel)DataContext;

    public RuntimesPage()
    {
        InitializeComponent();
    }

    private void ChooseFolder_Click(object sender, RoutedEventArgs e)
    {
        // Folder picker implementation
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

    private void ReinstallProfile_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ReinstallProfileAsync();
    }
}