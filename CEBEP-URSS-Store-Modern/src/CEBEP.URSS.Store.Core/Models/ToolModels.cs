using System;

namespace CEBEP.URSS.Store.Core.Models;

public enum ToolKind
{
    DiskMap,
    OrganizeDownloads,
    UninstallPrograms,
    StartupManager,
    Leftovers,
    DuplicateFinder,
    LargeOldFiles,
    GameMode,
    DiskSpeedTest,
    FaultyDrivers,
    InstallPrograms,
    UpdatePrograms,
    Temperatures,
    RestorePoint,
    ThemeManager,
    LanguageManager,
    AppUpdater,
    Wizard
}

public record ToolAction(
    string Id,
    ToolKind Kind,
    string Title,
    string Description,
    string Category,
    bool RequiresAdmin,
    ActionType Type,
    string Command,
    string Arguments,
    string[]? Options = null
);

public static class ToolCatalog
{
    public static System.Collections.Generic.IReadOnlyList<ToolAction> All => new System.Collections.Generic.List<ToolAction>
    {
        new("diskmap", ToolKind.DiskMap, "Mapa do Disco", "Visualiza tamanho das pastas em barra", "Discos e Arquivos", false, ActionType.RunCommand, "", ""),
        new("organize_downloads", ToolKind.OrganizeDownloads, "Organizar Downloads", "Separa arquivos em subpastas por tipo (com desfazer)", "Discos e Arquivos", false, ActionType.RunCommand, "", ""),
        new("organize_downloads_undo", ToolKind.OrganizeDownloads, "Desfazer Organização", "Restaura arquivos movidos para posições originais", "Discos e Arquivos", false, ActionType.RunCommand, "", ""),
        new("uninstall", ToolKind.UninstallPrograms, "Desinstalar Programas", "Lista programas instalados com botão de desinstalar", "Programas", false, ActionType.RunCommand, "", ""),
        new("startup", ToolKind.StartupManager, "Inicialização", "Ativa/desativa programas de inicialização do usuário (reversível)", "Programas", false, ActionType.RunCommand, "", ""),
        new("leftovers", ToolKind.Leftovers, "Possíveis Restos", "Pastas em AppData/LocalAppData sem programa correspondente", "Programas", false, ActionType.RunCommand, "", ""),
        new("duplicates", ToolKind.DuplicateFinder, "Arquivos Duplicados", "Encontra arquivos iguais por hash (só mostra, não apaga)", "Ferramentas", false, ActionType.RunCommand, "", ""),
        new("large_old", ToolKind.LargeOldFiles, "Arquivos Grandes e Antigos", "Arquivos >500 MB sem modificação há 6 meses (só mostra)", "Ferramentas", false, ActionType.RunCommand, "", ""),
        new("gamemode", ToolKind.GameMode, "Modo Jogo", "Ativa plano Alto Desempenho (reversível, salva anterior)", "Ferramentas", false, ActionType.RunCommand, "", ""),
        new("gamemode_undo", ToolKind.GameMode, "Desfazer Modo Jogo", "Restaura plano de energia anterior", "Ferramentas", false, ActionType.RunCommand, "", ""),
        new("diskspeed", ToolKind.DiskSpeedTest, "Velocidade do Disco", "Teste WinSAT no disco do sistema (admin)", "Ferramentas", true, ActionType.RunElevatedCommand, "cmd.exe", "/k winsat disk -drive C:"),
        new("faulty_drivers", ToolKind.FaultyDrivers, "Drivers com Problema", "Lista dispositivos com erro no Gerenciador de Dispositivos", "Ferramentas", false, ActionType.RunCommand, "", ""),
        new("install_programs", ToolKind.InstallPrograms, "Instalar Programas", "Instala apps populares via winget", "Ferramentas", false, ActionType.RunCommand, "", ""),
        new("update_programs", ToolKind.UpdatePrograms, "Atualizar Programas", "Lista e atualiza programas via winget", "Ferramentas", false, ActionType.RunCommand, "", ""),
        new("temperatures", ToolKind.Temperatures, "Temperaturas", "Lê temperatura de CPU/SSD via WMI (admin)", "Ferramentas", true, ActionType.RunElevatedCommand, "powershell.exe", "-NoExit -Command \"Get-PhysicalDisk | ForEach-Object { $_.FriendlyName; ($_ | Get-StorageReliabilityCounter).Temperature }; Get-CimInstance -Namespace root/wmi MSAcpi_ThermalZoneTemperature | ForEach-Object { 'Zona térmica: ' + ($_.CurrentTemperature / 10 - 273.15) }\""),
        new("restore_point", ToolKind.RestorePoint, "Ponto de Restauração", "Cria ponto de restauração do sistema (admin, requer Proteção do Sistema)", "Ferramentas", true, ActionType.RunElevatedCommand, "powershell.exe", "-NoProfile -Command \"try { Checkpoint-Computer -Description 'CEBEP' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop -WarningAction Stop } catch { $_; pause; exit 1 }\""),
        new("theme", ToolKind.ThemeManager, "Tema de Cores", "Troca tema da aplicação (Vermelho, Preto, Clássico, Neon Sunset)", "Personalização", false, ActionType.RunCommand, "", ""),
        new("language", ToolKind.LanguageManager, "Idioma", "Português / English / Русский", "Personalização", false, ActionType.RunCommand, "", ""),
        new("app_update", ToolKind.AppUpdater, "Atualizar o App", "Verifica e instala atualização assinada do GitHub", "Sistema", false, ActionType.RunCommand, "", ""),
        new("wizard", ToolKind.Wizard, "Assistente Inicial", "Primeiros passos e lembrete de limpeza semanal", "Ajuda", false, ActionType.RunCommand, "", "")
    };
}