using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Optimize;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.ViewModels;

public partial class OptimizeViewModel : ObservableObject
{
    private readonly ILogger<OptimizeViewModel> _logger;

    internal ILogger<OptimizeViewModel> Logger => _logger;
    private readonly IOptimizationService _optimizationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private ObservableCollection<OptimizeActionViewModel> _actions = new();

    [ObservableProperty]
    private string _selectedCategory = "Sistema";

    [ObservableProperty]
    private bool _isBusy = false;

    [ObservableProperty]
    private string _statusText = "Pronto.";

    public OptimizeViewModel(
        ILogger<OptimizeViewModel> logger,
        IOptimizationService optimizationService,
        IDialogService dialogService)
    {
        _logger = logger;
        _optimizationService = optimizationService;
        _dialogService = dialogService;

        LoadActions();
    }

    private void LoadActions()
    {
        Actions.Clear();
        foreach (var action in CEBEP.URSS.Store.Core.Models.OptimizeCatalog.All)
        {
            Actions.Add(new OptimizeActionViewModel(action, _optimizationService, _dialogService, this));
        }
    }

    public ObservableCollection<OptimizeActionViewModel> FilteredActions =>
        new ObservableCollection<OptimizeActionViewModel>(Actions.Where(a => a.Action.Category.ToString() == SelectedCategory));

    partial void OnSelectedCategoryChanged(string value)
    {
        OnPropertyChanged(nameof(FilteredActions));
    }

    [RelayCommand]
    private void SetCategory(string category)
    {
        SelectedCategory = category;
    }
}

public partial class OptimizeActionViewModel : ObservableObject
{
    private readonly CEBEP.URSS.Store.Core.Models.OptimizeAction _action;
    private readonly IOptimizationService _optimizationService;
    private readonly IDialogService _dialogService;
    private readonly OptimizeViewModel _parent;

    public OptimizeActionViewModel(CEBEP.URSS.Store.Core.Models.OptimizeAction action, IOptimizationService optimizationService, IDialogService dialogService, OptimizeViewModel parent)
    {
        _action = action;
        _optimizationService = optimizationService;
        _dialogService = dialogService;
        _parent = parent;
    }

    public CEBEP.URSS.Store.Core.Models.OptimizeAction Action => _action;
    public string Title => _action.Title;
    public string Description => _action.Description;
    public bool RequiresAdmin => _action.RequiresAdmin;
    public string Category => _action.Category.ToString();

    [ObservableProperty]
    private bool _isExecuting = false;

    [RelayCommand]
    private async Task ExecuteAsync()
    {
        if (IsExecuting) return;

        if (_action.Type == CEBEP.URSS.Store.Core.Models.ActionType.OpenSettings)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = _action.SettingsUri,
                    UseShellExecute = true
                });
            }
            catch { }
            return;
        }

        var confirm = await _dialogService.ShowConfirmAsync(
            $"Executar: {_action.Title}",
            _action.Description + (RequiresAdmin ? "\n\nRequer permissão de administrador." : ""),
            "Executar", "Cancelar");

        if (!confirm) return;

        IsExecuting = true;
        _parent.StatusText = $"Executando {_action.Title}...";

        try
        {
            bool success = false;

            switch (_action.Type)
            {
                case CEBEP.URSS.Store.Core.Models.ActionType.TogglePowerPlan:
                    success = await _optimizationService.SetPowerPlanAsync(_action.Command);
                    break;

                case CEBEP.URSS.Store.Core.Models.ActionType.RunElevatedCommand:
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = _action.Command,
                        Arguments = _action.Arguments,
                        UseShellExecute = true,
                        Verb = "runas"
                    };
                    System.Diagnostics.Process.Start(psi);
                    success = true;
                    break;

                case CEBEP.URSS.Store.Core.Models.ActionType.NetTuning:
                    success = await _optimizationService.ApplyNetTuningAsync(_action.Command);
                    break;

                default:
                    success = false;
                    break;
            }

            if (success)
            {
                _parent.StatusText = $"{_action.Title} executado com sucesso";
                await _dialogService.ShowMessageAsync("Sucesso", $"{_action.Title} concluído");
            }
            else
            {
                _parent.StatusText = $"Falha ao executar {_action.Title}";
                await _dialogService.ShowMessageAsync("Falha", $"Não foi possível executar {_action.Title}");
            }
        }
        catch (Exception ex)
        {
            _parent.Logger.LogError(ex, "Failed to execute {Action}", _action.Title);
            _parent.StatusText = $"Erro: {ex.Message}";
        }
        finally
        {
            IsExecuting = false;
        }
    }
}