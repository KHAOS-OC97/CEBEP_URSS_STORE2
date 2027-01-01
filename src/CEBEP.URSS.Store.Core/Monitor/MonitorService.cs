using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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
    private readonly SystemMetrics? _lastMetrics;
    private Timer? _monitorTimer;
    private NetworkMetrics _lastNetworkMetrics;
    private DateTime _lastNetworkTime;

    public MonitorService(ILogger<MonitorService> logger)
    {
        _logger = logger;
        _lastNetworkMetrics = new NetworkMetrics(0, 0, 0, 0);
        _lastNetworkTime = DateTime.UtcNow;
    }

    public async Task<SystemMetrics> GetCurrentMetricsAsync()
    {
        double cpu = 0, memory = 0, disk = 0;
        long memUsed = 0, memTotal = 0, diskUsed = 0, diskTotal = 0;

        try
        {
            // CPU
            using var cpuSearcher = new ManagementObjectSearcher("SELECT LoadPercentage FROM Win32_Processor");
            foreach (ManagementObject obj in cpuSearcher.Get())
            {
                cpu = Convert.ToDouble(obj["LoadPercentage"] ?? 0);
                break;
            }
        }
        catch { }

        try
        {
            // Memory
            using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory, FreePhysicalMemory FROM Win32_OperatingSystem");
            foreach (ManagementObject obj in searcher.Get())
            {
                memTotal = Convert.ToInt64(obj["TotalPhysicalMemory"] ?? 0) * 1024;
                var free = Convert.ToInt64(obj["FreePhysicalMemory"] ?? 0) * 1024;
                memUsed = memTotal - free;
                memory = memTotal > 0 ? 100.0 * memUsed / memTotal : 0;
                break;
            }
        }
        catch { }

        try
        {
            // Disk (system drive)
            var sysDrive = Path.GetPathRoot(Environment.SystemDirectory);
            var drive = System.IO.DriveInfo.GetDrives().FirstOrDefault(d => d.Name.Equals(sysDrive, StringComparison.OrdinalIgnoreCase));
            if (drive != null && drive.IsReady && drive.TotalSize > 0)
            {
                diskTotal = drive.TotalSize;
                diskUsed = drive.TotalSize - drive.AvailableFreeSpace;
                disk = 100.0 * diskUsed / diskTotal;
            }
        }
        catch { }

        return new SystemMetrics(cpu, memory, disk, memUsed, memTotal, diskUsed, diskTotal, DateTime.Now);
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
            var proc = Process.Start(psi);
            var output = await proc!.StandardOutput.ReadToEndAsync();
            await proc.WaitForExitAsync();

            if (proc.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
            {
                var parts = output.Trim().Split(',');
                if (parts.Length >= 5)
                {
                    return new GpuMetrics(
                        int.Parse(parts[0].Trim()),
                        int.Parse(parts[1].Trim()),
                        int.Parse(parts[2].Trim()),
                        int.Parse(parts[3].Trim()),
                        parts[4].Trim()
                    );
                }
            }
        }
        catch { }

        // Fallback para AMD/Intel via WMI (limitado)
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController WHERE AdapterRAM > 0");
            foreach (ManagementObject obj in searcher.Get())
            {
                var name = obj["Name"]?.ToString() ?? "GPU";
                return new GpuMetrics(0, 0, 0, Convert.ToInt32(obj["AdapterRAM"] ?? 0), name);
            }
        }
        catch { }

        return null;
    }

    public async Task<NetworkMetrics> GetNetworkMetricsAsync()
    {
        long totalReceived = 0, totalSent = 0;

        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus == OperationalStatus.Up && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                {
                    var stats = ni.GetIPv4Statistics();
                    totalReceived += stats.BytesReceived;
                    totalSent += stats.BytesSent;
                }
            }
        }
        catch { }

        var now = DateTime.UtcNow;
        var elapsed = (now - _lastNetworkTime).TotalSeconds;
        double recvPerSec = 0, sentPerSec = 0;

        if (elapsed > 0 && _lastNetworkTime != default)
        {
            recvPerSec = (totalReceived - _lastNetworkMetrics.BytesReceived) / elapsed;
            sentPerSec = (totalSent - _lastNetworkMetrics.BytesSent) / elapsed;
        }

        var metrics = new NetworkMetrics(totalReceived, totalSent, (long)recvPerSec, (long)sentPerSec);
        _lastNetworkMetrics = metrics;
        _lastNetworkTime = now;

        return metrics;
    }

    public async Task<DriveHealth[]> GetDriveHealthAsync()
    {
        var drives = new List<DriveHealth>();

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM MSFT_PhysicalDisk");
            foreach (ManagementObject obj in searcher.Get())
            {
                try
                {
                    var model = obj["FriendlyName"]?.ToString() ?? "Desconhecido";
                    var serial = obj["SerialNumber"]?.ToString() ?? "";
                    var mediaType = obj["MediaType"]?.ToString() ?? "";
                    var size = Convert.ToInt64(obj["Size"] ?? 0);
                    var temp = 0;
                    var health = 100;
                    var status = "OK";

                    // Tentar obter temperatura e saúde via StorageReliabilityCounter
                    try
                    {
                        var counterSearcher = new ManagementObjectSearcher($"SELECT * FROM MSStorageReliabilityCounter WHERE InstanceName = '{model}'");
                        foreach (ManagementObject counter in counterSearcher.Get())
                        {
                            temp = Convert.ToInt32(counter["Temperature"] ?? 0);
                            // Health não disponível diretamente
                        }
                    }
                    catch { }

                    drives.Add(new DriveHealth(model, serial, mediaType, size, temp, health, status));
                }
                catch { }
            }
        }
        catch { }

        return drives.ToArray();
    }

    public async Task<PcSpecs> GetPcSpecsAsync()
    {
        string cpuName = "Desconhecido", gpuName = "Desconhecido", gpuDriver = "Desconhecido";
        int cpuCores = 0, cpuThreads = 0;
        long totalMemory = 0;
        string osVersion = Environment.OSVersion.Version.ToString();
        string osBuild = Environment.OSVersion.Version.Build.ToString();
        string motherboard = "Desconhecido", biosVersion = "Desconhecido";

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor");
            foreach (ManagementObject obj in searcher.Get())
            {
                cpuName = obj["Name"]?.ToString()?.Trim() ?? "Desconhecido";
                cpuCores = Convert.ToInt32(obj["NumberOfCores"] ?? 0);
                cpuThreads = Convert.ToInt32(obj["NumberOfLogicalProcessors"] ?? 0);
                break;
            }
        }
        catch { }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_OperatingSystem");
            foreach (ManagementObject obj in searcher.Get())
            {
                totalMemory = Convert.ToInt64(obj["TotalPhysicalMemory"] ?? 0) * 1024;
                break;
            }
        }
        catch { }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name, DriverVersion FROM Win32_VideoController WHERE AdapterRAM > 0");
            foreach (ManagementObject obj in searcher.Get())
            {
                gpuName = obj["Name"]?.ToString()?.Trim() ?? "Desconhecido";
                gpuDriver = obj["DriverVersion"]?.ToString()?.Trim() ?? "Desconhecido";
                break;
            }
        }
        catch { }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Product, Manufacturer FROM Win32_BaseBoard");
            foreach (ManagementObject obj in searcher.Get())
            {
                motherboard = $"{obj["Manufacturer"]} {obj["Product"]}".Trim();
                break;
            }
        }
        catch { }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT SMBIOSBIOSVersion FROM Win32_BIOS");
            foreach (ManagementObject obj in searcher.Get())
            {
                biosVersion = obj["SMBIOSBIOSVersion"]?.ToString()?.Trim() ?? "Desconhecido";
                break;
            }
        }
        catch { }

        return new PcSpecs(cpuName, cpuCores, cpuThreads, totalMemory, gpuName, gpuDriver, osVersion, osBuild, motherboard, biosVersion);
    }

    public async Task<IReadOnlyList<ProcessInfo>> GetTopProcessesByMemoryAsync(int count = 10)
    {
        var processes = new List<ProcessInfo>();

        try
        {
            foreach (var proc in Process.GetProcesses())
            {
                try
                {
                    var mem = proc.WorkingSet64;
                    var cpu = proc.TotalProcessorTime.TotalMilliseconds;
                    processes.Add(new ProcessInfo(
                        proc.Id,
                        proc.ProcessName,
                        0, // CPU% requer amostragem
                        mem,
                        GetProcessOwner(proc.Id)
                    ));
                }
                catch { }
            }
        }
        catch { }

        return processes.OrderByDescending(p => p.MemoryBytes).Take(count).ToList();
    }

    public async Task<IReadOnlyList<ProcessInfo>> GetTopProcessesByCpuAsync(int count = 10)
    {
        // Requer duas amostragens para calcular CPU%
        // Simplificado: retorna por memória
        return await GetTopProcessesByMemoryAsync(count);
    }

    private string GetProcessOwner(int processId)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher($"SELECT GetOwner FROM Win32_Process WHERE ProcessId = {processId}");
            foreach (ManagementObject obj in searcher.Get())
            {
                var outParams = obj.InvokeMethod("GetOwner", null) as ManagementBaseObject;
                if (outParams != null)
                {
                    var user = outParams["User"]?.ToString() ?? "";
                    var domain = outParams["Domain"]?.ToString() ?? "";
                    return string.IsNullOrEmpty(domain) ? user : $"{domain}\\{user}";
                }
            }
        }
        catch { }
        return "N/A";
    }

    public void StartMonitoring(TimeSpan interval, Action<SystemMetrics> onMetrics)
    {
        StopMonitoring();
        _monitorTimer = new Timer(async _ =>
        {
            try
            {
                var metrics = await GetCurrentMetricsAsync();
                onMetrics(metrics);
            }
            catch { }
        }, null, TimeSpan.Zero, interval);
    }

    public void StopMonitoring()
    {
        _monitorTimer?.Dispose();
        _monitorTimer = null;
    }
}