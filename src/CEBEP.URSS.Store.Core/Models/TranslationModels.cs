using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace CEBEP.URSS.Store.Core.Models;

public enum SupportedLanguage
{
    Portuguese,
    English,
    Russian
}

public static class LanguageHelper
{
    public static SupportedLanguage FromCode(string code) => code.ToLowerInvariant() switch
    {
        "pt" => SupportedLanguage.Portuguese,
        "en" => SupportedLanguage.English,
        "ru" => SupportedLanguage.Russian,
        _ => SupportedLanguage.Portuguese
    };

    public static string ToCode(SupportedLanguage lang) => lang switch
    {
        SupportedLanguage.Portuguese => "pt",
        SupportedLanguage.English => "en",
        SupportedLanguage.Russian => "ru",
        _ => "pt"
    };

    public static string DisplayName(SupportedLanguage lang) => lang switch
    {
        SupportedLanguage.Portuguese => "Português",
        SupportedLanguage.English => "English",
        SupportedLanguage.Russian => "Русский",
        _ => "Português"
    };
}

public record TranslationEntry(string Key, string Pt, string En, string Ru);

public static class TranslationCatalog
{
    private static readonly TranslationEntry[] Entries = new TranslationEntry[]
    {
        new("Home", "Início", "Home", "Главная"),
        new("Runtimes", "Runtimes", "Runtimes", "Компоненты"),
        new("Essentials", "Essenciais", "Essentials", "Основное"),
        new("Cleanup", "Limpeza", "Cleanup", "Очистка"),
        new("Optimize", "Otimização", "Optimize", "Оптимизация"),
        new("Monitor", "Monitor", "Monitor", "Монитор"),
        new("Games", "Jogos", "Games", "Игры"),
        new("Tools", "Ferramentas", "Tools", "Инструменты"),
        new("Search", "Buscar", "Search", "Поиск"),
        new("WhatToDo", "O que você quer fazer agora?", "What do you want to do?", "Что вы хотите сделать?"),
        new("InstallRuntimes", "Instalar runtimes", "Install runtimes", "Установить компоненты"),
        new("CleanPC", "Limpar o PC", "Clean the PC", "Очистить ПК"),
        new("OptimizeWindows", "Otimizar o Windows", "Optimize Windows", "Оптимизировать Windows"),
        new("CPUUsage", "Processador em uso", "CPU usage", "Загрузка ЦП"),
        new("MemoryUsage", "Memória em uso", "Memory usage", "Память"),
        new("SystemDisk", "Disco do sistema", "System disk", "Системный диск"),
        new("Drives", "Discos do PC", "Drives", "Диски"),
        new("GraphicsCards", "Placas de vídeo", "Graphics cards", "Видеокарты"),
        new("OpenDrive", "Abrir disco", "Open drive", "Открыть диск"),
        new("PickGameFolder", "1. Escolha a pasta do jogo.  2. Instale só o que ele pedir.", "1. Pick the game folder.  2. Install only what it needs.", "1. Выберите папку игры.  2. Установите только нужное."),
        new("ChooseFolder", "Escolher pasta", "Choose folder", "Выбрать папку"),
        new("CheckInstalled", "Verificar instalados", "Check installed", "Проверить"),
        new("OpenBackups", "Abrir backups", "Open backups", "Резервные копии"),
        new("InstallOrRepair", "Instalar ou reparar", "Install or repair", "Установить или восстановить"),
        new("All", "Todos", "All", "Все"),
        new("Download", "Baixar", "Download", "Скачать"),
        new("Open", "Abrir", "Open", "Открыть"),
        new("Analyze", "Analisar", "Analyze", "Анализ"),
        new("Clean", "Limpar", "Clean", "Очистить"),
        new("AnalyzeAll", "Analisar tudo", "Analyze all", "Анализировать всё"),
        new("EmptyRecycleBin", "Esvaziar Lixeira", "Empty Recycle Bin", "Очистить корзину"),
        new("Enable", "Ativar", "Enable", "Включить"),
        new("Undo", "Desfazer", "Undo", "Отменить"),
        new("Back", "Voltar", "Back", "Назад"),
        new("Close", "Fechar", "Close", "Закрыть"),
        new("Restore", "Restaurar", "Restore", "Восстановить"),
        new("Check", "Verificar", "Check", "Проверить"),
        new("Copy", "Copiar", "Copy", "Копировать"),
        new("Export", "Exportar", "Export", "Экспорт"),
        new("Refresh", "Atualizar", "Refresh", "Обновить"),
        new("TurnOff", "Desligar", "Turn off", "Выключить"),
        new("Uninstall", "Desinstalar", "Uninstall", "Удалить"),
        new("Startup", "Inicialização", "Startup", "Автозагрузка"),
        new("Leftovers", "Restos", "Leftovers", "Остатки"),
        new("DiskMap", "Mapa do disco", "Disk map", "Карта диска"),
        new("SortDownloads", "Organizar Downloads", "Sort Downloads", "Сортировать загрузки"),
        new("List", "Listar", "List", "Список"),
        new("UpdateOne", "Atualizar um", "Update one", "Обновить одну"),
        new("Read", "Ler", "Read", "Считать"),
        new("Test", "Testar", "Test", "Тест"),
        new("Graphics", "Gráficos", "Graphics", "Графики"),
        new("Hardware", "Hardware", "Hardware", "Оборудование"),
        new("System", "Sistema", "System", "Система"),
        new("FloatingPanel", "Painel flutuante", "Floating panel", "Плавающая панель"),
        new("GameMode", "Modo jogo", "Game mode", "Игровой режим"),
        new("DisksAndFiles", "Discos e arquivos", "Disks and files", "Диски и файлы"),
        new("Programs", "Programas", "Programs", "Программы"),
        new("UpdatePrograms", "Atualizar programas", "Update programs", "Обновление программ"),
        new("Temperatures", "Temperaturas", "Temperatures", "Температуры"),
        new("DirectRead", "Leitura direta pelo CEBEP", "Read directly by CEBEP", "Читается самим CEBEP"),
        new("Wizard", "Assistente", "Wizard", "Помощник"),
        new("DuplicateFiles", "Arquivos duplicados", "Duplicate files", "Дубликаты файлов"),
        new("ColorTheme", "Tema de cores", "Color theme", "Цветовая тема"),
        new("Language", "Idioma", "Language", "Язык"),
        new("RestorePoint", "Ponto de restauração", "Restore point", "Точка восстановления"),
        new("CreatePoint", "Criar ponto", "Create point", "Создать точку"),
        new("History", "Histórico", "History", "История"),
        new("LargeOldFiles", "Arquivos grandes e antigos", "Large old files", "Большие старые файлы"),
        new("DiskSpeed", "Velocidade do disco", "Disk speed", "Скорость диска"),
        new("FaultyDrivers", "Drivers com problema", "Faulty drivers", "Проблемные драйверы"),
        new("InstallPrograms", "Instalar programas", "Install programs", "Установка программ"),
        new("RestoreOriginalDlls", "Restaurar DLLs originais", "Restore original DLLs", "Вернуть исходные DLL"),
        new("NewVersions", "Versões novas", "New versions", "Новые версии"),
        new("VideoDrivers", "Drivers de vídeo", "Video drivers", "Видеодрайверы"),
        new("UseInRuntimes", "Usar nos runtimes", "Use in runtimes", "Использовать"),
        new("ClearShaders", "Limpar shaders", "Clear shaders", "Очистить шейдеры"),
        new("Network", "Rede", "Network", "Сеть"),
        new("GpuTempLoad", "Temperatura e uso da GPU", "GPU temperature and load", "Температура и загрузка GPU"),
        new("TopMemoryUsers", "Programas que mais usam memória", "Top memory users", "Больше всего памяти"),
        new("DiskHealth", "Saúde dos discos", "Disk health", "Состояние дисков"),
        new("PCSpecs", "Ficha do PC", "PC specs", "Характеристики ПК"),
        new("SloganRuntimes", "MAIS QUADROS, CAMARADA", "MORE FRAMES, COMRADE", "БОЛЬШЕ КАДРОВ, ТОВАРИЩ"),
        new("SloganEssentials", "BASE FORTE, PC FORTE", "STRONG BASE, STRONG PC", "КРЕПКАЯ ОСНОВА — МОЩНЫЙ ПК"),
        new("SloganCleanup", "ORDEM NO DISCO", "ORDER ON THE DISK", "ПОРЯДОК НА ДИСКЕ"),
        new("SloganOptimize", "FORÇA TOTAL", "FULL POWER", "ПОЛНАЯ МОЩНОСТЬ"),
        new("SloganMonitor", "VIGILÂNCIA DA MÁQUINA", "MACHINE WATCH", "НАДЗОР ЗА МАШИНОЙ"),
        new("SloganGames", "HORA DO JOGO", "GAME TIME", "ВРЕМЯ ИГРАТЬ"),
        new("SloganTools", "A OFICINA", "THE WORKSHOP", "МАСТЕРСКАЯ"),
        new("Ready", "Pronto.", "Ready.", "Готово."),
        new("Installing", "Instalando...", "Installing...", "Установка..."),
        new("Downloading", "Baixando...", "Downloading...", "Скачивание..."),
        new("Verifying", "Verificando...", "Verifying...", "Проверка..."),
        new("Extracting", "Extraindo...", "Extracting...", "Распаковка..."),
        new("InstallComplete", "Instalação concluída.", "Installation complete.", "Установка завершена."),
        new("Error", "Erro", "Error", "Ошибка"),
        new("Success", "Sucesso", "Success", "Успех"),
        new("Warning", "Atenção", "Warning", "Предупреждение"),
        new("Confirm", "Confirmar", "Confirm", "Подтвердить"),
        new("Cancel", "Cancelar", "Cancel", "Отмена"),
        new("Yes", "Sim", "Yes", "Да"),
        new("No", "Não", "No", "Нет"),
        new("OK", "OK", "OK", "ОК"),
        new("AdminRequired", "Requer administrador", "Requires administrator", "Требует администратора"),
        new("NotAvailable", "Indisponível", "Not available", "Недоступно"),
        new("AlreadyInstalled", "Já instalado", "Already installed", "Уже установлено"),
        new("NotInstalled", "Não instalado", "Not installed", "Не установлено"),
        new("Verified", "Verificado", "Verified", "Проверено"),
        new("Incomplete", "Incompleto", "Incomplete", "Неполный"),
        new("Absent", "Ausente", "Absent", "Отсутствует"),
        new("AntiCheatWarning", "Anti-cheat detectado. Trocar DLLs pode causar banimento. Continuar?", "Anti-cheat detected. Replacing DLLs may cause ban. Continue?", "Обнаружен античит. Замена DLL может привести к бану. Продолжить?"),
        new("CreateRestorePoint", "Criar ponto de restauração antes?", "Create restore point first?", "Создать точку восстановления?"),
        new("RestartRequired", "Reinicie o PC para aplicar tudo.", "Restart PC to apply all.", "Перезагрузите ПК, чтобы применить всё."),
        new("BackupCreated", "Backup criado em", "Backup created at", "Резервная копия создана в"),
        new("FilesRestored", "Arquivos restaurados", "Files restored", "Файлы восстановлены"),
        new("ItemsProcessed", "itens processados", "items processed", "элементов обработано"),
        new("AppsRemoved", "apps removidos", "apps removed", "приложений удалено"),
        new("CleanupComplete", "Limpeza concluída", "Cleanup complete", "Очистка завершена"),
        new("OptimizationApplied", "Otimização aplicada", "Optimization applied", "Оптимизация применена"),
        new("ThemeChanged", "Tema alterado", "Theme changed", "Тема изменена"),
        new("LanguageChanged", "Idioma alterado", "Language changed", "Язык изменен"),
        new("UpdateFound", "Atualização encontrada", "Update found", "Найдено обновление"),
        new("UpdateNotFound", "Nenhuma atualização disponível", "No updates available", "Обновлений нет"),
        new("UpdateError", "Erro ao atualizar", "Update error", "Ошибка обновления"),
        new("CheckingUpdate", "Verificando atualização...", "Checking for update...", "Проверка обновлений..."),
        new("DownloadingUpdate", "Baixando atualização...", "Downloading update...", "Скачивание обновления..."),
        new("InstallingUpdate", "Instalando atualização...", "Installing update...", "Установка обновления..."),
        new("RestartingApp", "Reiniciando aplicação...", "Restarting app...", "Перезапуск приложения...")
    };

    public static IReadOnlyDictionary<string, TranslationEntry> ByKey { get; } = Entries.ToImmutableDictionary(e => e.Key);

    public static string Translate(string key, SupportedLanguage lang) => lang switch
    {
        SupportedLanguage.Portuguese => ByKey.TryGetValue(key, out var e) ? e.Pt : key,
        SupportedLanguage.English => ByKey.TryGetValue(key, out var e) ? e.En : key,
        SupportedLanguage.Russian => ByKey.TryGetValue(key, out var e) ? e.Ru : key,
        _ => key
    };
}