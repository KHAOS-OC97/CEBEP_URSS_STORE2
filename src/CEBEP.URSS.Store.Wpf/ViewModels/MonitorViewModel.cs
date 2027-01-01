using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Monitor;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.ViewModels;

public partial class MonitorViewModel : ObservableObject
{
    private readonly ILogger<MonitorViewModel> _logger;
    private readonly IMonitorService _monitorService;
    private readonly IDialogService _dialogService;
    private Window? _hudWindow;
    private bool _startedMonitoringForHud;

    [ObservableProperty]
    private double _cpuUsage = 0;

    [ObservableProperty]
    private double _memoryUsage = 0;

    [ObservableProperty]
    private double _diskUsage = 0;

    [ObservableProperty]
    private long _memoryUsed = 0;

    [ObservableProperty]
    private long _memoryTotal = 0;

    [ObservableProperty]
    private long _diskUsed = 0;

    [ObservableProperty]
    private long _diskTotal = 0;

    [ObservableProperty]
    private string _gpuInfo = "N/A";

    [ObservableProperty]
    private string _networkInfo = "N/A";

    [ObservableProperty]
    private ObservableCollection<DriveHealth> _driveHealth = new();

    [ObservableProperty]
    private ObservableCollection<ProcessInfo> _topMemoryProcesses = new();

    [ObservableProperty]
    private ObservableCollection<ProcessInfo> _topCpuProcesses = new();

    [ObservableProperty]
    private PcSpecs? _pcSpecs;

    [ObservableProperty]
    private bool _isMonitoring = false;

    [ObservableProperty]
    private bool _isHudVisible = false;

    [ObservableProperty]
    private string _statusText = "Pronto.";

    public MonitorViewModel(
        ILogger<MonitorViewModel> logger,
        IMonitorService monitorService,
        IDialogService dialogService)
    {
        _logger = logger;
        _monitorService = monitorService;
        _dialogService = dialogService;

        _ = LoadInitialDataAsync();
    }

    private async Task LoadInitialDataAsync()
    {
        try
        {
            var metricsTask = _monitorService.GetCurrentMetricsAsync();
            var gpuTask = _monitorService.GetGpuMetricsAsync();
            var networkTask = _monitorService.GetNetworkMetricsAsync();
            var drivesTask = _monitorService.GetDriveHealthAsync();
            var specsTask = _monitorService.GetPcSpecsAsync();

            await Task.WhenAll(metricsTask, gpuTask, networkTask, drivesTask, specsTask);

            var metrics = await metricsTask;
            var gpu = await gpuTask;
            var network = await networkTask;
            var drives = await drivesTask;
            var specs = await specsTask;

            UpdateMetrics(metrics);
            UpdateGpu(gpu);
            UpdateNetwork(network);
            DriveHealth.Clear();
            foreach (var d in drives) DriveHealth.Add(d);
            PcSpecs = specs;

            await RefreshProcessesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load monitor data");
        }
    }

    [RelayCommand]
    private async Task StartMonitoringAsync()
    {
        if (IsMonitoring) return;

        IsMonitoring = true;
        StatusText = "Monitorando...";

        _monitorService.StartMonitoring(TimeSpan.FromSeconds(2), metrics =>
        {
            Application.Current?.Dispatcher.BeginInvoke(new Action(() => UpdateMetrics(metrics)));
        });
    }

    [RelayCommand]
    private void StopMonitoring()
    {
        if (!IsMonitoring) return;

        _monitorService.StopMonitoring();
        IsMonitoring = false;
        StatusText = "Monitoramento parado";
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadInitialDataAsync();
        StatusText = "Atualizado";
    }

    [RelayCommand]
    private async Task RefreshProcessesAsync()
    {
        try
        {
            var memoryTask = _monitorService.GetTopProcessesByMemoryAsync(10);
            var cpuTask = _monitorService.GetTopProcessesByCpuAsync(10);

            await Task.WhenAll(memoryTask, cpuTask);

            var mem = await memoryTask;
            var cpu = await cpuTask;

            TopMemoryProcesses.Clear();
            foreach (var p in mem) TopMemoryProcesses.Add(p);

            TopCpuProcesses.Clear();
            foreach (var p in cpu) TopCpuProcesses.Add(p);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh processes");
        }
    }

    [RelayCommand]
    private void ToggleHud()
    {
        if (_hudWindow is not null)
        {
            _hudWindow.Close();
            return;
        }

        _hudWindow = CreateHudWindow();
        _hudWindow.Closed += (_, _) =>
        {
            _hudWindow = null;
            IsHudVisible = false;
            if (_startedMonitoringForHud)
            {
                _startedMonitoringForHud = false;
                StopMonitoringCommand.Execute(null);
            }
            StatusText = "HUD desativado";
        };

        _startedMonitoringForHud = !IsMonitoring;
        _hudWindow.Show();
        IsHudVisible = true;
        StatusText = "HUD ativado";
        if (_startedMonitoringForHud)
            StartMonitoringCommand.Execute(null);
    }

    private Window CreateHudWindow()
    {
        var window = new Window
        {
            Title = "CEBEP | Monitor HUD",
            Width = 286,
            Height = 176,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ShowInTaskbar = false,
            Topmost = true,
            ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = Math.Max(0, SystemParameters.WorkArea.Right - 302),
            Top = Math.Max(0, SystemParameters.WorkArea.Bottom - 204)
        };

        var panel = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(242, 13, 15, 20)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(226, 180, 92)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14)
        };

        var root = new StackPanel();
        var header = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 8) };
        var title = new TextBlock
        {
            Text = "CEBEP  /  LIVE SYSTEM",
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(226, 180, 92)),
            VerticalAlignment = VerticalAlignment.Center
        };
        var close = new Button
        {
            Content = "×",
            Width = 24,
            Height = 22,
            Padding = new Thickness(0),
            Margin = new Thickness(8, 0, 0, 0),
            Background = Brushes.Transparent,
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        DockPanel.SetDock(close, Dock.Right);
        close.Click += (_, _) => window.Close();
        header.Children.Add(close);
        header.Children.Add(title);
        header.MouseLeftButtonDown += (_, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                window.DragMove();
        };
        root.Children.Add(header);
        root.Children.Add(CreateHudMetric("CPU", nameof(CpuUsage)));
        root.Children.Add(CreateHudMetric("RAM", nameof(MemoryUsage)));
        root.Children.Add(CreateHudMetric("DISCO", nameof(DiskUsage)));
        var detail = new TextBlock
        {
            FontSize = 10,
            Foreground = new SolidColorBrush(Color.FromRgb(157, 161, 169)),
            Margin = new Thickness(0, 7, 0, 0)
        };
        detail.SetBinding(TextBlock.TextProperty, new Binding(nameof(NetworkInfo)) { Source = this });
        root.Children.Add(detail);

        panel.Child = root;
        window.Content = panel;
        return window;
    }

    private TextBlock CreateHudMetric(string label, string propertyName)
    {
        var text = new TextBlock
        {
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            Margin = new Thickness(0, 2, 0, 2)
        };
        text.SetBinding(TextBlock.TextProperty, new Binding(propertyName)
        {
            Source = this,
            StringFormat = $"{label}   {{0:N0}}%"
        });
        return text;
    }

    [RelayCommand]
    private async Task ReadTemperaturesAsync()
    {
        StatusText = "Lendo temperaturas...";
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoExit -Command \"Get-PhysicalDisk | ForEach-Object { $_.FriendlyName; ($_ | Get-StorageReliabilityCounter).Temperature }; Get-CimInstance -Namespace root/wmi MSAcpi_ThermalZoneTemperature | ForEach-Object { 'Zona térmica: ' + ($_.CurrentTemperature / 10 - 273.15) }\"",
                UseShellExecute = true,
                Verb = "runas"
            };
            System.Diagnostics.Process.Start(psi);
            StatusText = "Temperaturas abertas em janela separada";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read temperatures");
            StatusText = $"Erro: {ex.Message}";
        }
    }

    private void UpdateMetrics(CEBEP.URSS.Store.Core.Monitor.SystemMetrics metrics)
    {
        CpuUsage = metrics.CpuPercent;
        MemoryUsage = metrics.MemoryPercent;
        DiskUsage = metrics.DiskPercent;
        MemoryUsed = metrics.MemoryUsed;
        MemoryTotal = metrics.MemoryTotal;
        DiskUsed = metrics.DiskUsed;
        DiskTotal = metrics.DiskTotal;
    }

    private void UpdateGpu(CEBEP.URSS.Store.Core.Monitor.GpuMetrics? gpu)
    {
        if (gpu != null)
        {
            GpuInfo = $"{gpu.Name}: {gpu.Utilization}%  {gpu.Temperature}°C  VRAM: {FormatBytes(gpu.MemoryUsed * 1024L * 1024L)}/{FormatBytes(gpu.MemoryTotal * 1024L * 1024L)}";
        }
    }

    private void UpdateNetwork(CEBEP.URSS.Store.Core.Monitor.NetworkMetrics network)
    {
        NetworkInfo = $"↓ {FormatBytes(network.BytesReceivedPerSec)}/s  ↑ {FormatBytes(network.BytesSentPerSec)}/s";
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1L << 30) return $"{bytes / (double)(1L << 30):N2} GB";
        if (bytes >= 1L << 20) return $"{bytes / (double)(1L << 20):N1} MB";
        if (bytes >= 1L << 10) return $"{bytes / (double)(1L << 10):N1} KB";
        return $"{bytes} B";
    }
}