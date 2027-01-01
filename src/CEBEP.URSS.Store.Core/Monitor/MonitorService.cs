using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Monitor;

public interface IMonitorService
{
    Task<SystemMetrics> GetCurrentMetricsAsync();
    Task<GpuMetrics?> GetGpuMetricsAsync();
    Task<NetworkMetrics> GetNetworkMetricsAsync();
    Task<DriveHealth[]> GetDriveHealthAsync();
    Task<PcSpecs> GetPcSpecsAsync();
    Task<IReadOnlyList<ProcessInfo>> GetTopProcessesByMemoryAsync(int count = 10);
    Task<IReadOnlyList<ProcessInfo>> GetTopProcessesByCpuAsync(int count = 10);
    void StartMonitoring(TimeSpan interval, Action<SystemMetrics> onMetrics);
    void StopMonitoring();
}

public record SystemMetrics(
    double CpuPercent,
    double MemoryPercent,
    double DiskPercent,
    long MemoryUsed,
    long MemoryTotal,
    long DiskUsed,
    long DiskTotal,
    DateTime Timestamp
);

public record GpuMetrics(
    int Temperature,
    int Utilization,
    int MemoryUsed,
    int MemoryTotal,
    string Name
);

public record NetworkMetrics(
    long BytesReceived,
    long BytesSent,
    long BytesReceivedPerSec,
    long BytesSentPerSec
);

public record DriveHealth(
    string Model,
    string SerialNumber,
    string MediaType,
    long Size,
    int Temperature,
    int HealthPercent,
    string Status
);

public record PcSpecs(
    string CpuName,
    int CpuCores,
    int CpuThreads,
    long TotalMemory,
    string GpuName,
    string GpuDriverVersion,
    string OsVersion,
    string OsBuild,
    string Motherboard,
    string BiosVersion
);

public record ProcessInfo(
    int Id,
    string Name,
    double CpuPercent,
    long MemoryBytes,
    string User
);

public sealed class MonitorService : IMonitorService
{
    private readonly ILogger<MonitorService> _logger;
    private readonly object _networkSync = new();
    private CancellationTokenSource? _monitorCts;
    private NetworkMetrics _lastNetworkMetrics;
    private DateTime _lastNetworkTime;

    public MonitorService(ILogger<MonitorService> logger)
    {
        _logger = logger;
        _lastNetworkMetrics = new NetworkMetrics(0, 0, 0, 0);
        _lastNetworkTime = DateTime.UtcNow;
    }


    public Task<SystemMetrics> GetCurrentMetricsAsync()
    {
        // WMI é síncrono. A consulta roda no ThreadPool para nunca bloquear a Dispatcher.
        return Task.Run(() =>
        {
            double cpu = 0, memory = 0, disk = 0;
            long memUsed = 0, memTotal = 0, diskUsed = 0, diskTotal = 0;

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT LoadPercentage FROM Win32_Processor");
                foreach (ManagementObject obj in searcher.Get())
                {
                    cpu = Convert.ToDouble(obj["LoadPercentage"] ?? 0);
                    break;
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "CPU metric unavailable"); }

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory, FreePhysicalMemory FROM Win32_OperatingSystem");
                foreach (ManagementObject obj in searcher.Get())
                {
                    memTotal = Convert.ToInt64(obj["TotalPhysicalMemory"] ?? 0); // WMI reports bytes
                    var free = Convert.ToInt64(obj["FreePhysicalMemory"] ?? 0) * 1024; // FreePhysicalMemory is KB
                    memUsed = Math.Max(0, memTotal - free);
                    memory = memTotal > 0 ? 100.0 * memUsed / memTotal : 0;
                    break;
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "Memory metric unavailable"); }

            try
            {
                var systemDrive = Path.GetPathRoot(Environment.SystemDirectory);
                var drive = DriveInfo.GetDrives().FirstOrDefault(d =>
                    d.Name.Equals(systemDrive, StringComparison.OrdinalIgnoreCase));
                if (drive is { IsReady: true, TotalSize: > 0 })
                {
                    diskTotal = drive.TotalSize;
                    diskUsed = drive.TotalSize - drive.AvailableFreeSpace;
                    disk = 100.0 * diskUsed / diskTotal;
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "Disk metric unavailable"); }

            return new SystemMetrics(cpu, memory, disk, memUsed, memTotal, diskUsed, diskTotal, DateTime.Now);
        });
    }


    public async Task<GpuMetrics?> GetGpuMetricsAsync()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "nvidia-smi.exe",
                Arguments = "--query-gpu=temperature.gpu,utilization.gpu,memory.used,memory.total,name --format=csv,noheader,nounits",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process is not null)
            {
                var output = await process.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
                await process.WaitForExitAsync().ConfigureAwait(false);
                if (process.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                {
                    var parts = output.Trim().Split(',');
                    if (parts.Length >= 5 &&
                        int.TryParse(parts[0].Trim(), out var temperature) &&
                        int.TryParse(parts[1].Trim(), out var utilization) &&
                        int.TryParse(parts[2].Trim(), out var memoryUsed) &&
                        int.TryParse(parts[3].Trim(), out var memoryTotal))
                    {
                        return new GpuMetrics(temperature, utilization, memoryUsed, memoryTotal, parts[4].Trim());
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "nvidia-smi unavailable; using WMI fallback");
        }

        // Fallback WMI também fica fora da thread visual.
        return await Task.Run<GpuMetrics?>(() =>
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT Name, AdapterRAM FROM Win32_VideoController WHERE AdapterRAM > 0");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var name = obj["Name"]?.ToString() ?? "GPU";
                    var memoryBytes = Convert.ToInt64(obj["AdapterRAM"] ?? 0);
                    var memoryMiB = memoryBytes / (1024L * 1024L);
                    return new GpuMetrics(0, 0, 0, (int)Math.Min(int.MaxValue, memoryMiB), name);
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "GPU WMI fallback unavailable"); }
            return null;
        }).ConfigureAwait(false);
    }


    public Task<NetworkMetrics> GetNetworkMetricsAsync()
    {
        return Task.Run(() =>
        {
            long totalReceived = 0, totalSent = 0;
            try
            {
                foreach (var network in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (network.OperationalStatus != OperationalStatus.Up ||
                        network.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;

                    var stats = network.GetIPv4Statistics();
                    totalReceived += stats.BytesReceived;
                    totalSent += stats.BytesSent;
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "Network counters unavailable"); }

            lock (_networkSync)
            {
                var now = DateTime.UtcNow;
                var elapsed = (now - _lastNetworkTime).TotalSeconds;
                var receivedPerSecond = elapsed > 0
                    ? Math.Max(0, (long)((totalReceived - _lastNetworkMetrics.BytesReceived) / elapsed)) : 0;
                var sentPerSecond = elapsed > 0
                    ? Math.Max(0, (long)((totalSent - _lastNetworkMetrics.BytesSent) / elapsed)) : 0;

                var metrics = new NetworkMetrics(totalReceived, totalSent, receivedPerSecond, sentPerSecond);
                _lastNetworkMetrics = metrics;
                _lastNetworkTime = now;
                return metrics;
            }
        });
    }


    public Task<DriveHealth[]> GetDriveHealthAsync()
    {
        return Task.Run(() =>
        {
            var drives = new List<DriveHealth>();
            try
            {
                using var searcher = new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage", "SELECT * FROM MSFT_PhysicalDisk");
                foreach (ManagementObject obj in searcher.Get())
                {
                    try
                    {
                        var model = obj["FriendlyName"]?.ToString() ?? "Desconhecido";
                        var serial = obj["SerialNumber"]?.ToString() ?? "";
                        var mediaType = obj["MediaType"]?.ToString() ?? "";
                        var size = Convert.ToInt64(obj["Size"] ?? 0);
                        var temperature = 0;
                        var health = 100;
                        var status = "OK";
                        try
                        {
                            using var counterSearcher = new ManagementObjectSearcher(
                                $"SELECT Temperature FROM MSStorageReliabilityCounter WHERE InstanceName = '{model.Replace("'", "''")}'");
                            foreach (ManagementObject counter in counterSearcher.Get())
                                temperature = Convert.ToInt32(counter["Temperature"] ?? 0);
                        }
                        catch (Exception ex) { _logger.LogDebug(ex, "Drive reliability counters unavailable for {Drive}", model); }

                        drives.Add(new DriveHealth(model, serial, mediaType, size, temperature, health, status));
                    }
                    catch (Exception ex) { _logger.LogDebug(ex, "A physical drive entry could not be read"); }
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "Physical drive inventory unavailable"); }

            return drives.ToArray();
        });
    }


    public Task<PcSpecs> GetPcSpecsAsync()
    {
        return Task.Run(() =>
        {
            string cpuName = "Desconhecido", gpuName = "Desconhecido", gpuDriver = "Desconhecido";
            int cpuCores = 0, cpuThreads = 0;
            long totalMemory = 0;
            var osVersion = Environment.OSVersion.Version.ToString();
            var osBuild = Environment.OSVersion.Version.Build.ToString();
            string motherboard = "Desconhecido", biosVersion = "Desconhecido";

            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor");
                foreach (ManagementObject obj in searcher.Get())
                {
                    cpuName = obj["Name"]?.ToString()?.Trim() ?? cpuName;
                    cpuCores = Convert.ToInt32(obj["NumberOfCores"] ?? 0);
                    cpuThreads = Convert.ToInt32(obj["NumberOfLogicalProcessors"] ?? 0);
                    break;
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "CPU information unavailable"); }

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_OperatingSystem");
                foreach (ManagementObject obj in searcher.Get())
                {
                    totalMemory = Convert.ToInt64(obj["TotalPhysicalMemory"] ?? 0);
                    break;
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "System memory information unavailable"); }

            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT Name, DriverVersion FROM Win32_VideoController WHERE AdapterRAM > 0");
                foreach (ManagementObject obj in searcher.Get())
                {
                    gpuName = obj["Name"]?.ToString()?.Trim() ?? gpuName;
                    gpuDriver = obj["DriverVersion"]?.ToString()?.Trim() ?? gpuDriver;
                    break;
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "GPU information unavailable"); }

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Product, Manufacturer FROM Win32_BaseBoard");
                foreach (ManagementObject obj in searcher.Get())
                {
                    motherboard = $"{obj["Manufacturer"]} {obj["Product"]}".Trim();
                    break;
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "Motherboard information unavailable"); }

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT SMBIOSBIOSVersion FROM Win32_BIOS");
                foreach (ManagementObject obj in searcher.Get())
                {
                    biosVersion = obj["SMBIOSBIOSVersion"]?.ToString()?.Trim() ?? biosVersion;
                    break;
                }
            }
            catch (Exception ex) { _logger.LogDebug(ex, "BIOS information unavailable"); }

            return new PcSpecs(cpuName, cpuCores, cpuThreads, totalMemory, gpuName, gpuDriver,
                osVersion, osBuild, motherboard, biosVersion);
        });
    }


    public Task<IReadOnlyList<ProcessInfo>> GetTopProcessesByMemoryAsync(int count = 10)
    {
        return Task.Run<IReadOnlyList<ProcessInfo>>(() =>
        {
            var processes = new List<ProcessInfo>();
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    using (process)
                    {
                        processes.Add(new ProcessInfo(
                            process.Id,
                            process.ProcessName,
                            0,
                            process.WorkingSet64,
                            string.Empty));
                    }
                }
                catch { }
            }

            return processes.OrderByDescending(p => p.MemoryBytes).Take(Math.Max(1, count)).ToArray();
        });
    }


    public async Task<IReadOnlyList<ProcessInfo>> GetTopProcessesByCpuAsync(int count = 10)
    {
        // Amostra TotalProcessorTime duas vezes em vez de consultar GetOwner via WMI
        // para cada processo (o antigo N+1 tornava a abertura do Monitor muito lenta).
        var first = await Task.Run(CaptureCpuSnapshot).ConfigureAwait(false);
        var started = Stopwatch.GetTimestamp();
        await Task.Delay(350).ConfigureAwait(false);
        var second = await Task.Run(CaptureCpuSnapshot).ConfigureAwait(false);
        var elapsedMs = Math.Max(1, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        var elapsedMs = Math.Max(1, Stopwatch.GetElapsedTime(started).TotalMilliseconds);

        var result = new List<ProcessInfo>(second.Count);
        foreach (var entry in second)
        {
            if (!first.TryGetValue(entry.Key, out var previous))
                continue;

            var cpuDeltaMs = Math.Max(0, (entry.Value.CpuTime - previous.CpuTime).TotalMilliseconds);
            var cpuPercent = cpuDeltaMs / (elapsedMs * Math.Max(1, Environment.ProcessorCount)) * 100.0;
            result.Add(new ProcessInfo(entry.Key, entry.Value.Name, Math.Clamp(cpuPercent, 0, 100),
                entry.Value.MemoryBytes, string.Empty));
        }

        return result.OrderByDescending(p => p.CpuPercent).Take(Math.Max(1, count)).ToArray();
    }

    private static Dictionary<int, (string Name, TimeSpan CpuTime, long MemoryBytes)> CaptureCpuSnapshot()
    {
        var snapshot = new Dictionary<int, (string Name, TimeSpan CpuTime, long MemoryBytes)>();
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                using (process)
                    snapshot[process.Id] = (process.ProcessName, process.TotalProcessorTime, process.WorkingSet64);
            }
            catch { }
        }
        return snapshot;
    }


    public void StartMonitoring(TimeSpan interval, Action<SystemMetrics> onMetrics)
    {
        StopMonitoring();
        var source = new CancellationTokenSource();
        _monitorCts = source;
        _ = MonitorLoopAsync(interval, onMetrics, source);
    }

    private async Task MonitorLoopAsync(TimeSpan interval, Action<SystemMetrics> onMetrics,
        CancellationTokenSource source)
    {
        try
        {
            using var timer = new PeriodicTimer(interval < TimeSpan.FromMilliseconds(500)
                ? TimeSpan.FromMilliseconds(500) : interval);

            while (!source.IsCancellationRequested)
            {
                var metrics = await GetCurrentMetricsAsync().ConfigureAwait(false);
                if (source.IsCancellationRequested) break;
                onMetrics(metrics);

                if (!await timer.WaitForNextTickAsync(source.Token).ConfigureAwait(false))
                    break;
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { _logger.LogError(ex, "Monitor sampling stopped unexpectedly"); }
        finally
        {
            if (ReferenceEquals(_monitorCts, source))
                _monitorCts = null;
            source.Dispose();
        }
    }


    public void StopMonitoring()
    {
        var source = _monitorCts;
        _monitorCts = null;
        if (source is not null)
        {
            try { source.Cancel(); } catch (ObjectDisposedException) { }
        }
    }
}