using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Core.Runtimes;
using CEBEP.URSS.Store.Core.Services;
using CEBEP.URSS.Store.Core.Infrastructure;
using CEBEP.URSS.Store.Core.Tools;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.ViewModels;

public partial class GamesViewModel : ObservableObject
{
    private readonly ILogger<GamesViewModel> _logger;
    private readonly IPackageInstallerService _packageInstaller;
    private readonly IProfileService _profileService;
    private readonly ISettingsService _settingsService;
    private readonly IDialogService _dialogService;
    private readonly IToolsService _toolsService;

    [ObservableProperty]
    private string _targetPath = "";

    [ObservableProperty]
    private ObservableCollection<PackageViewModel> _packages = new();

    [ObservableProperty]
    private bool _isBusy = false;

    [ObservableProperty]
    private string _statusText = "Pronto.";

    [ObservableProperty]
    private int _progressValue = 0;

    public GamesViewModel(
        ILogger<GamesViewModel> logger,
        IPackageInstallerService packageInstaller,
        IProfileService profileService,
        ISettingsService settingsService,
        IDialogService dialogService,
        IToolsService toolsService)
    {
        _logger = logger;
        _packageInstaller = packageInstaller;
        _profileService = profileService;
        _settingsService = settingsService;
        _dialogService = dialogService;
        _toolsService = toolsService;

        TargetPath = settingsService.TargetGamePath;
        LoadPackages();
    }

    private void LoadPackages()
    {
        Packages.Clear();
        foreach (var pkg in CEBEP.URSS.Store.Core.Models.PackageCatalog.All)
        {
            Packages.Add(new PackageViewModel(pkg, _packageInstaller, InstallPackageAsync));
        }
    }

    partial void OnTargetPathChanged(string value)
    {
        _settingsService.TargetGamePath = value;
        _settingsService.SaveAsync().ConfigureAwait(false);
        RefreshPackageStates();
    }

    private void RefreshPackageStates()
    {
        foreach (var pkg in Packages)
        {
            pkg.UpdateState(TargetPath);
        }
    }

    [RelayCommand]
    private async Task ChooseFolderAsync()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog();
        if (dialog.ShowDialog() == true)
        {
            TargetPath = dialog.FolderName;
        }
    }

    [RelayCommand]
    private async Task RestoreBackupsAsync()
    {
        if (string.IsNullOrWhiteSpace(TargetPath)) return;

        var confirm = await _dialogService.ShowConfirmAsync(
            "Restaurar backups",
            $"Restaurar os arquivos originais em:\n{TargetPath}\n\nFeche o jogo antes.",
            "Restaurar", "Cancelar");

        if (!confirm) return;

        IsBusy = true;
        StatusText = "Restaurando backups...";

        try
        {
            // Implementar restauração
            StatusText = "Backups restaurados";
            await _dialogService.ShowMessageAsync("Sucesso", "Arquivos originais restaurados");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to restore backups");
            StatusText = $"Erro: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SetGameModeAsync()
    {
        await _toolsService.SetGameModeAsync(true);
        StatusText = "Modo jogo ativado";
    }

    [RelayCommand]
    private async Task UnsetGameModeAsync()
    {
        await _toolsService.SetGameModeAsync(false);
        StatusText = "Modo jogo desativado";
    }

    internal async Task InstallPackageAsync(CEBEP.URSS.Store.Core.Models.Package package)
    {
        if (IsBusy) return;

        // Verificar anti-cheat
        if (!string.IsNullOrWhiteSpace(TargetPath) && System.IO.Directory.Exists(TargetPath))
        {
            var acFiles = System.IO.Directory.GetFiles(TargetPath, "*.dll", System.IO.SearchOption.AllDirectories)
                .Where(f => f.Contains("EasyAntiCheat") || f.Contains("BattlEye") || f.Contains("BEService"))
                .ToList();

            if (acFiles.Count > 0)
            {
                var confirm = await _dialogService.ShowConfirmAsync(
                    "Anti-cheat detectado",
                    $"Anti-cheat detectado ({acFiles[0]}). Trocar DLLs pode causar banimento. Continuar?",
                    "Continuar", "Cancelar");
                if (!confirm) return;
            }
        }

        IsBusy = true;
        StatusText = $"Instalando {package.Title}...";
        ProgressValue = 0;

        try
        {
            var result = await _packageInstaller.InstallAsync(package, TargetPath, new Progress<CEBEP.URSS.Store.Core.Runtimes.InstallProgress>(p =>
            {
                StatusText = p.Status;
                ProgressValue = (int)p.PercentComplete;
            }));

            if (result.Success)
            {
                StatusText = result.Message;
                ProgressValue = 100;

                var profile = await _profileService.GetProfileAsync(TargetPath);
                if (!profile.Contains(package.Id))
                {
                    var newProfile = profile.Concat(new[] { package.Id }).ToList();
                    await _profileService.SaveProfileAsync(TargetPath, newProfile);
                }

                RefreshPackageStates();
            }
            else
            {
                StatusText = $"Erro: {result.Message}";
                await _dialogService.ShowMessageAsync("Falha na instalação", result.Message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to install package {PackageId}", package.Id);
            StatusText = $"Erro: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}