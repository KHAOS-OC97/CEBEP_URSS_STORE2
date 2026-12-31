using System;

namespace CEBEP.URSS.Store.Core.Models;

public enum OptimizeCategory
{
    System,
    Internet,
    Power,
    Disk
}

public record OptimizeAction(
    string Id,
    OptimizeCategory Category,
    string Title,
    string Description,
    string SettingsUri,
    bool RequiresAdmin,
    ActionType Type,
    string Command,
    string Arguments
);

public enum ActionType
{
    OpenSettings,
    RunCommand,
    RunElevatedCommand,
    TogglePowerPlan,
    NetTuning
}

public static class OptimizeCatalog
{
    public static System.Collections.Generic.IReadOnlyList<OptimizeAction> All => new System.Collections.Generic.List<OptimizeAction>
    {
        // System
        new("gamemode", OptimizeCategory.System, "Modo de Jogo", "Ativa/desativa o modo de jogo do Windows", "ms-settings:gaming-gamemode", false, ActionType.OpenSettings, "", ""),
        new("graphics", OptimizeCategory.System, "Gráficos", "Configurações de desempenho gráfico por app", "ms-settings:display-advancedgraphics", false, ActionType.OpenSettings, "", ""),
        new("startup", OptimizeCategory.System, "Apps de Inicialização", "Gerencia quais apps iniciam com o Windows", "ms-settings:startupapps", false, ActionType.OpenSettings, "", ""),
        new("windowsupdate", OptimizeCategory.System, "Windows Update", "Configurações de atualização do Windows", "ms-settings:windowsupdate", false, ActionType.OpenSettings, "", ""),

        // Internet
        new("nettuning", OptimizeCategory.Internet, "Otimizar Rede a Cabo", "Desativa LSO v2, Ethernet Verde, Gigabit Lite, economia de energia e fixa maior velocidade Full Duplex. Reduz latência; a internet cai por alguns segundos.", "", true, ActionType.NetTuning, "apply", ""),
        new("nettuning_undo", OptimizeCategory.Internet, "Restaurar Rede", "Restaura configurações originais da placa de rede", "", true, ActionType.NetTuning, "undo", ""),

        // Power
        new("power_high", OptimizeCategory.Power, "Alto Desempenho", "Ativa plano de alto desempenho (aumenta consumo e calor)", "", false, ActionType.TogglePowerPlan, "SCHEME_MIN", ""),
        new("power_balanced", OptimizeCategory.Power, "Equilibrado", "Restaura plano equilibrado padrão", "", false, ActionType.TogglePowerPlan, "SCHEME_BALANCED", ""),
        new("power_settings", OptimizeCategory.Power, "Energia e Suspensão", "Configurações de energia do Windows", "ms-settings:powersleep", false, ActionType.OpenSettings, "", ""),

        // Disk
        new("storage", OptimizeCategory.Disk, "Armazenamento", "Sensor de armazenamento e limpeza", "ms-settings:storagesense", false, ActionType.OpenSettings, "", ""),
        new("sfc", OptimizeCategory.Disk, "Verificação SFC", "Verifica integridade dos arquivos do sistema", "", true, ActionType.RunElevatedCommand, "cmd.exe", "/k sfc /scannow"),
        new("dism", OptimizeCategory.Disk, "Reparo DISM", "Repara a imagem do Windows", "", true, ActionType.RunElevatedCommand, "cmd.exe", "/k DISM /Online /Cleanup-Image /RestoreHealth"),
        new("defrag", OptimizeCategory.Disk, "Otimizar Unidades", "TRIM em SSD e desfragmentação quando aplicável", "", true, ActionType.RunElevatedCommand, "defrag.exe", "/C /O /U /V"),
        new("winsat", OptimizeCategory.Disk, "Teste de Velocidade do Disco", "Executa WinSAT no disco do sistema", "", true, ActionType.RunElevatedCommand, "cmd.exe", "/k winsat disk -drive C:")
    };
}