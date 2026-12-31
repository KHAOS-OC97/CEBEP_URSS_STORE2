using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CEBEP.URSS.Store.UI.Services;

public interface IDialogService
{
    Task<bool> ShowConfirmAsync(string title, string message, string confirmText = "Sim", string cancelText = "Não");
    Task ShowMessageAsync(string title, string message, string closeText = "OK");
    Task<string?> ShowInputAsync(string title, string message, string placeholder = "", string confirmText = "OK", string cancelText = "Cancelar");
}

public sealed class DialogService : IDialogService
{
    private XamlRoot? _xamlRoot;

    public void SetXamlRoot(XamlRoot xamlRoot)
    {
        _xamlRoot = xamlRoot;
    }

    public async Task<bool> ShowConfirmAsync(string title, string message, string confirmText = "Sim", string cancelText = "Não")
    {
        if (_xamlRoot == null) return false;

        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            PrimaryButtonText = confirmText,
            CloseButtonText = cancelText,
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = _xamlRoot
        };

        var result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary;
    }

    public async Task ShowMessageAsync(string title, string message, string closeText = "OK")
    {
        if (_xamlRoot == null) return;

        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            CloseButtonText = closeText,
            XamlRoot = _xamlRoot
        };

        await dialog.ShowAsync();
    }

    public async Task<string?> ShowInputAsync(string title, string message, string placeholder = "", string confirmText = "OK", string cancelText = "Cancelar")
    {
        if (_xamlRoot == null) return null;

        var inputBox = new TextBox
        {
            PlaceholderText = placeholder,
            AcceptsReturn = false,
            MaxLength = 256
        };

        var dialog = new ContentDialog
        {
            Title = title,
            Content = new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                    inputBox
                }
            },
            PrimaryButtonText = confirmText,
            CloseButtonText = cancelText,
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = _xamlRoot
        };

        var result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary ? inputBox.Text : null;
    }
}