using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Tools;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.UI.Services;

namespace CEBEP.URSS.Store.UI.ViewModels;

public partial class ToolsViewModel : ObservableObject
{
    private readonly ILogger<ToolsViewModel> _logger;
    private readonly IToolsService _toolsService;
    private readonly IThemeService _themeService;
    private readonly ILocalizationService _localizationService;
    private readonly IDialogService _dialogService;
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private ObservableCollection<ToolGroupViewModel> _toolGroups = new();

    [ObservableProperty]
    private bool _isBusy = false;

    [ObservableProperty]
    private string _statusText = "Pronto.";

    public ToolsViewModel(
        ILogger<ToolsViewModel> logger,
        IToolsService toolsService,
        IThemeService themeService,
        ILocalizationService localizationService,
        IDialogService dialogService,
        ISettingsService settingsService)
    {
        _logger = logger;
        _toolsService = toolsService;
        _themeService = themeService;
        _localizationService = localizationService;
        _dialogService = dialogService;
        _settingsService = settingsService;

        LoadTools();
    }

    private void LoadTools()
    {
        ToolGroups.Clear();

        // Discos e arquivos
        var disksGroup = new ToolGroupViewModel("Discos e arquivos");
        disksGroup.Tools.Add(new ToolActionViewModel("Mapa do disco", "Visualiza tamanho das pastas em barra", async () => await ShowDiskMapAsync()));
        disksGroup.Tools.Add(new ToolActionViewModel("Organizar Downloads", "Separa arquivos em subpastas por tipo (com desfazer)", async () => await OrganizeDownloadsAsync(false)));
        disksGroup.Tools.Add(new ToolActionViewModel("Desfazer organização", "Restaura arquivos movidos para posições originais", async () => await OrganizeDownloadsAsync(true)));
        ToolGroups.Add(disksGroup);

        // Programas
        var programsGroup = new ToolGroupViewModel("Programas");
        programsGroup.Tools.Add(new ToolActionViewModel("Desinstalar programas", "Lista programas instalados com botão de desinstalar", async () => await ShowUninstallAsync()));
        programsGroup.Tools.Add(new ToolActionViewModel("Inicialização", "Ativa/desativa programas de inicialização do usuário (reversível)", async () => await ShowStartupAsync()));
        programsGroup.Tools.Add(new ToolActionViewModel("Possíveis restos", "Pastas em AppData/LocalAppData sem programa correspondente", async () => await ShowLeftoversAsync()));
        ToolGroups.Add(programsGroup);

        // Atualizar programas
        var updateGroup = new ToolGroupViewModel("Atualizar programas");
        updateGroup.Tools.Add(new ToolActionViewModel("Listar atualizações", "Lista programas com atualizações disponíveis via winget", async () => await ListUpdatesAsync()));
        updateGroup.Tools.Add(new ToolActionViewModel("Atualizar um", "Atualiza um programa específico via winget", async () => await UpdateOneAsync()));
        ToolGroups.Add(updateGroup);

        // Temperaturas
        var tempGroup = new ToolGroupViewModel("Temperaturas");
        tempGroup.Tools.Add(new ToolActionViewModel("Ler temperaturas", "CPU e SSD, quando o hardware informa ao Windows (admin)", async () => await ReadTemperaturesAsync()));
        ToolGroups.Add(tempGroup);

        // Ferramentas diversas
        var miscGroup = new ToolGroupViewModel("Ferramentas");
        miscGroup.Tools.Add(new ToolActionViewModel("Arquivos duplicados", "Encontra arquivos iguais por hash (só mostra, não apaga)", async () => await FindDuplicatesAsync()));
        miscGroup.Tools.Add(new ToolActionViewModel("Arquivos grandes e antigos", ">500 MB, sem modificação há 6 meses (só mostra)", async () => await FindLargeOldFilesAsync()));
        miscGroup.Tools.Add(new ToolActionViewModel("Velocidade do disco", "Teste WinSAT no disco do sistema (admin)", async () => await RunDiskSpeedAsync()));
        miscGroup.Tools.Add(new ToolActionViewModel("Drivers com problema", "Lista dispositivos com erro no Gerenciador de Dispositivos", async () => await ShowFaultyDriversAsync()));
        miscGroup.Tools.Add(new ToolActionViewModel("Instalar programas populares", "Steam, Discord, 7-Zip, VLC, OBS via winget", async () => await InstallPopularAsync()));
        miscGroup.Tools.Add(new ToolActionViewModel("Modo jogo", "Ativa plano Alto Desempenho (reversível)", async () => await SetGameModeAsync(true)));
        miscGroup.Tools.Add(new ToolActionViewModel("Desfazer modo jogo", "Restaura plano de energia anterior", async () => await SetGameModeAsync(false)));
        miscGroup.Tools.Add(new ToolActionViewModel("Ponto de restauração", "Cria ponto de restauração do sistema (admin)", async () => await CreateRestorePointAsync()));
        ToolGroups.Add(miscGroup);

        // Personalização
        var customGroup = new ToolGroupViewModel("Personalização");
        customGroup.Tools.Add(new ToolActionViewModel("Tema de cores", "Troca tema da aplicação", async () => await CycleThemeAsync()));
        customGroup.Tools.Add(new ToolActionViewModel("Idioma", "Português / English / Русский", async () => await CycleLanguageAsync()));
        ToolGroups.Add(customGroup);

        // Sistema
        var systemGroup = new ToolGroupViewModel("Sistema");
        systemGroup.Tools.Add(new ToolActionViewModel("Atualizar o app", "Verifica e instala atualização assinada do GitHub", async () => await CheckAppUpdateAsync()));
        systemGroup.Tools.Add(new ToolActionViewModel("Assistente inicial", "Primeiros passos e lembrete de limpeza semanal", async () => await ShowWizardAsync()));
        ToolGroups.Add(systemGroup);
    }

    // Implementações das ações
    private async Task ShowDiskMapAsync()
    {
        // Folder picker + disk map
        StatusText = "Selecione uma pasta para analisar";
    }

    private async Task OrganizeDownloadsAsync(bool undo)
    {
        IsBusy = true;
        StatusText = undo ? "Desfazendo organização..." : "Organizando Downloads...";

        try
        {
            var count = await _toolsService.OrganizeDownloadsAsync(undo);
            StatusText = $"Organização {(undo ? "desfeita" : "concluída")}: {count} arquivo(s) movidos";
            await _dialogService.ShowMessageAsync("Sucesso", StatusText);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to organize downloads");
            StatusText = $"Erro: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ShowUninstallAsync()
    {
        StatusText = "Carregando programas...";
        var programs = await _toolsService.GetInstalledProgramsAsync();
        // Mostrar em dialog ou nova página
        await _dialogService.ShowMessageAsync("Programas", $"{programs.Count} programas encontrados");
    }

    private async Task ShowStartupAsync()
    {
        var items = await _toolsService.GetStartupItemsAsync();
        await _dialogService.ShowMessageAsync("Inicialização", $"{items.Count} itens na inicialização");
    }

    private async Task ShowLeftoversAsync()
    {
        var leftovers = await _toolsService.FindLeftoversAsync();
        await _dialogService.ShowMessageAsync("Restos", $"{leftovers.Count} possíveis pastas órfãs encontradas");
    }

    private async Task ListUpdatesAsync()
    {
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/k winget upgrade",
            UseShellExecute = true
        };
        System.Diagnostics.Process.Start(psi);
    }

    private async Task UpdateOneAsync()
    {
        var id = await _dialogService.ShowInputAsync("Atualizar programa", "ID do programa (ex: VideoLAN.VLC):");
        if (!string.IsNullOrEmpty(id))
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/k winget upgrade --id {id} -e",
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
        }
    }

    private async Task ReadTemperaturesAsync()
    {
        await _toolsService.GetTemperaturesAsync(); // Abre janela PowerShell
        StatusText = "Temperaturas abertas";
    }

    private async Task FindDuplicatesAsync()
    {
        StatusText = "Selecione uma pasta para buscar duplicados";
        // Folder picker + find duplicates
    }

    private async Task FindLargeOldFilesAsync()
    {
        StatusText = "Selecione uma pasta para buscar arquivos grandes";
        // Folder picker + find large old files
    }

    private async Task RunDiskSpeedAsync()
    {
        await _toolsService.RunDiskSpeedTestAsync();
        StatusText = "Teste de velocidade iniciado";
    }

    private async Task ShowFaultyDriversAsync()
    {
        var drivers = await _toolsService.GetFaultyDriversAsync();
        var msg = drivers.Count > 0 ? string.Join("\n", drivers) : "Nenhum dispositivo com erro";
        await _dialogService.ShowMessageAsync("Drivers com problema", msg);
    }

    private async Task InstallPopularAsync()
    {
        var apps = new[] { "Valve.Steam", "Discord.Discord", "7zip.7zip", "VideoLAN.VLC", "OBSProject.OBSStudio" };
        foreach (var app in apps)
        {
            await _toolsService.InstallWingetPackageAsync(app);
        }
        StatusText = "Programas populares instalados";
    }

    private async Task SetGameModeAsync(bool enable)
    {
        await _toolsService.SetGameModeAsync(enable);
        StatusText = enable ? "Modo jogo ativado" : "Modo jogo desativado";
    }

    private async Task CreateRestorePointAsync()
    {
        var success = await _toolsService.CreateRestorePointAsync();
        StatusText = success ? "Ponto de restauração criado" : "Falha ao criar ponto (requer Proteção do Sistema)";
    }

    private async Task CycleThemeAsync()
    {
        var themes = Enum.GetValues<ThemeName>();
        var currentIndex = Array.IndexOf(themes, _themeService.CurrentTheme);
        var nextIndex = (currentIndex + 1) % themes.Length;
        _themeService.SetTheme(themes[nextIndex]);
        StatusText = $"Tema alterado para {themes[nextIndex]}";
    }

    private async Task CycleLanguageAsync()
    {
        var languages = Enum.GetValues<SupportedLanguage>();
        var currentIndex = Array.IndexOf(languages, _localizationService.CurrentLanguage);
        var nextIndex = (currentIndex + 1) % languages.Length;
        _localizationService.SetLanguage(languages[nextIndex]);
        StatusText = $"Idioma alterado para {languages[nextIndex]}";
    }

    private async Task CheckAppUpdateAsync()
    {
        var result = await _toolsService.CheckForAppUpdateAsync();
        StatusText = result.Message;
        if (result.Success && result.NewBuild.HasValue)
        {
            await _dialogService.ShowConfirmAsync(
                "Atualização disponível",
                $"Versão {result.NewBuild} disponível. Baixar e instalar?",
                "Sim", "Não");
        }
    }

    private async Task ShowWizardAsync()
    {
        await _dialogService.ShowMessageAsync(
            "Bem-vindo à CEBEP!",
            "1. Escolha um tema em Personalização.\n2. Em Jogos, selecione a pasta do jogo.\n3. Clique com botão direito nos cartões para ver detalhes.\n\nDica: Ative o lembrete de limpeza semanal.");
    }
}

public partial class ToolGroupViewModel : ObservableObject
{
    public ToolGroupViewModel(string title)
    {
        Title = title;
    }

    public string Title { get; }
    public ObservableCollection<ToolActionViewModel> Tools { get; } = new();
}

public partial class ToolActionViewModel : ObservableObject
{
    public ToolActionViewModel(string title, string description, Func<Task> action)
    {
        Title = title;
        Description = description;
        Action = action;
    }

    public string Title { get; }
    public string Description { get; }
    public Func<Task> Action { get; }

    [ObservableProperty]
    private bool _isExecuting = false;

    [RelayCommand]
    private async Task ExecuteAsync()
    {
        if (IsExecuting) return;
        IsExecuting = true;
        try
        {
            await Action();
        }
        finally
        {
            IsExecuting = false;
        }
    }
}