using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Cleanup;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Core.Infrastructure;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.ViewModels;

public partial class CleanupViewModel : ObservableObject
{
    private readonly ILogger<CleanupViewModel> _logger;
    private readonly ICleanupService _cleanupService;
    private readonly IDialogService _dialogService;
    private readonly IFileOperationsService _fileOps;

    internal ILogger<CleanupViewModel> Logger => _logger;
    internal IDialogService DialogService => _dialogService;

    [ObservableProperty]
    private ObservableCollection<CleanupTargetViewModel> _targets = new();

    [ObservableProperty]
    private long _totalAnalyzedBytes = 0;

    [ObservableProperty]
    private bool _isAnalyzing = false;

    [ObservableProperty]
    private bool _isCleaning = false;

    [ObservableProperty]
    private string _statusText = "Pronto.";

    public CleanupViewModel(
        ILogger<CleanupViewModel> logger,
        ICleanupService cleanupService,
        IDialogService dialogService,
        IFileOperationsService fileOps)
    {
        _logger = logger;
        _cleanupService = cleanupService;
        _dialogService = dialogService;
        _fileOps = fileOps;

        LoadTargets();
    }

    private async void LoadTargets()
    {
        var targets = await Task.Run(() => _cleanupService.GetTargetsAsync());
        Targets.Clear();
        foreach (var target in targets)
        {
            Targets.Add(new CleanupTargetViewModel(target, _cleanupService, _fileOps, this));
        }
    }

    [RelayCommand]
    private async Task AnalyzeAllAsync()
    {
        if (IsAnalyzing) return;

        IsAnalyzing = true;
        StatusText = "Analisando...";
        TotalAnalyzedBytes = 0;

        try
        {
            long total = 0;
            foreach (var target in Targets)
            {
                var size = await Task.Run(() => _fileOps.GetDirectorySizeAsync(target.Target.Path));
                target.SizeBytes = size;
                target.SizeText = _fileOps.FormatBytes(size);
                total += size;
            }

            // Lixeira
            var recycleSize = await Task.Run(() => _cleanupService.GetRecycleBinSizeAsync());
            total += recycleSize;

            TotalAnalyzedBytes = total;
            StatusText = $"Análise concluída: {_fileOps.FormatBytes(total)} podem ser liberados";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze");
            StatusText = $"Erro: {ex.Message}";
        }
        finally
        {
            IsAnalyzing = false;
        }
    }

    [RelayCommand]
    private async Task CleanAllAsync()
    {
        if (IsCleaning) return;

        var confirm = await _dialogService.ShowConfirmAsync(
            "Limpar tudo",
            $"Isso vai limpar todos os alvos selecionados. Continuar?",
            "Limpar", "Cancelar");

        if (!confirm) return;

        IsCleaning = true;
        StatusText = "Limpando...";

        try
        {
            var progress = new Progress<CleanupProgress>(p =>
            {
                StatusText = $"{p.CurrentTarget}: {_fileOps.FormatBytes(p.BytesFreed)} liberados ({p.TargetsCompleted}/{p.TotalTargets})";
            });
            var result = await Task.Run(() => _cleanupService.CleanAllAsync(progress));

            StatusText = result.Message;
            await _dialogService.ShowMessageAsync("Limpeza concluída", result.Message);

            // Atualizar tamanhos
            await AnalyzeAllAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clean");
            StatusText = $"Erro: {ex.Message}";
        }
        finally
        {
            IsCleaning = false;
        }
    }

    [RelayCommand]
    private async Task EmptyRecycleBinAsync()
    {
        var size = await Task.Run(() => _cleanupService.GetRecycleBinSizeAsync());
        if (size == 0)
        {
            StatusText = "Lixeira já está vazia";
            return;
        }

        var confirm = await _dialogService.ShowConfirmAsync(
            "Esvaziar Lixeira",
            $"Apagar definitivamente os itens da Lixeira ({_fileOps.FormatBytes(size)})?",
            "Sim", "Não");

        if (!confirm) return;

        try
        {
            await Task.Run(() => _cleanupService.EmptyRecycleBinAsync());
            StatusText = "Lixeira esvaziada";
            await _dialogService.ShowMessageAsync("Sucesso", "Lixeira esvaziada com sucesso");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to empty recycle bin");
            StatusText = $"Erro: {ex.Message}";
        }
    }
}

public partial class CleanupTargetViewModel : ObservableObject
{
    public CEBEP.URSS.Store.Core.Models.CleanupTarget Target { get; }
    private readonly ICleanupService _cleanupService;
    private readonly IFileOperationsService _fileOps;
    private readonly CleanupViewModel _parent;

    public CleanupTargetViewModel(CEBEP.URSS.Store.Core.Models.CleanupTarget target, ICleanupService cleanupService, IFileOperationsService fileOps, CleanupViewModel parent)
    {
        Target = target;
        _cleanupService = cleanupService;
        _fileOps = fileOps;
        _parent = parent;
    }

    [ObservableProperty]
    private long _sizeBytes = 0;

    [ObservableProperty]
    private string _sizeText = "Não analisado";

    [ObservableProperty]
    private bool _isSelected = true;

    [ObservableProperty]
    private bool _isCleaning = false;

    public string Title => Target.Title;
    public string Path => Target.Path;
    public string Description => Target.Description;
    public string Warning => Target.Warning;

    [RelayCommand]
    private async Task AnalyzeAsync()
    {
        if (_parent.IsAnalyzing || _parent.IsCleaning) return;

        SizeBytes = await Task.Run(() => _fileOps.GetDirectorySizeAsync(Target.Path));
        SizeText = _fileOps.FormatBytes(SizeBytes);
    }

    [RelayCommand]
    private async Task CleanAsync()
    {
        if (_parent.IsCleaning) return;

        var confirm = await _parent.DialogService.ShowConfirmAsync(
            $"Limpar {Target.Title}",
            $"{Target.Path}\n\n{Target.Warning}\n\nSerão liberados até {SizeText}.\nApagar o conteúdo?",
            "Apagar", "Cancelar");

        if (!confirm) return;

        IsCleaning = true;

        try
        {
            var result = await Task.Run(() => _cleanupService.CleanAsync(Target.Id));
            SizeBytes = 0;
            SizeText = _fileOps.FormatBytes(0);
            _parent.StatusText = result.Message;
        }
        catch (Exception ex)
        {
            _parent.Logger.LogError(ex, "Failed to clean {Target}", Target.Title);
            _parent.StatusText = $"Erro: {ex.Message}";
        }
        finally
        {
            IsCleaning = false;
        }
    }
}