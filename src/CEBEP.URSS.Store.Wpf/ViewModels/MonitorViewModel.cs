using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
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
            Application.Current.Dispatcher.Invoke(() => UpdateMetrics(metrics));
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
        IsHudVisible = !IsHudVisible;
        StatusText = IsHudVisible ? "HUD ativado" : "HUD desativado";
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
            GpuInfo = $"{gpu.Name}: {gpu.Utilization}%  {gpu.Temperature}°C  VRAM: {FormatBytes(gpu.MemoryUsed)}/{FormatBytes(gpu.MemoryTotal)}";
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