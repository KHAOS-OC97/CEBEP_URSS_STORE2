using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using CEBEP.URSS.Store.Wpf.ViewModels;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class OptimizeView : UserControl
{
    public OptimizeViewModel ViewModel => (OptimizeViewModel)DataContext;

    public OptimizeView()
    {
        InitializeComponent();
    }

    private void Category_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string category)
        {
            ViewModel.SelectedCategory = category;
        }
    }

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is OptimizeActionViewModel vm)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = vm.Action.SettingsUri,
                    UseShellExecute = true
                });
            }
            catch { }
        }
    }
}