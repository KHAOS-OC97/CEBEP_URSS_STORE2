using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using CEBEP.URSS.Store.Core.Infrastructure;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Tools;

public interface IToolsService
{
    // Disk Map
    Task<Dictionary<string, long>> GetDiskMapAsync(string rootPath, CancellationToken cancellationToken = default);

    // Organize Downloads
    Task<int> OrganizeDownloadsAsync(bool undo, CancellationToken cancellationToken = default);

    // Programs
    Task<IReadOnlyList<InstalledProgram>> GetInstalledProgramsAsync();
    Task<bool> UninstallProgramAsync(string uninstallString);

    // Startup
    Task<IReadOnlyList<StartupItem>> GetStartupItemsAsync();
    Task<bool> ToggleStartupItemAsync(string name, bool enable);

    // Leftovers
    Task<IReadOnlyList<string>> FindLeftoversAsync();

    // Duplicates
    Task<IReadOnlyList<DuplicateGroup>> FindDuplicatesAsync(string rootPath, CancellationToken cancellationToken = default);

    // Large Old Files
    Task<IReadOnlyList<LargeFileInfo>> FindLargeOldFilesAsync(string rootPath, CancellationToken cancellationToken = default);

    // Game Mode
    Task<bool> SetGameModeAsync(bool enable);

    // Disk Speed
    Task<bool> RunDiskSpeedTestAsync(char driveLetter = 'C');

    // Faulty Drivers
    Task<IReadOnlyList<string>> GetFaultyDriversAsync();

    // Install Programs (winget)
    Task<bool> InstallWingetPackageAsync(string packageId);

    // Update Programs
    Task<bool> UpdateWingetPackageAsync(string packageId);

    // Temperatures
    Task<(string cpu, string gpu, string drives)> GetTemperaturesAsync();

    // Restore Point
    Task<bool> CreateRestorePointAsync();

    // App Update
    Task<AppUpdateResult> CheckForAppUpdateAsync();
    Task<AppUpdateResult> DownloadAndApplyAppUpdateAsync(IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
}

public record InstalledProgram(string Name, string Version, string Publisher, string UninstallString, string InstallLocation);
public record StartupItem(string Name, string Command, bool Enabled);
public record DuplicateGroup(string Hash, long Size, IReadOnlyList<string> Files);
public record LargeFileInfo(string Path, long Size, DateTime LastWriteTime);
public record AppUpdateResult(bool Success, string Message, int? NewBuild = null);

public sealed class ToolsService : IToolsService
{
    private readonly ILogger<ToolsService> _logger;
    private readonly IFileOperationsService _fileOps;
    private readonly string _appDataPath;
    private readonly string _organizeLogPath;

    public ToolsService(ILogger<ToolsService> logger, IFileOperationsService fileOps)
    {
        _logger = logger;
        _fileOps = fileOps;
        _appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CEBEP", "URSS Store");
        _organizeLogPath = Path.Combine(_appDataPath, "organize.csv");
        Directory.CreateDirectory(_appDataPath);
    }

    public async Task<Dictionary<string, long>> GetDiskMapAsync(string rootPath, CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, long>();

        if (!Directory.Exists(rootPath)) return result;

        var dirs = Directory.GetDirectories(rootPath);
        foreach (var dir in dirs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var size = await _fileOps.GetDirectorySizeAsync(dir, cancellationToken);
                result[Path.GetFileName(dir)] = size;
            }
            catch { }
        }

        return result.OrderByDescending(kvp => kvp.Value).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    }

    public async Task<int> OrganizeDownloadsAsync(bool undo, CancellationToken cancellationToken = default)
    {
        var downloadsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        if (!Directory.Exists(downloadsPath)) return 0;

        int moved = 0;

        if (undo)
        {
            if (!File.Exists(_organizeLogPath)) return 0;

            var lines = await File.ReadAllLinesAsync(_organizeLogPath, cancellationToken);
            foreach (var line in lines.Skip(1)) // Skip header
            {
                cancellationToken.ThrowIfCancellationRequested();
                var parts = line.Split(',');
                if (parts.Length >= 2)
                {
                    var from = parts[0].Trim('"');
                    var to = parts[1].Trim('"');
                    if (File.Exists(to) && !File.Exists(from))
                    {
                        try
                        {
                            File.Move(to, from);
                            moved++;
                        }
                        catch { }
                    }
                }
            }

            File.Delete(_organizeLogPath);
            return moved;
        }

        var types = new Dictionary<string, string[]>
        {
            ["Imagens"] = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".tiff" },
            ["Videos"] = new[] { ".mp4", ".mkv", ".mov", ".avi", ".webm", ".flv" },
            ["Documentos"] = new[] { ".pdf", ".docx", ".xlsx", ".pptx", ".txt", ".doc", ".rtf" },
            ["Instaladores"] = new[] { ".exe", ".msi", ".appx", ".msix" },
            ["Compactados"] = new[] { ".zip", ".rar", ".7z", ".tar", ".gz" }
        };

        using var logWriter = new StreamWriter(_organizeLogPath, false, System.Text.Encoding.UTF8);
        await logWriter.WriteLineAsync("From,To");

        foreach (var file in Directory.GetFiles(downloadsPath))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var ext = Path.GetExtension(file).ToLowerInvariant();
            var category = types.FirstOrDefault(kvp => kvp.Value.Contains(ext)).Key;

            if (category == null) continue;

            var targetDir = Path.Combine(downloadsPath, category);
            var targetFile = Path.Combine(targetDir, Path.GetFileName(file));

            if (File.Exists(targetFile)) continue;

            Directory.CreateDirectory(targetDir);
            try
            {
                File.Move(file, targetFile);
                await logWriter.WriteLineAsync($"\"{file}\",\"{targetFile}\"");
                moved++;
            }
            catch { }
        }

        return moved;
    }

    public async Task<IReadOnlyList<InstalledProgram>> GetInstalledProgramsAsync()
    {
        var programs = new List<InstalledProgram>();
        var regPaths = new[]
        {
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
            @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall",
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"
        };

        foreach (var basePath in regPaths)
        {
            using var baseKey = RegistryKey.OpenBaseKey(
                basePath.StartsWith("SOFTWARE\\WOW6432Node") ? RegistryHive.LocalMachine : RegistryHive.CurrentUser,
                RegistryView.Registry64).OpenSubKey(basePath);

            if (baseKey == null) continue;

            foreach (var subKeyName in baseKey.GetSubKeyNames())
            {
                using var subKey = baseKey.OpenSubKey(subKeyName);
                if (subKey == null) continue;

                var systemComponent = subKey.GetValue("SystemComponent") as int? ?? 0;
                if (systemComponent == 1) continue;

                var name = subKey.GetValue("DisplayName")?.ToString();
                if (string.IsNullOrWhiteSpace(name)) continue;

                var version = subKey.GetValue("DisplayVersion")?.ToString() ?? "";
                var publisher = subKey.GetValue("Publisher")?.ToString() ?? "";
                var uninstallString = subKey.GetValue("UninstallString")?.ToString() ?? "";
                var installLocation = subKey.GetValue("InstallLocation")?.ToString() ?? "";

                programs.Add(new InstalledProgram(name, version, publisher, uninstallString, installLocation));
            }
        }

        return programs.DistinctBy(p => p.Name).OrderBy(p => p.Name).ToList();
    }

    public async Task<bool> UninstallProgramAsync(string uninstallString)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"{uninstallString}\"",
                UseShellExecute = true
            };
            Process.Start(psi);
            return true;
        }
        catch { return false; }
    }

    public async Task<IReadOnlyList<StartupItem>> GetStartupItemsAsync()
    {
        var items = new List<StartupItem>();
        var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
        var runOffKey = Registry.CurrentUser.OpenSubKey(@"Software\CEBEP\RunOff", true) ?? Registry.CurrentUser.CreateSubKey(@"Software\CEBEP\RunOff");

        if (runKey != null)
        {
            foreach (var name in runKey.GetValueNames())
            {
                var cmd = runKey.GetValue(name)?.ToString() ?? "";
                items.Add(new StartupItem(name, cmd, true));
            }
        }

        if (runOffKey != null)
        {
            foreach (var name in runOffKey.GetValueNames())
            {
                var cmd = runOffKey.GetValue(name)?.ToString() ?? "";
                items.Add(new StartupItem(name, cmd, false));
            }
        }

        return items;
    }

    public async Task<bool> ToggleStartupItemAsync(string name, bool enable)
    {
        try
        {
            var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
            var runOffKey = Registry.CurrentUser.OpenSubKey(@"Software\CEBEP\RunOff", true) ?? Registry.CurrentUser.CreateSubKey(@"Software\CEBEP\RunOff");

            if (enable)
            {
                // Mover de RunOff para Run
                var value = runOffKey?.GetValue(name);
                if (value != null)
                {
                    runKey?.SetValue(name, value, RegistryValueKind.String);
                    runOffKey?.DeleteValue(name);
                }
            }
            else
            {
                // Mover de Run para RunOff
                var value = runKey?.GetValue(name);
                if (value != null)
                {
                    runOffKey?.SetValue(name, value, RegistryValueKind.String);
                    runKey?.DeleteValue(name);
                }
            }
            return true;
        }
        catch { return false; }
    }

    public async Task<IReadOnlyList<string>> FindLeftoversAsync()
    {
        var leftovers = new List<string>();
        var knownPrefixes = new[] { "Microsoft", "Packages", "Temp", "CrashDumps", "CEBEP" };

        // Obter nomes de programas instalados
        var installedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var programs = await GetInstalledProgramsAsync();
        foreach (var p in programs)
        {
            installedNames.Add(p.Name);
            if (!string.IsNullOrEmpty(p.Publisher))
                installedNames.Add(p.Publisher);
        }

        var appDataDirs = new[] { Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) };

        foreach (var baseDir in appDataDirs)
        {
            if (!Directory.Exists(baseDir)) continue;

            foreach (var dir in Directory.GetDirectories(baseDir))
            {
                var name = Path.GetFileName(dir);
                if (knownPrefixes.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase))) continue;
                if (installedNames.Any(n => name.Contains(n, StringComparison.OrdinalIgnoreCase))) continue;

                leftovers.Add(dir);
            }
        }

        return leftovers;
    }

    public async Task<IReadOnlyList<DuplicateGroup>> FindDuplicatesAsync(string rootPath, CancellationToken cancellationToken = default)
    {
        var groups = new List<DuplicateGroup>();

        if (!Directory.Exists(rootPath)) return groups;

        // Primeiro agrupar por tamanho (>1MB)
        var filesBySize = new Dictionary<long, List<string>>();
        foreach (var file in Directory.EnumerateFiles(rootPath, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var fi = new FileInfo(file);
                if (fi.Length > 1024 * 1024) // > 1MB
                {
                    if (!filesBySize.TryGetValue(fi.Length, out var list))
                        filesBySize[fi.Length] = list = new List<string>();
                    list.Add(file);
                }
            }
            catch { }
        }

        // Para cada grupo de mesmo tamanho, calcular hash
        foreach (var kvp in filesBySize.Where(k => k.Value.Count > 1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var hashes = new Dictionary<string, List<string>>();

            foreach (var file in kvp.Value)
            {
                try
                {
                    var hash = await _fileOps.ComputeSha256Async(file, cancellationToken);
                    if (!hashes.TryGetValue(hash, out var list))
                        hashes[hash] = list = new List<string>();
                    list.Add(file);
                }
                catch { }
            }

            foreach (var hkvp in hashes.Where(h => h.Value.Count > 1))
            {
                groups.Add(new DuplicateGroup(hkvp.Key, kvp.Key, hkvp.Value));
            }
        }

        return groups.OrderByDescending(g => g.Size).Take(30).ToList();
    }

    public async Task<IReadOnlyList<LargeFileInfo>> FindLargeOldFilesAsync(string rootPath, CancellationToken cancellationToken = default)
    {
        var files = new List<LargeFileInfo>();
        var cutoff = DateTime.Now.AddDays(-180);

        if (!Directory.Exists(rootPath)) return files;

        foreach (var file in Directory.EnumerateFiles(rootPath, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var fi = new FileInfo(file);
                if (fi.Length > 500 * 1024 * 1024 && fi.LastWriteTime < cutoff) // >500MB, >180 dias
                {
                    files.Add(new LargeFileInfo(file, fi.Length, fi.LastWriteTime));
                }
            }
            catch { }
        }

        return files.OrderByDescending(f => f.Size).Take(30).ToList();
    }

    public async Task<bool> SetGameModeAsync(bool enable)
    {
        var planFile = Path.Combine(_appDataPath, "plano.txt");

        if (enable)
        {
            // Salvar plano atual
            if (!File.Exists(planFile))
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powercfg.exe",
                    Arguments = "/getactivescheme",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };
                var proc = Process.Start(psi);
                var output = await proc!.StandardOutput.ReadToEndAsync();
                await proc.WaitForExitAsync();

                var match = System.Text.RegularExpressions.Regex.Match(output, @"[0-9a-f-]{36}");
                if (match.Success)
                    await File.WriteAllTextAsync(planFile, match.Value);
            }

            // Ativar Alto Desempenho
            var psi2 = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = "/setactive SCHEME_MIN",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            var proc2 = Process.Start(psi2);
            await proc2.WaitForExitAsync();
            return proc2.ExitCode == 0;
        }
        else
        {
            // Restaurar plano anterior
            if (File.Exists(planFile))
            {
                var savedPlan = await File.ReadAllTextAsync(planFile);
                var psi = new ProcessStartInfo
                {
                    FileName = "powercfg.exe",
                    Arguments = $"/setactive {savedPlan}",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                var proc = Process.Start(psi);
                await proc.WaitForExitAsync();
                File.Delete(planFile);
                return proc.ExitCode == 0;
            }
            return false;
        }
    }

    public async Task<bool> RunDiskSpeedTestAsync(char driveLetter = 'C')
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/k winsat disk -drive {driveLetter}",
                UseShellExecute = true,
                Verb = "runas"
            };
            Process.Start(psi);
            return true;
        }
        catch { return false; }
    }

    public async Task<IReadOnlyList<string>> GetFaultyDriversAsync()
    {
        var faulty = new List<string>();
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher("SELECT Name, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0");
            foreach (ManagementObject obj in searcher.Get())
            {
                var name = obj["Name"]?.ToString() ?? "Desconhecido";
                var code = obj["ConfigManagerErrorCode"]?.ToString() ?? "?";
                faulty.Add($"{name} (código {code})");
            }
        }
        catch { }
        return faulty;
    }

    public async Task<bool> InstallWingetPackageAsync(string packageId)
    {
        var winget = FindWinget();
        if (winget == null) return false;

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = winget,
                Arguments = $"install --id {packageId} -e --accept-source-agreements --accept-package-agreements",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            var proc = Process.Start(psi);
            await proc!.WaitForExitAsync();
            return proc.ExitCode == 0;
        }
        catch { return false; }
    }

    public async Task<bool> UpdateWingetPackageAsync(string packageId)
    {
        var winget = FindWinget();
        if (winget == null) return false;

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = winget,
                Arguments = $"upgrade --id {packageId} -e",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            var proc = Process.Start(psi);
            await proc!.WaitForExitAsync();
            return proc.ExitCode == 0;
        }
        catch { return false; }
    }

    private string? FindWinget()
    {
        var patterns = new[]
        {
            @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_*\winget.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps", "Microsoft.DesktopAppInstaller_*", "winget.exe")
        };

        foreach (var pattern in patterns)
        {
            var dir = Path.GetDirectoryName(pattern)!;
            var file = Path.GetFileName(pattern);
            try
            {
                var matches = Directory.GetFiles(dir, file, SearchOption.AllDirectories);
                if (matches.Length > 0) return matches[0];
            }
            catch { }
        }
        return null;
    }

    public async Task<(string cpu, string gpu, string drives)> GetTemperaturesAsync()
    {
        string cpu = "N/A", gpu = "N/A", drives = "N/A";

        try
        {
            // GPU via nvidia-smi
            var psi = new ProcessStartInfo
            {
                FileName = "nvidia-smi.exe",
                Arguments = "--query-gpu=temperature.gpu,utilization.gpu --format=csv,noheader,nounits",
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
                if (parts.Length >= 2)
                    gpu = $"GPU {parts[1].Trim()}%  {parts[0].Trim()}°C";
            }
        }
        catch { }

        try
        {
            // CPU via WMI
            using var searcher = new System.Management.ManagementObjectSearcher("SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
            foreach (ManagementObject obj in searcher.Get())
            {
                var tempK = Convert.ToDouble(obj["CurrentTemperature"] ?? 0);
                var tempC = tempK / 10 - 273.15;
                cpu = $"{tempC:N1}°C";
                break;
            }
        }
        catch { }

        try
        {
            // Drives via StorageReliabilityCounter
            using var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM MSFT_PhysicalDisk");
            var driveTemps = new List<string>();
            foreach (ManagementObject obj in searcher.Get())
            {
                var name = obj["FriendlyName"]?.ToString() ?? "Disco";
                // Temperatura não está diretamente disponível aqui sem StorageReliabilityCounter
                driveTemps.Add($"{name}: N/A");
            }
            drives = string.Join("; ", driveTemps);
        }
        catch { }

        return (cpu, gpu, drives);
    }

    public async Task<bool> CreateRestorePointAsync()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -Command \"try { Checkpoint-Computer -Description 'CEBEP' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop -WarningAction Stop } catch { $_; pause; exit 1 }\"",
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            };
            var proc = Process.Start(psi);
            await proc!.WaitForExitAsync();
            return proc.ExitCode == 0;
        }
        catch { return false; }
    }

    public async Task<AppUpdateResult> CheckForAppUpdateAsync()
    {
        // Verificar atualização no GitHub (repositório de releases)
        // Implementação simplificada - na prática faria request à API do GitHub
        return await Task.FromResult(new AppUpdateResult(false, "Verificação de atualização não implementada nesta versão."));
    }

    public async Task<AppUpdateResult> DownloadAndApplyAppUpdateAsync(IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        // Baixar manifest.json, manifest.sig, app.ps1 do GitHub Releases
        // Verificar assinatura RSA
        // Aplicar atualização
        return await Task.FromResult(new AppUpdateResult(false, "Atualização automática não implementada nesta versão."));
    }
}