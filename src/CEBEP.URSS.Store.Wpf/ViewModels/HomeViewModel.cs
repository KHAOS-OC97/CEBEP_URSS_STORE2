using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Core.Services;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly ILogger<HomeViewModel> _logger;
    private readonly IHardwareDetectionService _hardwareService;
    private readonly INavigationService _navigationService;

    [ObservableProperty]
    private ObservableCollection<DriveInfo> _drives = new();

    [ObservableProperty]
    private ObservableCollection<GpuInfo> _gpus = new();

    [ObservableProperty]
    private ObservableCollection<HardwareGauge> _gauges = new();

    [ObservableProperty]
    private double _cpuUsage;

    [ObservableProperty]
    private double _memoryUsage;

    [ObservableProperty]
    private double _diskUsage;

    [ObservableProperty]
    private bool _isLoading = true;

    public HomeViewModel(
        ILogger<HomeViewModel> logger,
        IHardwareDetectionService hardwareService,
        INavigationService navigationService)
    {
        _logger = logger;
        _hardwareService = hardwareService;
        _navigationService = navigationService;

        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;

        try
        {
            // HardwareDetectionService usa WMI/DriveInfo síncronos. Execute fora da
            // Dispatcher thread para a tela não congelar durante a leitura do hardware.
            var drivesTask = Task.Run(() => _hardwareService.GetDrivesAsync());
            var gpusTask = Task.Run(() => _hardwareService.GetGpuInventoryAsync());
            var usageTask = Task.Run(() => _hardwareService.GetSystemUsageAsync());

            await Task.WhenAll(drivesTask, gpusTask, usageTask);

            var drives = await drivesTask;
            var gpus = await gpusTask;
            var usage = await usageTask;

            Drives.Clear();
            foreach (var drive in drives)
                Drives.Add(drive);

            Gpus.Clear();
            foreach (var gpu in gpus)
                Gpus.Add(gpu);

            CpuUsage = usage.cpu;
            MemoryUsage = usage.memory;
            DiskUsage = usage.disk;

            Gauges = new ObservableCollection<HardwareGauge>
            {
                new("CPU", usage.cpu),
                new("Memória", usage.memory),
                new("Disco", usage.disk)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load home data");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void NavigateToRuntimes()
    {
        _navigationService.NavigateTo("runtimes");
    }

    [RelayCommand]
    private void NavigateToCleanup()
    {
        _navigationService.NavigateTo("cleanup");
    }

    [RelayCommand]
    private void NavigateToOptimize()
    {
        _navigationService.NavigateTo("optimize");
    }

    [RelayCommand]
    private void OpenDrive(string path)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = path,
                UseShellExecute = true
            });
        }
        catch { }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadDataAsync();
    }
}
public sealed record HardwareGauge(string Label, double Value);
