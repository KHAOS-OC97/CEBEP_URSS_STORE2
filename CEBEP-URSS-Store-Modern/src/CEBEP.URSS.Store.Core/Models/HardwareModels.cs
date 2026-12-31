using System;

namespace CEBEP.URSS.Store.Core.Models;

public enum GpuKind
{
    Dedicated,
    Integrated,
    Unknown
}

public enum GpuVendor
{
    Nvidia,
    Amd,
    Intel,
    Unknown
}

public record GpuInfo(
    string Name,
    string PnpId,
    GpuVendor Vendor,
    GpuKind Kind,
    string DriverVersion,
    string DeviceStatus,
    string MemoryText,
    long MemoryBytes
);

public record DriveInfo(
    string Letter,
    string Label,
    string Type,
    string Format,
    bool IsReady,
    long TotalSize,
    long AvailableFreeSpace,
    double UsedPercent
);

public record SystemInfo(
    string OsVersion,
    string OsBuild,
    bool IsElevated,
    bool Is64Bit,
    string ProcessorName,
    long TotalPhysicalMemory,
    long AvailablePhysicalMemory
);

public static class HardwareHelper
{
    public static GpuKind GetGpuKind(string name, string pnpId)
    {
        var text = (name + " " + pnpId).Trim();
        if (text.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("GeForce", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Quadro", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Tesla", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Intel", StringComparison.OrdinalIgnoreCase) && text.Contains("Arc", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Radeon RX", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Radeon PRO", StringComparison.OrdinalIgnoreCase))
        {
            return GpuKind.Dedicated;
        }
        if (text.Contains("Intel", StringComparison.OrdinalIgnoreCase) && (text.Contains("UHD", StringComparison.OrdinalIgnoreCase) || text.Contains("Iris", StringComparison.OrdinalIgnoreCase)) ||
            text.Contains("Radeon", StringComparison.OrdinalIgnoreCase) && (text.Contains("Graphics", StringComparison.OrdinalIgnoreCase) || text.Contains("Vega", StringComparison.OrdinalIgnoreCase)) ||
            text.Contains("780M") || text.Contains("760M") || text.Contains("740M") || text.Contains("680M") || text.Contains("660M"))
        {
            return GpuKind.Integrated;
        }
        if (pnpId.Contains("VEN_10DE", StringComparison.OrdinalIgnoreCase)) return GpuKind.Dedicated;
        if (pnpId.Contains("VEN_8086", StringComparison.OrdinalIgnoreCase)) return GpuKind.Integrated;
        if (pnpId.Contains("VEN_1002", StringComparison.OrdinalIgnoreCase)) return GpuKind.Unknown;
        return GpuKind.Unknown;
    }

    public static GpuVendor GetGpuVendor(string name, string pnpId)
    {
        if (pnpId.Contains("VEN_10DE", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("GeForce", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Quadro", StringComparison.OrdinalIgnoreCase))
            return GpuVendor.Nvidia;
        if (pnpId.Contains("VEN_1002", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
            return GpuVendor.Amd;
        if (pnpId.Contains("VEN_8086", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Intel", StringComparison.OrdinalIgnoreCase))
            return GpuVendor.Intel;
        return GpuVendor.Unknown;
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes >= 1L << 30) return $"{bytes / (double)(1L << 30):N2} GB";
        if (bytes >= 1L << 20) return $"{bytes / (double)(1L << 20):N1} MB";
        if (bytes >= 1L << 10) return $"{bytes / (double)(1L << 10):N1} KB";
        return $"{bytes} bytes";
    }
}