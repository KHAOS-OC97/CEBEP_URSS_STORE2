using System;
using System.Numerics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using CEBEP.URSS.Store.Wpf.ViewModels;

namespace CEBEP.URSS.Store.Wpf.Views;

public partial class MainWindow : Window
{
    public MainViewModel ViewModel => (MainViewModel)DataContext;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = App.Services?.GetService<MainViewModel>();

        Loaded += MainWindow_Loaded;
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // Setup dialog service owner
        var dialogService = App.Services?.GetService<CEBEP.URSS.Store.Wpf.Services.IDialogService>();
        if (dialogService is DialogService ds)
        {
            ds.SetOwner(this);
        }
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.StatusText))
        {
            // Status text updated
        }
    }

    // Event handlers
    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string pageKey)
        {
            ViewModel.NavigateCommand.Execute(pageKey);
        }
    }

    private void SidebarToggle_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ToggleSidebarCommand.Execute(null);
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}