using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Core.Essentials;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.ViewModels;

public partial class EssentialsViewModel : ObservableObject
{
    private readonly ILogger<EssentialsViewModel> _logger;
    private readonly IEssentialInstallerService _essentialInstaller;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private ObservableCollection<EssentialViewModel> _essentials = new();

    [ObservableProperty]
    private bool _isBusy = false;

    public EssentialsViewModel(
        ILogger<EssentialsViewModel> logger,
        IEssentialInstallerService essentialInstaller,
        IDialogService dialogService)
    {
        _logger = logger;
        _essentialInstaller = essentialInstaller;
        _dialogService = dialogService;

        LoadEssentials();
    }

    private void LoadEssentials()
    {
        Essentials.Clear();
        foreach (var app in CEBEP.URSS.Store.Core.Models.EssentialCatalog.All)
        {
            Essentials.Add(new EssentialViewModel(app, _essentialInstaller, _dialogService, this));
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        foreach (var essential in Essentials)
        {
            await essential.CheckInstalledAsync();
        }
    }
}

public partial class EssentialViewModel : ObservableObject
{
    private readonly CEBEP.URSS.Store.Core.Models.EssentialApp _app;
    private readonly IEssentialInstallerService _installer;
    private readonly IDialogService _dialogService;
    private readonly EssentialsViewModel _parent;

    public EssentialViewModel(CEBEP.URSS.Store.Core.Models.EssentialApp app, IEssentialInstallerService installer, IDialogService dialogService, EssentialsViewModel parent)
    {
        _app = app;
        _installer = installer;
        _dialogService = dialogService;
        _parent = parent;
    }

    public CEBEP.URSS.Store.Core.Models.EssentialApp App => _app;
    public string Title => _app.Title;
    public string Description => _app.Description;
    public string Version => _app.Version;
    public string License => _app.License;
    public string VersionAndLicense => $"{Version} · {License}";
    public string PrimaryActionText => IsInstalled ? "Desinstalar" : "Instalar";
    public ICommand PrimaryActionCommand => IsInstalled ? UninstallCommand : InstallCommand;
    public string SourceUrl => _app.SourceUrl;
    public bool RequiresAdmin => _app.RequiresAdmin;

    [ObservableProperty]
    private bool _isInstalled = false;

    [ObservableProperty]
    private bool _isBusy = false;

    [ObservableProperty]
    private string _statusText = "";

    public string StateText => IsInstalled ? "Instalado" : (RequiresAdmin ? "Requer admin" : "Disponível");
    public string StateColor => IsInstalled ? "#2E9E5B" : (RequiresAdmin ? "#F5A524" : "#E2B45C");

    partial void OnIsInstalledChanged(bool value)
    {
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(StateColor));
        OnPropertyChanged(nameof(PrimaryActionText));
        OnPropertyChanged(nameof(PrimaryActionCommand));
    }

    public async Task CheckInstalledAsync()
    {
        IsInstalled = await _installer.IsInstalledAsync(_app.Kind);
    }

    [RelayCommand]
    private async Task InstallAsync()
    {
        if (IsBusy) return;

        var warning = BuildWarning();
        var confirm = await _dialogService.ShowConfirmAsync(
            $"Instalar {_app.Title} {_app.Version}",
            warning,
            "Instalar", "Cancelar");

        if (!confirm) return;

        IsBusy = true;
        StatusText = $"Instalando {_app.Title}...";

        try
        {
            var success = await _installer.InstallAsync(_app.Kind, new Progress<CEBEP.URSS.Store.Core.Essentials.InstallProgress>(p =>
            {
                StatusText = p.Status;
            }));

            if (success)
            {
                StatusText = "Instalação concluída!";
                IsInstalled = true;
            }
            else
            {
                StatusText = "Falha na instalação";
                await _dialogService.ShowMessageAsync("Falha", $"Não foi possível instalar {_app.Title}");
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to install {App}", _app.Title);
            StatusText = $"Erro: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task UninstallAsync()
    {
        if (IsBusy) return;

        var confirm = await _dialogService.ShowConfirmAsync(
            $"Desinstalar {_app.Title}",
            $"Tem certeza que deseja desinstalar {_app.Title}?",
            "Desinstalar", "Cancelar");

        if (!confirm) return;

        IsBusy = true;
        StatusText = "Desinstalando...";

        try
        {
            var success = await _installer.UninstallAsync(_app.Kind);
            if (success)
            {
                StatusText = "Desinstalado";
                IsInstalled = false;
            }
            else
            {
                StatusText = "Falha ao desinstalar";
                await _dialogService.ShowMessageAsync("Falha", $"Não foi possível desinstalar {_app.Title}");
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to uninstall {App}", _app.Title);
            StatusText = $"Erro: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task LaunchAsync()
    {
        await _installer.LaunchAsync(_app.Kind);
    }

    [RelayCommand]
    private async Task OpenSourceAsync()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = _app.SourceUrl,
                UseShellExecute = true
            });
        }
        catch { }
    }

    private string BuildWarning()
    {
        var lines = new System.Collections.Generic.List<string>
        {
            $"Instalar o {_app.Title} {_app.Version}?",
            "",
            $"- É um programa de terceiros ({_app.License}), não é feito pela CEBEP."
        };

        if (_app.RequiresAdmin)
            lines.Add("- O Windows vai pedir permissão de administrador.");

        if (!string.IsNullOrEmpty(_app.Sha256))
            lines.Add("- O instalador não tem assinatura digital: o Windows ou o antivírus podem alertar.");

        lines.Add($"- Depois de instalado, ele se atualiza sozinho pelo GitHub.");

        return string.Join("\n", lines);
    }

    // Logger para uso nos comandos
    private Microsoft.Extensions.Logging.ILogger? _logger;
}