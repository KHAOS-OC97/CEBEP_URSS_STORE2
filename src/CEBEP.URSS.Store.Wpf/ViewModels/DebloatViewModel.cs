using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Debloat;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.ViewModels;

public partial class DebloatViewModel : ObservableObject
{
    private readonly ILogger<DebloatViewModel> _logger;
    private readonly IDebloatService _debloatService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private ObservableCollection<DebloatCategoryViewModel> _categories = new();

    [ObservableProperty]
    private string _searchQuery = "";

    [ObservableProperty]
    private string _selectedCategory = "Tudo";

    [ObservableProperty]
    private bool _createRestorePoint = true;

    [ObservableProperty]
    private int _selectedCount = 0;

    [ObservableProperty]
    private bool _isApplying = false;

    [ObservableProperty]
    private string _statusText = "Pronto.";

    public string SelectedCountText => $"{SelectedCount} ajuste(s) selecionado(s)";

    public bool HasOldFaxina => System.IO.File.Exists(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CEBEP", "URSS Store", "faxina_backup.json"));

    public ICommand SelectPrivacyCommand { get; }
    public ICommand SelectNoAICommand { get; }
    public ICommand ClearSelectionCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand UndoLastCommand { get; }
    public ICommand UndoOldFaxinaCommand { get; }

    public DebloatViewModel(
        ILogger<DebloatViewModel> logger,
        IDebloatService debloatService,
        IDialogService dialogService)
    {
        _logger = logger;
        _debloatService = debloatService;
        _dialogService = dialogService;

        SelectPrivacyCommand = new RelayCommand(SelectPrivacy);
        SelectNoAICommand = new RelayCommand(SelectNoAI);
        ClearSelectionCommand = new RelayCommand(ClearSelection);
        ApplyCommand = new AsyncRelayCommand(ApplyAsync);
        UndoLastCommand = new AsyncRelayCommand(UndoLastAsync);
        UndoOldFaxinaCommand = new AsyncRelayCommand(UndoOldFaxinaAsync);

        LoadItems();
    }

    private async void LoadItems()
    {
        try
        {
            var items = await Task.Run(() => _debloatService.GetItemsAsync());
            var grouped = items.GroupBy(i => i.Category).OrderBy(g => g.Key);

            Categories.Clear();
            foreach (var group in grouped)
            {
                Categories.Add(new DebloatCategoryViewModel(group.Key, group.ToList(), this));
            }

            SelectedCategory = "Tudo";
            ApplyFilters();
            UpdateSelectedCount();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load Faxina CEBEP items");
            StatusText = $"Erro ao carregar a Faxina CEBEP: {ex.Message}";
        }
    }

    partial void OnSearchQueryChanged(string value) => ApplyFilters();

    partial void OnSelectedCategoryChanged(string value) => ApplyFilters();

    partial void OnSelectedCountChanged(int value) => OnPropertyChanged(nameof(SelectedCountText));

    private void ApplyFilters()
    {
        foreach (var category in Categories)
        {
            category.ApplyFilter(SearchQuery, SelectedCategory);
        }
    }

    public void UpdateSelectedCount()
    {
        SelectedCount = Categories.Sum(c => c.Items.Count(i => i.IsSelected));
    }

    private void SelectPrivacy()
    {
        foreach (var cat in Categories)
        {
            foreach (var item in cat.Items)
            {
                if (item.Item.Category == "Privacidade e Anúncios")
                    item.IsSelected = true;
            }
        }
        UpdateSelectedCount();
    }

    private void SelectNoAI()
    {
        foreach (var cat in Categories)
        {
            foreach (var item in cat.Items)
            {
                if (item.Item.Category == "IA")
                    item.IsSelected = true;
            }
        }
        UpdateSelectedCount();
    }

    private void ClearSelection()
    {
        foreach (var cat in Categories)
        {
            foreach (var item in cat.Items)
            {
                item.IsSelected = false;
            }
        }
        UpdateSelectedCount();
    }

    private async Task ApplyAsync()
    {
        if (IsApplying) return;

        var selectedItems = Categories.SelectMany(c => c.Items.Where(i => i.IsSelected)).Select(i => i.Item).ToList();
        if (selectedItems.Count == 0) return;

        var confirm = await _dialogService.ShowConfirmAsync(
            "Aplicar faxina",
            $"{selectedItems.Count} item(ns) selecionado(s). Ajustes podem ser desfeitos; apps removidos só voltam pela Microsoft Store.\n\nContinuar?",
            "Aplicar", "Cancelar");

        if (!confirm) return;

        IsApplying = true;
        StatusText = "Aplicando faxina...";

        try
        {
            var result = await Task.Run(() => _debloatService.ApplyAsync(selectedItems, CreateRestorePoint));

            StatusText = result.Message;
            await _dialogService.ShowMessageAsync(result.Success ? "Sucesso" : "Aviso", result.Message);

            if (result.Success)
            {
                ClearSelection();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to apply debloat");
            StatusText = $"Erro: {ex.Message}";
        }
        finally
        {
            IsApplying = false;
        }
    }

    private async Task UndoLastAsync()
    {
        var confirm = await _dialogService.ShowConfirmAsync(
            "Desfazer última faxina",
            "Desfazer os ajustes da última faxina?",
            "Desfazer", "Cancelar");

        if (!confirm) return;

        try
        {
            var result = await Task.Run(() => _debloatService.UndoLastAsync());
            StatusText = result.Message;
            await _dialogService.ShowMessageAsync(result.Success ? "Sucesso" : "Erro", result.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to undo last debloat");
            StatusText = $"Erro: {ex.Message}";
        }
    }

    private async Task UndoOldFaxinaAsync()
    {
        var confirm = await _dialogService.ShowConfirmAsync(
            "Desfazer faxina antiga",
            "Desfazer os ajustes da faxina antiga (registry)?",
            "Desfazer", "Cancelar");

        if (!confirm) return;

        try
        {
            var result = await Task.Run(() => _debloatService.UndoFaxinaAsync());
            StatusText = result.Message;
            await _dialogService.ShowMessageAsync(result.Success ? "Sucesso" : "Erro", result.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to undo old faxina");
            StatusText = $"Erro: {ex.Message}";
        }
    }
}

public partial class DebloatCategoryViewModel : ObservableObject
{
    public string CategoryName { get; }
    public ObservableCollection<DebloatItemViewModel> Items { get; } = new();
    private readonly DebloatViewModel _parent;

    public DebloatCategoryViewModel(string categoryName, System.Collections.Generic.List<CEBEP.URSS.Store.Core.Models.FaxinaItem> items, DebloatViewModel parent)
    {
        CategoryName = categoryName;
        _parent = parent;

        foreach (var item in items)
        {
            Items.Add(new DebloatItemViewModel(item, parent));
        }
    }

    [ObservableProperty]
    private bool _isVisible = true;

    public void ApplyFilter(string searchQuery, string selectedCategory)
    {
        var showCategory = selectedCategory == "Tudo" || CategoryName == selectedCategory;

        foreach (var item in Items)
        {
            var matchesSearch = string.IsNullOrWhiteSpace(searchQuery) ||
                               item.Item.Label.Contains(searchQuery, StringComparison.OrdinalIgnoreCase);

            item.IsVisible = showCategory && matchesSearch;
        }

        IsVisible = Items.Any(i => i.IsVisible);
    }
}

public partial class DebloatItemViewModel : ObservableObject
{
    public CEBEP.URSS.Store.Core.Models.FaxinaItem Item { get; }
    private readonly DebloatViewModel _parent;

    public DebloatItemViewModel(CEBEP.URSS.Store.Core.Models.FaxinaItem item, DebloatViewModel parent)
    {
        Item = item;
        _parent = parent;
    }

    public string Label => Item.Label;
    public string Category => Item.Category;
    public bool HasApp => !string.IsNullOrEmpty(Item.AppPackageId);

    [ObservableProperty]
    private bool _isSelected = false;

    [ObservableProperty]
    private bool _isVisible = true;

    partial void OnIsSelectedChanged(bool value)
    {
        _parent.UpdateSelectedCount();
    }
}