using System;
using System.Numerics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using CEBEP.URSS.Store.Wpf.ViewModels;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.Views;

public partial class MainWindow : Window
{
    public MainViewModel? ViewModel => DataContext as MainViewModel;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = App.Services?.GetService<MainViewModel>();

        Loaded += MainWindow_Loaded;
        if (ViewModel is null)
            throw new InvalidOperationException("MainViewModel não foi registrado no contêiner de serviços.");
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
        if (e.PropertyName == nameof(MainViewModel.IsSidebarCollapsed))
        {
            var collapsed = ViewModel?.IsSidebarCollapsed == true;
            SidebarColumn.Width = new GridLength(collapsed ? 68 : 196);
            SearchBox.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    // Event handlers
    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string pageKey)
        {
            ViewModel?.NavigateCommand.Execute(pageKey);
        }
    }

    private void SidebarToggle_Click(object sender, RoutedEventArgs e)
    {
        ViewModel?.ToggleSidebarCommand.Execute(null);
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        if (e.ClickCount == 2)
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        else
            DragMove();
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