using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace CEBEP.URSS.Store.UI.Services;

public interface IToastService
{
    void ShowSuccess(string message);
    void ShowError(string message);
    void ShowWarning(string message);
    void ShowInfo(string message);
}

public sealed class ToastService : IToastService
{
    private readonly StackPanel _toastContainer;
    private readonly Dictionary<ToastType, Windows.UI.Color> _colors = new()
    {
        [ToastType.Success] = Windows.UI.Color.FromArgb(255, 46, 158, 91),   // #2E9E5B
        [ToastType.Error] = Windows.UI.Color.FromArgb(255, 229, 72, 77),      // #E5484D
        [ToastType.Warning] = Windows.UI.Color.FromArgb(255, 245, 165, 36),   // #F5A524
        [ToastType.Info] = Windows.UI.Color.FromArgb(255, 226, 180, 92)       // #E2B45C
    };

    public ToastService()
    {
        // Container será definido pelo MainWindow
        _toastContainer = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 24, 52),
            Spacing = 8
        };
    }

    public void SetContainer(StackPanel container)
    {
        // Não usado diretamente, o container é gerenciado pelo MainWindow
    }

    public void ShowSuccess(string message) => ShowToast(message, ToastType.Success);
    public void ShowError(string message) => ShowToast(message, ToastType.Error);
    public void ShowWarning(string message) => ShowToast(message, ToastType.Warning);
    public void ShowInfo(string message) => ShowToast(message, ToastType.Info);

    private void ShowToast(string message, ToastType type)
    {
        // Esta implementação simplificada - na prática seria integrada com o MainWindow
        // O MainWindow teria um ToastContainer e este serviço adicionaria toasts nele
        System.Diagnostics.Debug.WriteLine($"[Toast:{type}] {message}");
    }

    private enum ToastType
    {
        Success,
        Error,
        Warning,
        Info
    }
}