using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using CEBEP.URSS.Store.Core.Infrastructure;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Essentials;

public interface IEssentialInstallerService
{
    Task<bool> IsInstalledAsync(EssentialKind kind);
    Task<string?> GetInstallPathAsync(EssentialKind kind);
    Task<bool> InstallAsync(EssentialKind kind, IProgress<InstallProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> UninstallAsync(EssentialKind kind, CancellationToken cancellationToken = default);
    Task<bool> LaunchAsync(EssentialKind kind);
}

public record InstallProgress(string Status, double Percent, long BytesReceived, long TotalBytes);

public sealed class EssentialInstallerService : IEssentialInstallerService
{
    private readonly ILogger<EssentialInstallerService> _logger;
    private readonly IFileOperationsService _fileOps;
    private readonly IDownloadService _downloadService;
    private readonly string _tempRoot;

    public EssentialInstallerService(
        ILogger<EssentialInstallerService> logger,
        IFileOperationsService fileOps,
        IDownloadService downloadService)
    {
        _logger = logger;
        _fileOps = fileOps;
        _downloadService = downloadService;
        _tempRoot = Path.Combine(Path.GetTempPath(), "CEBEP-URSS-Store");
        Directory.CreateDirectory(_tempRoot);
    }

    public async Task<bool> IsInstalledAsync(EssentialKind kind)
    {
        var path = await GetInstallPathAsync(kind);
        return !string.IsNullOrEmpty(path) && File.Exists(path);
    }

    public async Task<string?> GetInstallPathAsync(EssentialKind kind)
    {
        var app = EssentialCatalog.GetByKind(kind);
        if (app == null) return null;

        // Verificar caminho conhecido
        var knownPath = Environment.ExpandEnvironmentVariables(app.InstallCheckPath);
        if (File.Exists(knownPath)) return knownPath;

        // Tentar registry
        try
        {
            var regPaths = new[]
            {
                $@"HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{app.UninstallKey}",
                $@"HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{app.UninstallKey}",
                $@"HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\{app.UninstallKey}"
            };

            foreach (var regPath in regPaths)
            {
                var key = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
                var parts = regPath.Split('\\');
                if (parts[0] == "HKLM:")
                    key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);

                var subKey = string.Join("\\", parts.Skip(1));
                using var reg = key.OpenSubKey(subKey);
                if (reg?.GetValue("InstallLocation") is string installLoc)
                {
                    var exePath = Path.Combine(installLoc.Trim('"'), app.ExecutableName);
                    if (File.Exists(exePath)) return exePath;
                }
            }
        }
        catch { }

        // Para Winget apps (Window Switcher)
        if (kind == EssentialKind.WindowSwitcher)
        {
            try
            {
                var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WinGet\Packages");
                var dirs = Directory.GetDirectories(root, $"{app.UninstallKey}*");
                foreach (var dir in dirs)
                {
                    var exe = Directory.GetFiles(dir, app.ExecutableName, SearchOption.AllDirectories).FirstOrDefault();
                    if (exe != null) return exe;
                }
            }
            catch { }
        }

        return null;
    }

    public async Task<bool> InstallAsync(EssentialKind kind, IProgress<InstallProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var app = EssentialCatalog.GetByKind(kind);
        if (app == null) return false;

        // Verificar requisitos
        if (app.Is64BitOnly && !Environment.Is64BitOperatingSystem)
        {
            _logger.LogWarning("{App} requer Windows 64-bit", app.Title);
            return false;
        }

        var currentBuild = Environment.OSVersion.Version.Build;
        var minBuild = ParseMinBuild(app.MinOsVersion);
        if (currentBuild < minBuild)
        {
            _logger.LogWarning("{App} requer Windows build {MinBuild}+, atual: {CurrentBuild}", app.Title, minBuild, currentBuild);
            return false;
        }

        var workDir = Path.Combine(_tempRoot, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);

        try
        {
            progress?.Report(new InstallProgress($"Preparando instalação do {app.Title}...", 0, 0, 0));

            switch (kind)
            {
                case EssentialKind.RustyFiles:
                case EssentialKind.Bugio:
                case EssentialKind.Pilune:
                    return await InstallExeAsync(app, workDir, progress, cancellationToken);

                case EssentialKind.Argus:
                    return await InstallArgusAsync(app, workDir, progress, cancellationToken);

                case EssentialKind.Topgrade:
                    return await InstallTopgradeAsync(app, workDir, progress, cancellationToken);

                case EssentialKind.WindowSwitcher:
                    return await InstallWingetAsync(app, progress, cancellationToken);

                default:
                    return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to install {App}", app.Title);
            return false;
        }
        finally
        {
            try { Directory.Delete(workDir, true); } catch { }
        }
    }

    private async Task<bool> InstallExeAsync(EssentialApp app, string workDir, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        var setupPath = Path.Combine(workDir, "setup.exe");

        await _downloadService.DownloadFileAsync(app.Url, setupPath, app.Title, p =>
        {
            progress?.Report(new InstallProgress($"Baixando {app.Title}...", p.PercentComplete, p.BytesReceived, p.TotalBytes));
        }, cancellationToken);

        if (!string.IsNullOrWhiteSpace(app.Sha256))
        {
            progress?.Report(new InstallProgress("Verificando integridade...", 100, 0, 0));
            if (!_fileOps.VerifySha256Async(setupPath, app.Sha256).GetAwaiter().GetResult())
                throw new InvalidOperationException("Falha de integridade SHA-256. Nada foi instalado.");
        }

        progress?.Report(new InstallProgress($"Instalando {app.Title}...", 100, 0, 0));

        var psi = new ProcessStartInfo
        {
            FileName = setupPath,
            UseShellExecute = true
        };
        var process = Process.Start(psi);
        await process!.WaitForExitAsync();

        // Verificar se instalou
        var installPath = await GetInstallPathAsync(app.Kind);
        return !string.IsNullOrEmpty(installPath);
    }

    private async Task<bool> InstallArgusAsync(EssentialApp app, string workDir, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        var isArm64 = RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
        var arch = isArm64 ? "arm64" : "x64";
        var sha = isArm64 ? "06046915a4345d7f713a913bc70a81fd4bbf72b3800e2b8eddc40b0977303ee3" : "75dc50e62fdb42a61d3b2735caf287b6d0471d2808c7ab59b6f6a62bfabef384";
        var url = $"https://github.com/Ray-lea/Argus/releases/download/v{app.Version}/Argus_{app.Version}_{arch}-setup.exe";

        var setupPath = Path.Combine(workDir, "Argus-setup.exe");

        await _downloadService.DownloadFileAsync(url, setupPath, app.Title, p =>
        {
            progress?.Report(new InstallProgress($"Baixando {app.Title}...", p.PercentComplete, p.BytesReceived, p.TotalBytes));
        }, cancellationToken);

        if (!_fileOps.VerifySha256Async(setupPath, sha).GetAwaiter().GetResult())
            throw new InvalidOperationException("Falha de integridade SHA-256. Nada foi instalado.");

        progress?.Report(new InstallProgress($"Instalando {app.Title}...", 100, 0, 0));

        var psi = new ProcessStartInfo
        {
            FileName = setupPath,
            UseShellExecute = true,
            Verb = "runas"
        };
        var process = Process.Start(psi);
        await process!.WaitForExitAsync();

        var installPath = await GetInstallPathAsync(app.Kind);
        return !string.IsNullOrEmpty(installPath);
    }

    private async Task<bool> InstallTopgradeAsync(EssentialApp app, string workDir, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        var zipPath = Path.Combine(workDir, "topgrade.zip");

        await _downloadService.DownloadFileAsync(app.Url, zipPath, app.Title, p =>
        {
            progress?.Report(new InstallProgress($"Baixando {app.Title}...", p.PercentComplete, p.BytesReceived, p.TotalBytes));
        }, cancellationToken);

        if (!_fileOps.VerifySha256Async(zipPath, app.Sha256).GetAwaiter().GetResult())
            throw new InvalidOperationException("Falha de integridade SHA-256. Nada foi instalado.");

        progress?.Report(new InstallProgress("Extraindo...", 100, 0, 0));

        ZipFile.ExtractToDirectory(zipPath, workDir, true);

        var exe = Directory.GetFiles(workDir, "topgrade.exe", SearchOption.AllDirectories).FirstOrDefault();
        if (exe == null) throw new InvalidOperationException("topgrade.exe não encontrado no pacote.");

        var installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CEBEP", "Topgrade");
        Directory.CreateDirectory(installDir);
        File.Copy(exe, Path.Combine(installDir, "topgrade.exe"), true);

        return true;
    }

    private async Task<bool> InstallWingetAsync(EssentialApp app, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(new InstallProgress($"Instalando {app.Title} via winget...", 0, 0, 0));

        // Verificar winget
        var wingetPath = FindWinget();
        if (wingetPath == null)
            throw new InvalidOperationException("O winget não foi encontrado. Atualize o 'Instalador de Aplicativo' pela Microsoft Store.");

        var psi = new ProcessStartInfo
        {
            FileName = wingetPath,
            Arguments = $"install {app.InstallArgs}",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        var process = Process.Start(psi);
        await process!.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            var error = await process.StandardError.ReadToEndAsync();
            throw new InvalidOperationException($"Falha na instalação via winget: {error}");
        }

        // Configurar ini para ativar Alt+Tab
        var exePath = await GetInstallPathAsync(app.Kind);
        if (exePath != null)
        {
            var iniPath = Path.Combine(Path.GetDirectoryName(exePath)!, "window-switcher.ini");
            if (!File.Exists(iniPath))
            {
                await File.WriteAllTextAsync(iniPath, "[switch-apps]\nenable = yes\n");
            }
        }

        return true;
    }

    private string? FindWinget()
    {
        var paths = new[]
        {
            @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_*\winget.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps", "Microsoft.DesktopAppInstaller_*", "winget.exe")
        };

        foreach (var pattern in paths)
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

    private int ParseMinBuild(string version)
    {
        // "10.0.19045" -> 19045
        var parts = version.Split('.');
        return parts.Length >= 3 ? int.Parse(parts[2]) : 0;
    }

    public async Task<bool> UninstallAsync(EssentialKind kind, CancellationToken cancellationToken = default)
    {
        var app = EssentialCatalog.GetByKind(kind);
        if (app == null) return false;

        try
        {
            if (kind == EssentialKind.WindowSwitcher)
            {
                // Parar processo se rodando
                foreach (var proc in Process.GetProcessesByName("window-switcher"))
                    proc.Kill();

                var psi = new ProcessStartInfo
                {
                    FileName = "winget.exe",
                    Arguments = $"uninstall --id {app.UninstallKey} -e --force",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                var process = Process.Start(psi);
                await process!.WaitForExitAsync();
                return process.ExitCode == 0;
            }
            else if (kind == EssentialKind.Topgrade)
            {
                var installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CEBEP", "Topgrade");
                var exe = Path.Combine(installDir, "topgrade.exe");
                if (File.Exists(exe))
                {
                    File.Delete(exe);
                    return true;
                }
                return false;
            }
            else if (kind == EssentialKind.Pilune)
            {
                // Pilune tem desinstalador customizado
                var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall")?
                    .GetSubKeyNames()
                    .FirstOrDefault(n => n.StartsWith("Pilune", StringComparison.OrdinalIgnoreCase));
                if (key != null)
                {
                    using var uninstallKey = Registry.CurrentUser.OpenSubKey($@"Software\Microsoft\Windows\CurrentVersion\Uninstall\{key}");
                    var uninstallString = uninstallKey?.GetValue("UninstallString")?.ToString();
                    if (!string.IsNullOrEmpty(uninstallString))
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
                }
                return false;
            }
            else
            {
                // Usar registry uninstall
                var regPaths = new[]
                {
                    $@"HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{app.UninstallKey}",
                    $@"HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{app.UninstallKey}"
                };

                foreach (var regPath in regPaths)
                {
                    var hive = regPath.StartsWith("HKLM") ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
                    var subKey = string.Join("\\", regPath.Split('\\').Skip(1));
                    using var key = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64).OpenSubKey(subKey);
                    var uninstallString = key?.GetValue("UninstallString")?.ToString();
                    if (!string.IsNullOrEmpty(uninstallString))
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
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to uninstall {App}", app.Title);
        }
        return false;
    }

    public async Task<bool> LaunchAsync(EssentialKind kind)
    {
        var path = await GetInstallPathAsync(kind);
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;

        try
        {
            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            return true;
        }
        catch
        {
            return false;
        }
    }
}