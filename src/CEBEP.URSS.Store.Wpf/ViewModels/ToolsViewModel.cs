using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Tools;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Core.Infrastructure;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.ViewModels;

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

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1L << 30) return $"{bytes / (double)(1L << 30):N1} GB";
        if (bytes >= 1L << 20) return $"{bytes / (double)(1L << 20):N1} MB";
        if (bytes >= 1L << 10) return $"{bytes / (double)(1L << 10):N1} KB";
        return $"{bytes} B";
    }

    // Implementações das ações
    private async Task ShowDiskMapAsync()
    {
        var picker = new Microsoft.Win32.OpenFolderDialog { Title = "Escolha a pasta para mapear" };
        if (picker.ShowDialog() != true) return;

        IsBusy = true;
        StatusText = "Calculando o tamanho das pastas...";
        try
        {
            var map = await Task.Run(() => _toolsService.GetDiskMapAsync(picker.FolderName));
            var report = map.Count == 0
                ? "Nenhuma subpasta encontrada ou acesso negado."
                : string.Join(Environment.NewLine, map.Take(25).Select(x => $"{x.Key}  —  {FormatBytes(x.Value)}"));
            await _dialogService.ShowMessageAsync("Mapa do disco", $"{picker.FolderName}{Environment.NewLine}{Environment.NewLine}{report}");
            StatusText = $"Mapa concluído: {map.Count} pasta(s) analisadas";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to build disk map");
            StatusText = $"Erro ao mapear disco: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    private async Task OrganizeDownloadsAsync(bool undo)
    {
        IsBusy = true;
        StatusText = undo ? "Desfazendo organização..." : "Organizando Downloads...";

        try
        {
            var count = await Task.Run(() => _toolsService.OrganizeDownloadsAsync(undo));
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
        IsBusy = true;
        StatusText = "Lendo programas instalados...";
        try
        {
            var programs = await Task.Run(() => _toolsService.GetInstalledProgramsAsync());
            if (programs.Count == 0)
            {
                await _dialogService.ShowMessageAsync("Programas instalados", "Nenhum programa compatível foi encontrado.");
                return;
            }

            var listing = string.Join(Environment.NewLine, programs.Take(45).Select(p =>
                $"• {p.Name}  {p.Version}".Trim()));
            await _dialogService.ShowMessageAsync("Programas instalados",
                $"{programs.Count} programa(s) encontrados. A lista abaixo mostra os primeiros 45:{Environment.NewLine}{Environment.NewLine}{listing}");

            var name = await _dialogService.ShowInputAsync("Desinstalar programa",
                "Digite o nome exato de um dos programas listados:");
            if (string.IsNullOrWhiteSpace(name)) return;

            var selected = programs.FirstOrDefault(p => p.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (selected is null || string.IsNullOrWhiteSpace(selected.UninstallString))
            {
                await _dialogService.ShowMessageAsync("Programa não encontrado", "Use o nome exato exibido na lista.");
                return;
            }

            var confirmed = await _dialogService.ShowConfirmAsync("Confirmar desinstalação",
                $"Deseja abrir o desinstalador de {selected.Name}?", "Desinstalar", "Cancelar");
            if (!confirmed) return;

            var started = await Task.Run(() => _toolsService.UninstallProgramAsync(selected.UninstallString));
            StatusText = started ? $"Desinstalador aberto: {selected.Name}" : $"Não foi possível iniciar: {selected.Name}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list/uninstall programs");
            StatusText = $"Erro: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    private async Task ShowStartupAsync()
    {
        IsBusy = true;
        try
        {
            var items = await Task.Run(() => _toolsService.GetStartupItemsAsync());
            if (items.Count == 0)
            {
                await _dialogService.ShowMessageAsync("Inicialização", "Nenhum item de inicialização do usuário foi encontrado.");
                return;
            }

            var report = string.Join(Environment.NewLine, items.Take(60).Select(x =>
                $"{(x.Enabled ? "[ATIVO]" : "[DESATIVADO]")} {x.Name}"));
            await _dialogService.ShowMessageAsync("Inicialização do usuário",
                $"{items.Count} item(ns) encontrados:{Environment.NewLine}{Environment.NewLine}{report}");

            var name = await _dialogService.ShowInputAsync("Gerenciar inicialização",
                "Digite o nome exato de um item da lista para alterar o estado:");
            if (string.IsNullOrWhiteSpace(name)) return;

            var selected = items.FirstOrDefault(x => x.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (selected is null)
            {
                await _dialogService.ShowMessageAsync("Item não encontrado", "Use o nome exato exibido na lista.");
                return;
            }

            var action = await _dialogService.ShowInputAsync("Estado do item",
                "Digite HABILITAR para iniciar com o Windows ou DESABILITAR para impedir a inicialização:");
            var normalized = action?.Trim();
            if (string.Equals(normalized, "HABILITAR", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(normalized, "ENABLE", StringComparison.OrdinalIgnoreCase))
            {
                var changed = await Task.Run(() => _toolsService.ToggleStartupItemAsync(selected.Name, true));
                StatusText = changed ? $"Inicialização habilitada: {selected.Name}" : "Não foi possível habilitar o item.";
            }
            else if (string.Equals(normalized, "DESABILITAR", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(normalized, "DISABLE", StringComparison.OrdinalIgnoreCase))
            {
                var confirmed = await _dialogService.ShowConfirmAsync("Desabilitar inicialização",
                    $"O item {selected.Name} deixará de iniciar automaticamente. Continuar?", "Desabilitar", "Cancelar");
                if (!confirmed) return;
                var changed = await Task.Run(() => _toolsService.ToggleStartupItemAsync(selected.Name, false));
                StatusText = changed ? $"Inicialização desabilitada: {selected.Name}" : "Não foi possível desabilitar o item.";
            }
            else
            {
                StatusText = "Operação cancelada: informe HABILITAR ou DESABILITAR.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to manage startup entries");
            StatusText = $"Erro: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    private async Task ShowLeftoversAsync()
    {
        IsBusy = true;
        StatusText = "Procurando possíveis pastas órfãs...";
        try
        {
            var leftovers = await Task.Run(() => _toolsService.FindLeftoversAsync());
            var report = leftovers.Count == 0 ? "Nenhuma pasta candidata encontrada." :
                string.Join(Environment.NewLine, leftovers.Take(50));
            await _dialogService.ShowMessageAsync("Possíveis restos de aplicativos",
                $"{leftovers.Count} pasta(s) candidata(s). A lista é apenas diagnóstica; nada será apagado automaticamente.{Environment.NewLine}{Environment.NewLine}{report}");
            StatusText = $"{leftovers.Count} possível(is) pasta(s) órfã(s)";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to scan leftovers");
            StatusText = $"Erro: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    private Task ListUpdatesAsync()
    {
        var psi = new ProcessStartInfo
        {
            FileName = "winget.exe",
            Arguments = "upgrade --include-unknown --accept-source-agreements",
            UseShellExecute = true
        };
        Process.Start(psi);
        StatusText = "Lista de atualizações aberta pelo Windows Package Manager";
        return Task.CompletedTask;
    }

    private async Task UpdateOneAsync()
    {
        var id = await _dialogService.ShowInputAsync("Atualizar programa", "ID do programa (ex: VideoLAN.VLC):");
        if (!string.IsNullOrEmpty(id))
        {
            var packageId = id.Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(packageId, @"^[A-Za-z0-9][A-Za-z0-9._-]{1,127}$"))
            {
                await _dialogService.ShowMessageAsync("ID inválido", "Use o ID do pacote exibido pelo winget (letras, números, ponto, hífen e sublinhado).");
                return;
            }

            var psi = new ProcessStartInfo
            {
                FileName = "winget.exe",
                Arguments = $"upgrade --id {packageId} -e --accept-source-agreements",
                UseShellExecute = true
            };
            Process.Start(psi);
        }
    }

    private async Task ReadTemperaturesAsync()
    {
        var temperatures = await Task.Run(() => _toolsService.GetTemperaturesAsync());
        StatusText = "Leitura de temperaturas concluída";
        await _dialogService.ShowMessageAsync("Temperaturas",
            $"CPU: {temperatures.cpu}{Environment.NewLine}GPU: {temperatures.gpu}{Environment.NewLine}Discos: {temperatures.drives}");
    }

    private async Task FindDuplicatesAsync()
    {
        var picker = new Microsoft.Win32.OpenFolderDialog { Title = "Escolha a pasta para procurar arquivos duplicados" };
        if (picker.ShowDialog() != true) return;

        IsBusy = true;
        StatusText = "Comparando arquivos por tamanho e SHA-256...";
        try
        {
            var groups = await Task.Run(() => _toolsService.FindDuplicatesAsync(picker.FolderName));
            var report = groups.Count == 0 ? "Nenhum grupo de duplicados encontrado." :
                string.Join(Environment.NewLine + Environment.NewLine, groups.Take(12).Select(g =>
                    $"{FormatBytes(g.Size)} | {g.Files.Count} cópias{Environment.NewLine}{string.Join(Environment.NewLine, g.Files.Take(4))}"));
            await _dialogService.ShowMessageAsync("Arquivos duplicados",
                $"{groups.Count} grupo(s) encontrados. Nenhum arquivo foi removido.{Environment.NewLine}{Environment.NewLine}{report}");
            StatusText = $"{groups.Count} grupo(s) de duplicados encontrados";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to find duplicate files");
            StatusText = $"Erro: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    private async Task FindLargeOldFilesAsync()
    {
        var picker = new Microsoft.Win32.OpenFolderDialog { Title = "Escolha a pasta para procurar arquivos grandes e antigos" };
        if (picker.ShowDialog() != true) return;

        IsBusy = true;
        StatusText = "Procurando arquivos grandes sem alteração há seis meses...";
        try
        {
            var files = await Task.Run(() => _toolsService.FindLargeOldFilesAsync(picker.FolderName));
            var report = files.Count == 0 ? "Nenhum arquivo atende aos critérios." :
                string.Join(Environment.NewLine, files.Take(30).Select(f =>
                    $"{FormatBytes(f.Size)} | {f.LastWriteTime:g}{Environment.NewLine}{f.Path}"));
            await _dialogService.ShowMessageAsync("Arquivos grandes e antigos",
                $"{files.Count} arquivo(s) encontrados (>500 MB e sem alteração há 180 dias). Nada foi apagado.{Environment.NewLine}{Environment.NewLine}{report}");
            StatusText = $"{files.Count} arquivo(s) candidatos encontrados";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to find large old files");
            StatusText = $"Erro: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    private async Task RunDiskSpeedAsync()
    {
        await _toolsService.RunDiskSpeedTestAsync();
        StatusText = "Teste de velocidade iniciado";
    }

    private async Task ShowFaultyDriversAsync()
    {
        var drivers = await Task.Run(() => _toolsService.GetFaultyDriversAsync());
        var msg = drivers.Count > 0 ? string.Join("\n", drivers) : "Nenhum dispositivo com erro";
        await _dialogService.ShowMessageAsync("Drivers com problema", msg);
    }

    private async Task InstallPopularAsync()
    {
        var apps = new[] { "Valve.Steam", "Discord.Discord", "7zip.7zip", "VideoLAN.VLC", "OBSProject.OBSStudio" };
        var installed = new System.Collections.Generic.List<string>();
        var failed = new System.Collections.Generic.List<string>();
        foreach (var app in apps)
        {
            StatusText = $"Instalando {app}...";
            var success = await Task.Run(() => _toolsService.InstallWingetPackageAsync(app));
            (success ? installed : failed).Add(app);
        }
        StatusText = $"{installed.Count} instalado(s), {failed.Count} com falha";
        if (failed.Count > 0)
            await _dialogService.ShowMessageAsync("Instalação de aplicativos",
                $"Concluídos: {string.Join(", ", installed)}{Environment.NewLine}Falharam: {string.Join(", ", failed)}");
    }

    private async Task SetGameModeAsync(bool enable)
    {
        await _toolsService.SetGameModeAsync(enable);
        StatusText = enable ? "Modo jogo ativado" : "Modo jogo desativado";
    }

    private async Task CreateRestorePointAsync()
    {
        var success = await Task.Run(() => _toolsService.CreateRestorePointAsync());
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