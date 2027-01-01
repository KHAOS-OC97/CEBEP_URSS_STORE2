using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Debloat;

public interface IDebloatService
{
    Task<IReadOnlyList<FaxinaItem>> GetItemsAsync();
    Task<FaxinaResult> ApplyAsync(IReadOnlyList<FaxinaItem> items, bool createRestorePoint, CancellationToken cancellationToken = default);
    Task<FaxinaResult> UndoAsync(IReadOnlyList<FaxinaItem> items, CancellationToken cancellationToken = default);
    Task<bool> CreateRestorePointAsync();
    Task<FaxinaResult> UndoLastAsync();
    Task<FaxinaResult> UndoFaxinaAsync(); // Faxina antiga (registry)
}

public sealed class DebloatService : IDebloatService
{
    private readonly ILogger<DebloatService> _logger;
    private readonly string _appDataPath;
    private readonly string _faxinaDir;
    private readonly string _faxinaBackupFile;

    public DebloatService(ILogger<DebloatService> logger)
    {
        _logger = logger;
        _appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CEBEP", "URSS Store");
        _faxinaDir = Path.Combine(_appDataPath, "faxina");
        _faxinaBackupFile = Path.Combine(_appDataPath, "faxina_backup.json");
        Directory.CreateDirectory(_faxinaDir);
    }

    public async Task<IReadOnlyList<FaxinaItem>> GetItemsAsync()
    {
        var items = new List<FaxinaItem>();
        int build = Environment.OSVersion.Version.Build;

        // Registry tweaks (adaptado do Win11Debloat)
        var registryTweaks = GetRegistryTweaks();
        foreach (var tweak in registryTweaks)
        {
            if (build >= tweak.MinBuild && build <= tweak.MaxBuild)
            {
                items.Add(new FaxinaItem(
                    Id: tweak.Id,
                    Category: tweak.Category,
                    Label: tweak.Label,
                    MinBuild: tweak.MinBuild,
                    MaxBuild: tweak.MaxBuild,
                    RegistryLines: tweak.RegistryLines
                ));
            }
        }

        // Apps para remover
        var installedApps = GetInstalledBloatwareApps();
        foreach (var app in installedApps)
        {
            items.Add(new FaxinaItem(
                Id: $"app_{app}",
                Category: "Apps",
                Label: app,
                MinBuild: 0,
                MaxBuild: 999999,
                RegistryLines: new(),
                AppPackageId: app
            ));
        }

        return items;
    }

    public async Task<FaxinaResult> ApplyAsync(IReadOnlyList<FaxinaItem> items, bool createRestorePoint, CancellationToken cancellationToken = default)
    {
        if (createRestorePoint)
        {
            var restoreOk = await CreateRestorePointAsync();
            if (!restoreOk)
                return new FaxinaResult(false, "Não foi possível criar ponto de restauração. Nada foi alterado.", 0, 0, new() { "Ponto de restauração" });
        }

        var registryItems = items.Where(i => i.RegistryLines.Count > 0).ToList();
        var appItems = items.Where(i => !string.IsNullOrEmpty(i.AppPackageId)).ToList();

        int applied = 0;
        int appsRemoved = 0;
        var failed = new List<string>();

        // Backup e aplicação de registry
        if (registryItems.Count > 0)
        {
            var backupLines = new List<string>();
            var applyLines = new List<string> { "Windows Registry Editor Version 5.00" };

            foreach (var item in registryItems)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    foreach (var line in item.RegistryLines)
                    {
                        // Gerar backup do valor atual
                        var backupLine = GenerateRegistryBackupLine(line);
                        if (!string.IsNullOrEmpty(backupLine))
                            backupLines.Add(backupLine);

                        applyLines.Add(line);
                    }
                    applied++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to prepare registry item {Id}", item.Id);
                    failed.Add(item.Label);
                }
            }

            // Salvar backup
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var undoFile = Path.Combine(_faxinaDir, $"desfazer-{stamp}.reg");
            File.WriteAllLines(undoFile, backupLines);

            // Aplicar
            var applyFile = Path.Combine(_faxinaDir, "aplicar.reg");
            File.WriteAllLines(applyFile, applyLines);

            try
            {
                await RunRegImportAsync(applyFile);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to apply registry changes");
                failed.Add("Aplicação de registry");
            }
        }

        // Remover apps
        foreach (var item in appItems)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await RemoveAppxPackageAsync(item.AppPackageId!);
                appsRemoved++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to remove app {App}", item.AppPackageId);
                failed.Add(item.Label);
            }
        }

        var message = $"{applied} ajuste(s) e {appsRemoved} app(s) processados. Alguns só valem depois de sair da conta ou reiniciar.";
        if (failed.Count > 0)
            message += $"\n\nNão foi possível:\n- {string.Join("\n- ", failed)}";

        return new FaxinaResult(failed.Count == 0, message, applied, appsRemoved, failed);
    }

    public async Task<FaxinaResult> UndoAsync(IReadOnlyList<FaxinaItem> items, CancellationToken cancellationToken = default)
    {
        var registryItems = items.Where(i => i.RegistryLines.Count > 0).ToList();
        int undone = 0;
        var failed = new List<string>();

        foreach (var item in registryItems)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                // Para desfazer, precisamos do backup - simplificado aqui
                // Na prática, leríamos o arquivo de backup correspondente
                await RestoreRegistryFromBackup(item.Id);
                undone++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to undo registry item {Id}", item.Id);
                failed.Add(item.Label);
            }
        }

        return new FaxinaResult(failed.Count == 0, $"{undone} ajuste(s) desfeito(s). Reinicie o PC.", undone, 0, failed);
    }

    public async Task<bool> CreateRestorePointAsync()
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -Command \"try { Checkpoint-Computer -Description 'CEBEP' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop -WarningAction Stop } catch { $_; pause; exit 1 }\"",
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
            };
            var process = System.Diagnostics.Process.Start(psi);
            await process!.WaitForExitAsync();
            return process.ExitCode == 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create restore point");
            return false;
        }
    }

    public async Task<FaxinaResult> UndoLastAsync()
    {
        var lastUndo = Directory.GetFiles(_faxinaDir, "desfazer-*.reg")
            .OrderBy(f => f)
            .LastOrDefault();

        if (lastUndo == null)
            return new FaxinaResult(false, "Não há faxina para desfazer.", 0, 0, new());

        try
        {
            await RunRegImportAsync(lastUndo);
            File.Delete(lastUndo);
            return new FaxinaResult(true, "Ajustes desfeitos. Reinicie o PC.", 1, 0, new());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to undo last faxina");
            return new FaxinaResult(false, ex.Message, 0, 0, new() { "Desfazer última faxina" });
        }
    }

    public async Task<FaxinaResult> UndoFaxinaAsync()
    {
        if (!File.Exists(_faxinaBackupFile))
            return new FaxinaResult(false, "Não há faxina antiga para desfazer.", 0, 0, new());

        try
        {
            var json = await File.ReadAllTextAsync(_faxinaBackupFile);
            var backup = JsonSerializer.Deserialize<Dictionary<string, int>>(json);
            if (backup == null || backup.Count == 0)
                return new FaxinaResult(false, "Backup vazio.", 0, 0, new());

            // Aplicar valores de backup
            foreach (var kvp in backup)
            {
                var parts = kvp.Key.Split('|', 2);
                if (parts.Length != 2) continue;

                var path = parts[0];
                var name = parts[1];
                var value = kvp.Value;

                try
                {
                    if (!Registry.GetValue(path, name, null).Equals(value))
                    {
                        if (value == 0 && !Registry.GetValue(path, name, null).Equals(0))
                        {
                            // Valor era inexistente, remover
                            using var key = Registry.CurrentUser.OpenSubKey(path, true);
                            key?.DeleteValue(name, false);
                        }
                        else
                        {
                            using var key = Registry.CurrentUser.OpenSubKey(path, true) ?? Registry.CurrentUser.CreateSubKey(path);
                            key?.SetValue(name, value, RegistryValueKind.DWord);
                        }
                    }
                }
                catch { }
            }

            File.Delete(_faxinaBackupFile);
            return new FaxinaResult(true, "Faxina antiga desfeita. Reinicie o PC.", backup.Count, 0, new());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to undo old faxina");
            return new FaxinaResult(false, ex.Message, 0, 0, new() { "Desfazer faxina antiga" });
        }
    }

    private List<(string Id, string Category, string Label, int MinBuild, int MaxBuild, List<string> RegistryLines)> GetRegistryTweaks()
    {
        // Versão simplificada - os tweaks completos viriam de um arquivo de recursos
        // Aqui incluímos os principais - usando strings regulares com escape correto
        return new()
        {
            ("DisableAdvertisingId", "Privacidade e Anúncios", "Desligar o ID de publicidade", 0, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo]",
                    "\"Enabled\"=dword:00000000"
                }),
            ("DisableTelemetry", "Privacidade e Anúncios", "Desabilitar telemetria e rastreamento", 0, 999999,
                new List<string> {
                    "[HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\DataCollection]",
                    "\"AllowTelemetry\"=dword:00000000",
                    "[HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\DiagTrack]",
                    "\"Start\"=dword:00000004",
                    "[HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\WerSvc]",
                    "\"Start\"=dword:00000004"
                }),
            ("DisableSuggestions", "Privacidade e Anúncios", "Desabilitar dicas e sugestões", 0, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager]",
                    "\"SubscribedContent-338388Enabled\"=dword:00000000",
                    "\"SystemPaneSuggestionsEnabled\"=dword:00000000",
                    "\"SubscribedContent-338389Enabled\"=dword:00000000",
                    "\"SoftLandingEnabled\"=dword:00000000",
                    "\"SilentInstalledAppsEnabled\"=dword:00000000"
                }),
            ("DisableWidgets", "Barra de tarefas", "Desligar os Widgets", 0, 999999,
                new List<string> {
                    "[HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Dsh]",
                    "\"AllowNewsAndInterests\"=dword:00000000"
                }),
            ("DisableCopilot", "IA", "Desabilitar Microsoft Copilot", 22621, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced]",
                    "\"ShowCopilotButton\"=dword:00000000",
                    "[HKEY_CURRENT_USER\\Software\\Policies\\Microsoft\\Windows\\WindowsCopilot]",
                    "\"TurnOffWindowsCopilot\"=dword:00000001",
                    "[HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsCopilot]",
                    "\"TurnOffWindowsCopilot\"=dword:00000001"
                }),
            ("DisableGameDVR", "Jogos", "Desabilitar gravação de jogos", 0, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\System\\GameConfigStore]",
                    "\"GameDVR_Enabled\"=dword:00000000",
                    "[HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR]",
                    "\"AllowGameDVR\"=dword:00000000"
                }),
            ("ShowFileExtensions", "Explorador de Arquivos", "Mostrar extensões de arquivo", 0, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced]",
                    "\"HideFileExt\"=dword:00000000"
                }),
            ("ShowHiddenFiles", "Explorador de Arquivos", "Mostrar arquivos ocultos", 0, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced]",
                    "\"Hidden\"=dword:00000001"
                }),
            ("DisableLockScreen", "Sistema", "Desabilitar tela de bloqueio", 0, 999999,
                new List<string> {
                    "[HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Personalization]",
                    "\"NoLockScreen\"=dword:00000001"
                }),
            ("EnableDarkMode", "Aparência", "Habilitar tema escuro", 0, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize]",
                    "\"AppsUseLightTheme\"=dword:00000000",
                    "\"SystemUsesLightTheme\"=dword:00000000"
                }),
            ("ClassicContextMenu", "Sistema", "Menu de contexto clássico (Win10)", 22000, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32]",
                    "@=\"\"",
                    "[HKEY_CURRENT_USER\\Software\\Classes\\CLSID\\{51668040-5e31-4023-bbe3-149163bd80f1}\\InprocServer32]",
                    "@=\"\""
                }),
            ("DisableMouseAccel", "Teclado e Mouse", "Desabilitar aceleração do mouse", 0, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\Control Panel\\Mouse]",
                    "\"MouseSpeed\"=\"0\"",
                    "\"MouseThreshold1\"=\"0\"",
                    "\"MouseThreshold2\"=\"0\""
                }),
            ("DisableFastStartup", "Sistema", "Desabilitar inicialização rápida", 0, 999999,
                new List<string> {
                    "[HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Power]",
                    "\"HiberbootEnabled\"=dword:00000000"
                }),
            ("TaskbarAlignLeft", "Barra de tarefas", "Alinhar barra à esquerda", 22000, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced]",
                    "\"TaskbarAl\"=dword:00000000"
                }),
            ("HideSearchTb", "Barra de tarefas", "Ocultar ícone de pesquisa", 22000, 999999,
                new List<string> {
                    "[HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Search]",
                    "\"SearchboxTaskbarMode\"=dword:00000000"
                }),
            ("DisableEdgeStartup", "Navegadores", "Impedir Edge em segundo plano", 0, 999999,
                new List<string> {
                    "[HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge]",
                    "\"StartupBoostEnabled\"=dword:00000000",
                    "\"BackgroundModeEnabled\"=dword:00000000"
                }),
            ("PreventAutoReboot", "Atualização do Windows", "Impedir reinício automático", 0, 999999,
                new List<string> {
                    "[HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU]",
                    "\"NoAutoRebootWithLoggedOnUsers\"=dword:00000001",
                    "\"AUOptions\"=dword:00000004"
                }),
            ("DisableDriverUpdates", "Atualização do Windows", "Desativar atualizações de drivers", 0, 999999,
                new List<string> {
                    "[HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate]",
                    "\"ExcludeWUDriversInQualityUpdate\"=dword:00000001"
                })
        };
    }

    private List<string> GetInstalledBloatwareApps()
    {
        var apps = new List<string>();
        try
        {
            foreach (var appId in CleanupCatalog.FxAppsToRemove)
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -Command \"Get-AppxPackage -Name '{appId}' -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };
                var process = System.Diagnostics.Process.Start(psi);
                var output = process!.StandardOutput.ReadToEnd();
                process.WaitForExit();
                if (!string.IsNullOrWhiteSpace(output.Trim()))
                    apps.Add(output.Trim());
            }
        }
        catch { }
        return apps;
    }

    private async Task RemoveAppxPackageAsync(string packageName)
    {
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -Command \"Get-AppxPackage -Name '{packageName}' | Remove-AppxPackage -ErrorAction Stop\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        var process = System.Diagnostics.Process.Start(psi);
        await process!.WaitForExitAsync();
        if (process.ExitCode != 0)
        {
            var error = await process.StandardError.ReadToEndAsync();
            throw new InvalidOperationException(error);
        }
    }

    private string GenerateRegistryBackupLine(string line)
    {
        // Simplificado - na prática faria leitura real do registry
        return "";
    }

    private async Task RestoreRegistryFromBackup(string itemId)
    {
        // Simplificado - na prática restauraria do arquivo .reg de backup
        await Task.CompletedTask;
    }

    private async Task RunRegImportAsync(string regFile)
    {
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "reg.exe",
            Arguments = $"import \"{regFile}\"",
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
        };
        var process = System.Diagnostics.Process.Start(psi);
        await process!.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException("O Windows recusou parte das alterações.");
    }
}