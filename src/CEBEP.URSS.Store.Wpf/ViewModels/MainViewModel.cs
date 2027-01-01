using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Core.Services;
using CEBEP.URSS.Store.Core.Infrastructure;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ILogger<MainViewModel> _logger;
    private readonly INavigationService _navigationService;
    private readonly IThemeService _themeService;
    private readonly ILocalizationService _localizationService;
    private readonly ISettingsService _settingsService;
    private readonly IHardwareDetectionService _hardwareService;
    private readonly Dictionary<string, object> _pageViewModels = new(StringComparer.OrdinalIgnoreCase);

    [ObservableProperty]
    private string _currentPage = "home";

    [ObservableProperty]
    private string _currentPageTitle = "Início";

    [ObservableProperty]
    private string _currentPageSubtitle = "Visão geral do sistema e atalhos para as ferramentas CEBEP.";

    [ObservableProperty]
    private ObservableCollection<NavigationItem> _navigationItems = new();

    [ObservableProperty]
    private ObservableCollection<NavigationItem> _filteredNavigationItems = new();

    [ObservableProperty]
    private bool _isSidebarCollapsed = false;

    [ObservableProperty]
    private string _searchQuery = "";

    [ObservableProperty]
    private object? _currentViewModel;

    [ObservableProperty]
    private string _statusText = "Pronto.";

    [ObservableProperty]
    private double _progressValue;

    [ObservableProperty]
    private bool _isBusy;

    public MainViewModel(
        ILogger<MainViewModel> logger,
        INavigationService navigationService,
        IThemeService themeService,
        ILocalizationService localizationService,
        ISettingsService settingsService,
        IHardwareDetectionService hardwareService)
    {
        _logger = logger;
        _navigationService = navigationService;
        _themeService = themeService;
        _localizationService = localizationService;
        _settingsService = settingsService;
        _hardwareService = hardwareService;

        _navigationService.Navigated += OnNavigated;

        InitializeNavigationItems();
        _navigationService.NavigateTo("home");
    }

    private void InitializeNavigationItems()
    {
        NavigationItems = new ObservableCollection<NavigationItem>
        {
            new("home", "Início", "\uE80F", 0),
            new("runtimes", "Runtimes", "\uE896", 1),
            new("essentials", "Essenciais", "\uE71D", 2),
            new("cleanup", "Limpeza", "\uE74D", 3),
            new("debloat", "Faxina CEBEP", "★", 4),
            new("optimize", "Otimização", "\uE713", 4),
            new("monitor", "Monitor", "\uE9D9", 5),
            new("games", "Jogos", "\uE7FC", 6),
            new("tools", "Ferramentas", "\uE90F", 7),
        };

        // A lista filtrada é a fonte do ItemsControl da barra lateral.
        // Preenche-a também no arranque, quando SearchQuery ainda está vazia.
        FilteredNavigationItems = new ObservableCollection<NavigationItem>(NavigationItems);
    }

    private void OnNavigated(string pageKey)
    {
        CurrentPage = pageKey;
        (CurrentPageTitle, CurrentPageSubtitle) = pageKey switch
        {
            "home" => ("Início", "Visão geral do sistema e atalhos para as ferramentas CEBEP."),
            "runtimes" => ("Runtimes", "Instale, repare e gerencie componentes gráficos por jogo."),
            "essentials" => ("Essenciais", "Componentes e aplicativos importantes para o Windows."),
            "cleanup" => ("Limpeza", "Libere espaço com uma limpeza controlada e reversível."),
            "debloat" => ("Faxina CEBEP", "Privacidade, interface e recursos do Windows sob seu controle."),
            "optimize" => ("Otimização", "Ajustes de sistema, rede, energia e armazenamento."),
            "monitor" => ("Monitor", "Acompanhe o hardware e os recursos do computador."),
            "games" => ("Jogos", "Gerencie seus jogos, perfis e componentes."),
            "tools" => ("Ferramentas", "Utilitários avançados para manutenção do computador."),
            _ => ("CEBEP", "URSS Store")
        };
        CurrentViewModel = CreateViewModel(pageKey);

        foreach (var item in NavigationItems)
            item.IsSelected = item.Key == pageKey;
    }

    private object? CreateViewModel(string pageKey)
    {
        // Page ViewModels são mantidos vivos para evitar recarregar WMI,
        // reconstruir coleções e refazer inicializações em cada navegação.
        if (_pageViewModels.TryGetValue(pageKey, out var cached))
            return cached;

        object? viewModel = pageKey switch
        {
            "home" => App.Services?.GetService<HomeViewModel>(),
            "runtimes" => App.Services?.GetService<RuntimesViewModel>(),
            "essentials" => App.Services?.GetService<EssentialsViewModel>(),
            "cleanup" => App.Services?.GetService<CleanupViewModel>(),
            "debloat" => App.Services?.GetService<DebloatViewModel>(),
            "optimize" => App.Services?.GetService<OptimizeViewModel>(),
            "monitor" => App.Services?.GetService<MonitorViewModel>(),
            "games" => App.Services?.GetService<GamesViewModel>(),
            "tools" => App.Services?.GetService<ToolsViewModel>(),
            _ => null
        };

        if (viewModel is not null)
            _pageViewModels[pageKey] = viewModel;

        return viewModel;
    }

    [RelayCommand]
    private void Navigate(string pageKey)
    {
        _navigationService.NavigateTo(pageKey);
    }

    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarCollapsed = !IsSidebarCollapsed;
    }

    [RelayCommand]
    private void ChangeTheme()
    {
        var themes = Enum.GetValues<ThemeName>();
        var currentIndex = Array.IndexOf(themes, _themeService.CurrentTheme);
        var nextIndex = (currentIndex + 1) % themes.Length;
        _themeService.SetTheme(themes[nextIndex]);
    }

    [RelayCommand]
    private void ChangeLanguage()
    {
        var languages = Enum.GetValues<SupportedLanguage>();
        var currentIndex = Array.IndexOf(languages, _localizationService.CurrentLanguage);
        var nextIndex = (currentIndex + 1) % languages.Length;
        _localizationService.SetLanguage(languages[nextIndex]);
    }

    partial void OnSearchQueryChanged(string value)
    {
        var query = value?.Trim() ?? string.Empty;
        var matches = NavigationItems.Where(item =>
            string.IsNullOrWhiteSpace(query) ||
            item.Label.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            item.Key.Contains(query, StringComparison.OrdinalIgnoreCase));

        FilteredNavigationItems = new ObservableCollection<NavigationItem>(matches);
        _logger.LogDebug("Navigation filter: {Query} ({Count} sections)", query, FilteredNavigationItems.Count);
    }

    public string Tr(string key) => _localizationService.Translate(key);
}

public partial class NavigationItem : ObservableObject
{
    public NavigationItem(string key, string label, string icon, int order)
    {
        Key = key;
        Label = label;
        Icon = icon;
        Order = order;
    }

    public string Key { get; }
    public string Label { get; }
    public string Icon { get; }
    public int Order { get; }

    [ObservableProperty]
    private bool _isSelected = false;
}