using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace CEBEP.URSS.Store.Wpf.Services;

public interface IDialogService
{
    Task<bool> ShowConfirmAsync(string title, string message, string confirmText = "Sim", string cancelText = "Não");
    Task ShowMessageAsync(string title, string message, string closeText = "OK");
    Task<string?> ShowInputAsync(string title, string message, string placeholder = "", string confirmText = "OK", string cancelText = "Cancelar");
}

public sealed class DialogService : IDialogService
{
    private Window? _owner;

    public void SetOwner(Window owner)
    {
        _owner = owner;
    }

    public async Task<bool> ShowConfirmAsync(string title, string message, string confirmText = "Sim", string cancelText = "Não")
    {
        if (_owner == null) return false;

        var dialog = new Window
        {
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(20) },
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = _owner,
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.ToolWindow
        };

        var panel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var yesBtn = new Button { Content = confirmText, Padding = new Thickness(20, 5, 20, 5), Margin = new Thickness(0, 0, 10, 0), MinWidth = 80 };
        var noBtn = new Button { Content = cancelText, Padding = new Thickness(20, 5, 20, 5), MinWidth = 80 };

        bool result = false;
        yesBtn.Click += (s, e) => { result = true; dialog.Close(); };
        noBtn.Click += (s, e) => { result = false; dialog.Close(); };

        panel.Children.Add(yesBtn);
        panel.Children.Add(noBtn);

        var contentPanel = new StackPanel();
        contentPanel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(20) });
        contentPanel.Children.Add(panel);

        dialog.Content = contentPanel;

        dialog.ShowDialog();
        return result;
    }

    public Task ShowMessageAsync(string title, string message, string closeText = "OK")
    {
        if (_owner == null) return Task.CompletedTask;

        var dialog = new Window
        {
            Title = title,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = _owner,
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.ToolWindow
        };

        var panel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var okBtn = new Button { Content = closeText, Padding = new Thickness(20, 5, 20, 5), MinWidth = 80 };

        bool result = false;
        okBtn.Click += (s, e) => { result = true; dialog.Close(); };

        panel.Children.Add(okBtn);

        var contentPanel = new StackPanel();
        contentPanel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(20) });
        contentPanel.Children.Add(panel);

        dialog.Content = contentPanel;

        dialog.ShowDialog();
        return Task.CompletedTask;
    }

    public async Task<string?> ShowInputAsync(string title, string message, string placeholder = "", string confirmText = "OK", string cancelText = "Cancelar")
    {
        if (_owner == null) return null;

        var dialog = new Window
        {
            Title = title,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = _owner,
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.ToolWindow
        };

        var inputBox = new TextBox { ToolTip = placeholder, Margin = new Thickness(20, 10, 20, 0), MinWidth = 300 };

        var panel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var okBtn = new Button { Content = "OK", Padding = new Thickness(20, 5, 20, 5), Margin = new Thickness(0, 0, 10, 0), MinWidth = 80 };
        var cancelBtn = new Button { Content = "Cancelar", Padding = new Thickness(20, 5, 20, 5), MinWidth = 80 };

        string? result = null;
        okBtn.Click += (s, e) => { result = inputBox.Text; dialog.Close(); };
        cancelBtn.Click += (s, e) => { result = null; dialog.Close(); };

        var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        buttonPanel.Children.Add(okBtn);
        buttonPanel.Children.Add(cancelBtn);

        var contentPanel = new StackPanel();
        contentPanel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(20) });
        contentPanel.Children.Add(inputBox);
        contentPanel.Children.Add(buttonPanel);

        dialog.Content = contentPanel;

        dialog.ShowDialog();
        return result;
    }
}