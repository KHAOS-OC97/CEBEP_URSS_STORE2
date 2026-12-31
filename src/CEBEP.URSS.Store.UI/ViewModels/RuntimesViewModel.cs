using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Core.Runtimes;
using CEBEP.URSS.Store.Core.Services;

namespace CEBEP.URSS.Store.UI.ViewModels;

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
    }

    private void LoadPackages()
    {
        Packages.Clear();
        foreach (var pkg in PackageCatalog.All)
        {
            Packages.Add(new PackageViewModel(pkg, _packageInstaller, this));
        }
    }

    partial void OnTargetPathChanged(string value)
    {
        _settingsService.TargetGamePath = value;
        _settingsService.SaveAsync().ConfigureAwait(false);
        RefreshPackageStates();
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
        foreach (var pkg in Packages)
        {
            pkg.UpdateState(TargetPath);
        }

        // Verificar perfil
        var profile = _profileService.GetProfileAsync(TargetPath).GetAwaiter().GetResult();
        if (profile.Count > 0)
        {
            StatusText = $"Perfil desta pasta: {string.Join(", ", profile)}";
        }
    }

    [RelayCommand]
    private async Task ChooseFolderAsync()
    {
        var folderPicker = new Windows.Storage.Pickers.FolderPicker();
        folderPicker.SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.ComputerFolder;
        folderPicker.FileTypeFilter.Add("*");

        // Precisa de XamlRoot para funcionar
        // Implementação simplificada
    }

    [RelayCommand]
    private async Task ReinstallProfileAsync()
    {
        var profile = await _profileService.GetProfileAsync(TargetPath);
        if (profile.Count == 0) return;

        var confirm = await _dialogService.ShowConfirmAsync(
            "Reinstalar perfil",
            $"Reinstalar {profile.Count} pacote(s) do perfil salvo para esta pasta?",
            "Sim", "Não");

        if (!confirm) return;

        IsBusy = true;
        foreach (var id in profile)
        {
            var pkg = PackageCatalog.GetById(id);
            if (pkg != null)
            {
                await InstallPackageAsync(pkg);
            }
        }
        IsBusy = false;
    }

    internal async Task InstallPackageAsync(Package package)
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
            var result = await _packageInstaller.InstallAsync(package, TargetPath, new Progress<InstallProgress>(p =>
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
            await _dialogService.ShowMessageAsync("Falha na instalação", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}

public partial class PackageViewModel : ObservableObject
{
    public Package Package { get; }
    private readonly IPackageInstallerService _installer;
    private readonly RuntimesViewModel _parent;

    public PackageViewModel(Package package, IPackageInstallerService installer, RuntimesViewModel parent)
    {
        Package = package;
        _installer = installer;
        _parent = parent;
    }

    [ObservableProperty]
    private PackageState _state = PackageState.Absent;

    [ObservableProperty]
    private bool _isVisible = true;

    [ObservableProperty]
    private bool _isInstalling = false;

    public string StateText => State switch
    {
        PackageState.Verified => "VERIFICADO",
        PackageState.Incomplete => "INCOMPLETO",
        _ => "AUSENTE"
    };

    public string StateColor => State switch
    {
        PackageState.Verified => "#2E9E5B",
        PackageState.Incomplete => "#F5A524",
        _ => "#9DA1A9"
    };

    public void UpdateState(string targetPath)
    {
        State = _installer.GetPackageState(Package, targetPath);
    }

    [RelayCommand]
    private async Task InstallAsync()
    {
        await _parent.InstallPackageAsync(Package);
    }
}