using System.Windows;
using System.Windows.Controls;
using CEBEP.URSS.Store.Wpf.ViewModels;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class EssentialsView : UserControl
{
    public EssentialsViewModel ViewModel => (EssentialsViewModel)DataContext;

    public EssentialsView()
    {
        InitializeComponent();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.RefreshCommand.Execute(null);
    }
}
