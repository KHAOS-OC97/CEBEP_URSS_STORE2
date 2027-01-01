using System;
using System.Collections.Generic;
using System.Management;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Services;

public interface IHardwareDetectionService
{
    Task<IReadOnlyList<GpuInfo>> GetGpuInventoryAsync();
    Task<IReadOnlyList<Models.DriveInfo>> GetDrivesAsync();
    Task<SystemInfo> GetSystemInfoAsync();
    Task<(double cpu, double memory, double disk)> GetSystemUsageAsync();
}

public sealed class HardwareDetectionService : IHardwareDetectionService
{
    private readonly ILogger<HardwareDetectionService> _logger;

    public HardwareDetectionService(ILogger<HardwareDetectionService> logger)
    {
        _logger = logger;
    }

    public async Task<IReadOnlyList<GpuInfo>> GetGpuInventoryAsync()
    {
        var devices = new Dictionary<string, GpuInfoBuilder>(StringComparer.OrdinalIgnoreCase);

        // Win32_VideoController
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");
            foreach (ManagementObject obj in searcher.Get())
            {
                try
                {
                    var code = obj["ConfigManagerErrorCode"] as uint? ?? 0;
                    if (code != 0) continue;

                    var status = obj["Status"]?.ToString() ?? "";
                    if (status is "Error" or "Degraded" or "Pred Fail") continue;

                    var name = obj["Name"]?.ToString()?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    if (name.Contains("Microsoft Basic Render Driver", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("Microsoft Remote Display Adapter", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var pnpId = obj["PNPDeviceID"]?.ToString() ?? "";
                    var driverVersion = obj["DriverVersion"]?.ToString() ?? "";
                    long memory = 0;
                    try
                    {
                        var reported = Convert.ToInt64(obj["AdapterRAM"] ?? 0);
                        if (reported > 0 && reported < 3800000000) memory = reported;
                    }
                    catch { }

                    var key = string.IsNullOrWhiteSpace(pnpId) ? name.ToUpperInvariant() : pnpId.ToUpperInvariant();
                    if (!devices.TryGetValue(key, out var builder))
                    {
                        builder = new GpuInfoBuilder
                        {
                            Name = name,
                            PnpId = pnpId,
                            DriverVersion = driverVersion,
                            DeviceStatus = "Disponível",
                            MemoryBytes = memory
                        };
                        devices[key] = builder;
                    }
                    else
                    {
                        if (string.IsNullOrWhiteSpace(builder.DriverVersion) && !string.IsNullOrWhiteSpace(driverVersion))
                            builder.DriverVersion = driverVersion;
                        if (builder.MemoryBytes <= 0 && memory > 0)
                            builder.MemoryBytes = memory;
                    }
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to query Win32_VideoController");
        }

        // PnP Devices (Display class)
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE PNPClass='Display'");
            foreach (ManagementObject obj in searcher.Get())
            {
                try
                {
                    var code = obj["ConfigManagerErrorCode"] as uint? ?? 0;
                    if (code != 0) continue;

                    var name = obj["Name"]?.ToString()?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    var pnpId = obj["PNPDeviceID"]?.ToString() ?? "";
                    var status = "Disponível";

                    var key = string.IsNullOrWhiteSpace(pnpId) ? name.ToUpperInvariant() : pnpId.ToUpperInvariant();
                    if (!devices.TryGetValue(key, out var builder))
                    {
                        devices[key] = new GpuInfoBuilder
                        {
                            Name = name,
                            PnpId = pnpId,
                            DeviceStatus = status,
                            MemoryBytes = 0
                        };
                    }
                    else
                    {
                        builder.DeviceStatus = status;
                    }
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to query Win32_PnPEntity for Display");
        }

        var result = new List<GpuInfo>();
        foreach (var builder in devices.Values)
        {
            var kind = HardwareHelper.GetGpuKind(builder.Name, builder.PnpId);
            var vendor = HardwareHelper.GetGpuVendor(builder.Name, builder.PnpId);

            result.Add(new GpuInfo(
                builder.Name,
                builder.PnpId,
                vendor,
                kind,
                builder.DriverVersion,
                builder.DeviceStatus,
                HardwareHelper.FormatBytes(builder.MemoryBytes),
                builder.MemoryBytes
            ));
        }

        result.Sort((a, b) =>
        {
            var aOrder = a.Kind == GpuKind.Dedicated ? 0 : a.Kind == GpuKind.Integrated ? 1 : 2;
            var bOrder = b.Kind == GpuKind.Dedicated ? 0 : b.Kind == GpuKind.Integrated ? 1 : 2;
            return aOrder != bOrder ? aOrder.CompareTo(bOrder) : string.Compare(a.Name, b.Name, StringComparison.Ordinal);
        });

        return result;
    }

    public async Task<IReadOnlyList<Models.DriveInfo>> GetDrivesAsync()
    {
        var drives = new List<Models.DriveInfo>();

        foreach (var drive in System.IO.DriveInfo.GetDrives())
        {
            try
            {
                var root = drive.Name;
                var letter = root.TrimEnd('\\');
                var kind = drive.DriveType switch
                {
                    DriveType.Fixed => "Disco local",
                    DriveType.Removable => "Removível",
                    DriveType.Network => "Rede",
                    DriveType.CDRom => "CD ou DVD",
                    _ => "Unidade"
                };

                string format = "";
                try { format = drive.DriveFormat; } catch { }

                string title = $"Disco {letter}";
                string info = "Sem mídia ou indisponível";
                double used = 0;

                if (drive.IsReady && drive.TotalSize > 0)
                {
                    if (!string.IsNullOrWhiteSpace(drive.VolumeLabel))
                        title = $"Disco {letter}  {drive.VolumeLabel}";

                    info = $"{HardwareHelper.FormatBytes(drive.AvailableFreeSpace)} livres de {HardwareHelper.FormatBytes(drive.TotalSize)}";
                    used = 100 - 100.0 * drive.AvailableFreeSpace / drive.TotalSize;
                }

                drives.Add(new Models.DriveInfo(
                    letter,
                    drive.VolumeLabel ?? "",
                    kind,
                    format,
                    drive.IsReady,
                    drive.TotalSize,
                    drive.AvailableFreeSpace,
                    used
                ));
            }
            catch { }
        }

        return drives;
    }

    public async Task<SystemInfo> GetSystemInfoAsync()
    {
        string osVersion = Environment.OSVersion.Version.ToString();
        string osBuild = Environment.OSVersion.Version.Build.ToString();
        bool isElevated = false;
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            isElevated = principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch { }

        string processorName = "Desconhecido";
        long totalMemory = 0;
        long availableMemory = 0;

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor");
            foreach (ManagementObject obj in searcher.Get())
            {
                processorName = obj["Name"]?.ToString()?.Trim() ?? "Desconhecido";
                break;
            }
        }
        catch { }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory, FreePhysicalMemory FROM Win32_OperatingSystem");
            foreach (ManagementObject obj in searcher.Get())
            {
                totalMemory = Convert.ToInt64(obj["TotalPhysicalMemory"] ?? 0); // WMI already reports bytes
                availableMemory = Convert.ToInt64(obj["FreePhysicalMemory"] ?? 0) * 1024; // FreePhysicalMemory is KB
                break;
            }
        }
        catch { }

        return new SystemInfo(osVersion, osBuild, isElevated, Environment.Is64BitOperatingSystem, processorName, totalMemory, availableMemory);
    }

    public async Task<(double cpu, double memory, double disk)> GetSystemUsageAsync()
    {
        double cpu = 0, memory = 0, disk = 0;

        try
        {
            // CPU - usando PerformanceCounter seria melhor, mas requer permissão
            // Usamos WMI como fallback
            using var searcher = new ManagementObjectSearcher("SELECT LoadPercentage FROM Win32_Processor");
            foreach (ManagementObject obj in searcher.Get())
            {
                cpu = Convert.ToDouble(obj["LoadPercentage"] ?? 0);
                break;
            }
        }
        catch { }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory, FreePhysicalMemory FROM Win32_OperatingSystem");
            foreach (ManagementObject obj in searcher.Get())
            {
                var total = Convert.ToInt64(obj["TotalPhysicalMemory"] ?? 0); // bytes
                var free = Convert.ToInt64(obj["FreePhysicalMemory"] ?? 0) * 1024; // KB to bytes
                if (total > 0)
                    memory = 100 - 100.0 * free / total;
                break;
            }
        }
        catch { }

        try
        {
            var systemDrive = System.IO.DriveInfo.GetDrives().FirstOrDefault(d => d.Name.StartsWith(Environment.SystemDirectory.Substring(0, 1), StringComparison.OrdinalIgnoreCase));
            if (systemDrive != null && systemDrive.IsReady && systemDrive.TotalSize > 0)
                disk = 100 - 100.0 * systemDrive.AvailableFreeSpace / systemDrive.TotalSize;
        }
        catch { }

        return (cpu, memory, disk);
    }

    private class GpuInfoBuilder
    {
        public string Name { get; set; } = "";
        public string PnpId { get; set; } = "";
        public string DriverVersion { get; set; } = "";
        public string DeviceStatus { get; set; } = "";
        public long MemoryBytes { get; set; }
    }
}