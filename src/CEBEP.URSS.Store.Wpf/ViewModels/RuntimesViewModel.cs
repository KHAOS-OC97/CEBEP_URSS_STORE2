using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Core.Runtimes;
using CEBEP.URSS.Store.Core.Services;
using CEBEP.URSS.Store.Core.Infrastructure;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.ViewModels;

public partial class RuntimesViewModel : ObservableObject
{
    private readonly ILogger<RuntimesViewModel> _logger;
    private readonly IPackageInstallerService _packageInstaller;
    private readonly IProfileService _profileService;
    private readonly ISettingsService _settingsService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private string _targetPath = "";

    [ObservableProperty]
    private ObservableCollection<PackageViewModel> _packages = new();

    [ObservableProperty]
    private string _filter = "All";

    [ObservableProperty]
    private bool _isBusy = false;

    [ObservableProperty]
    private string _statusText = "Pronto.";

    [ObservableProperty]
    private int _progressValue = 0;

    public RuntimesViewModel(
        ILogger<RuntimesViewModel> logger,
        IPackageInstallerService packageInstaller,
        IProfileService profileService,
        ISettingsService settingsService,
        IDialogService dialogService)
    {
        _logger = logger;
        _packageInstaller = packageInstaller;
        _profileService = profileService;
        _settingsService = settingsService;
        _dialogService = dialogService;

        TargetPath = settingsService.TargetGamePath;
        LoadPackages();
        _ = RefreshPackageStatesAsync();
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
        _ = Task.Run(() => _settingsService.SaveAsync());
        _ = RefreshPackageStatesAsync();
    }

    partial void OnFilterChanged(string value)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        foreach (var pkg in Packages)
        {
            pkg.IsVisible = Filter == "All" ||
                           (Filter == "DLSS" && pkg.Package.Tag.Contains("DLSS")) ||
                           (Filter == "FSR" && pkg.Package.Tag.Contains("FSR")) ||
                           (Filter == "XeSS" && pkg.Package.Tag.Contains("XeSS"));
        }
    }

    public void RefreshPackageStates()
    {
        _ = RefreshPackageStatesAsync();
    }

    private async Task RefreshPackageStatesAsync()
    {
        var targetPath = TargetPath;
        if (string.IsNullOrWhiteSpace(targetPath))
        {
            foreach (var package in Packages)
                package.State = PackageState.Absent;
            return;
        }

        try
        {
            IsBusy = true;
            StatusText = "Verificando integridade dos componentes...";
            var stateTasks = Packages.Select(package => package.UpdateStateAsync(targetPath));
            var profileTask = _profileService.GetProfileAsync(targetPath);
            await Task.WhenAll(stateTasks);
            var profile = await profileTask;

            if (!string.Equals(targetPath, TargetPath, StringComparison.OrdinalIgnoreCase))
                return;

            StatusText = profile.Count > 0
                ? $"Perfil desta pasta: {string.Join(", ", profile)}"
                : "Verificação dos componentes concluída.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh runtime package states");
            StatusText = $"Não foi possível verificar os componentes: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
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
    public async Task ReinstallProfileAsync()
    {
        var profile = await _profileService.GetProfileAsync(TargetPath);
        if (profile.Count == 0) return;

        var confirm = await _dialogService.ShowConfirmAsync(
            "Reinstalar perfil",
            $"Reinstalar {profile.Count} pacote(s) do perfil salvo para esta pasta?",
            "Sim", "Não");

        if (!confirm) return;

        // InstallPackageAsync gerencia seu próprio IsBusy. Não marcar IsBusy aqui,
        // senão cada instalação seria ignorada pelo guard da própria ação.
        foreach (var id in profile)
        {
            var pkg = CEBEP.URSS.Store.Core.Models.PackageCatalog.GetById(id);
            if (pkg != null)
                await InstallPackageAsync(pkg);
        }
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

                // Salvar no perfil
                var profile = await _profileService.GetProfileAsync(TargetPath);
                if (!profile.Contains(package.Id))
                {
                    var newProfile = profile.Concat(new[] { package.Id }).ToList();
                    await _profileService.SaveProfileAsync(TargetPath, newProfile);
                }

                await RefreshPackageStatesAsync();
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

public partial class PackageViewModel : ObservableObject
{
    public CEBEP.URSS.Store.Core.Models.Package Package { get; }
    private readonly CEBEP.URSS.Store.Core.Runtimes.IPackageInstallerService _installer;
    private readonly Func<CEBEP.URSS.Store.Core.Models.Package, Task> _installAction;

    public PackageViewModel(CEBEP.URSS.Store.Core.Models.Package package, CEBEP.URSS.Store.Core.Runtimes.IPackageInstallerService installer, Func<CEBEP.URSS.Store.Core.Models.Package, Task> installAction)
    {
        Package = package;
        _installer = installer;
        _installAction = installAction;
    }

    [ObservableProperty]
    private CEBEP.URSS.Store.Core.Models.PackageState _state = CEBEP.URSS.Store.Core.Models.PackageState.Absent;

    [ObservableProperty]
    private bool _isVisible = true;

    [ObservableProperty]
    private bool _isInstalling = false;

    public string StateText => State switch
    {
        CEBEP.URSS.Store.Core.Models.PackageState.Verified => "VERIFICADO",
        CEBEP.URSS.Store.Core.Models.PackageState.Incomplete => "INCOMPLETO",
        _ => "AUSENTE"
    };

    public string StateColor => State switch
    {
        CEBEP.URSS.Store.Core.Models.PackageState.Verified => "#2E9E5B",
        CEBEP.URSS.Store.Core.Models.PackageState.Incomplete => "#F5A524",
        _ => "#9DA1A9"
    };

    public async Task UpdateStateAsync(string targetPath)
    {
        // SHA-256 de vários componentes pode fazer I/O pesado em discos lentos.
        State = await Task.Run(() => _installer.GetPackageState(Package, targetPath));
    }

    [RelayCommand]
    private async Task InstallAsync()
    {
        await _installAction(Package);
    }
}