using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Core.Infrastructure;

namespace CEBEP.URSS.Store.Wpf.Services;

public interface ILocalizationService
{
    event Action<SupportedLanguage>? LanguageChanged;
    SupportedLanguage CurrentLanguage { get; }
    void SetLanguage(SupportedLanguage language);
    void Initialize();
    string Translate(string key);
}

public sealed class LocalizationService : ILocalizationService
{
    private readonly ILogger<LocalizationService> _logger;
    private readonly ISettingsService _settingsService;
    private SupportedLanguage _currentLanguage = SupportedLanguage.Portuguese;
    private Dictionary<string, Dictionary<SupportedLanguage, string>> _translations = new();

    public event Action<SupportedLanguage>? LanguageChanged;

    public SupportedLanguage CurrentLanguage => _currentLanguage;

    public LocalizationService(ILogger<LocalizationService> logger, ISettingsService settingsService)
    {
        _logger = logger;
        _settingsService = settingsService;
    }

    public void Initialize()
    {
        _currentLanguage = _settingsService.CurrentLanguage;
        LoadTranslations();
    }

    public void SetLanguage(SupportedLanguage language)
    {
        if (_currentLanguage == language) return;

        _currentLanguage = language;
        _settingsService.CurrentLanguage = language;
        _settingsService.SaveAsync().ConfigureAwait(false);

        LanguageChanged?.Invoke(language);
    }

    public string Translate(string key)
    {
        if (_translations.TryGetValue(key, out var langDict))
        {
            if (langDict.TryGetValue(_currentLanguage, out var translation))
                return translation;
        }
        return key;
    }

    private void LoadTranslations()
    {
        try
        {
            var assembly = typeof(LocalizationService).Assembly;
            var resourceName = "CEBEP.URSS.Store.Wpf.Data.translations.json";

            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream != null)
            {
                using var reader = new StreamReader(stream);
                var json = reader.ReadToEnd();
                var doc = JsonDocument.Parse(json);

                foreach (var item in doc.RootElement.GetProperty("translations").EnumerateArray())
                {
                    var key = item.GetProperty("key").GetString()!;
                    var translations = new Dictionary<SupportedLanguage, string>
                    {
                        [SupportedLanguage.Portuguese] = item.GetProperty("pt").GetString() ?? key,
                        [SupportedLanguage.English] = item.GetProperty("en").GetString() ?? key,
                        [SupportedLanguage.Russian] = item.GetProperty("ru").GetString() ?? key
                    };
                    _translations[key] = translations;
                }
            }
            else
            {
                LoadEmbeddedCatalog();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load translations from file, using embedded catalog");
            LoadEmbeddedCatalog();
        }
    }

    private void LoadEmbeddedCatalog()
    {
        _translations = new Dictionary<string, Dictionary<SupportedLanguage, string>>
        {
            ["Home"] = new() { [SupportedLanguage.Portuguese] = "Início", [SupportedLanguage.English] = "Home", [SupportedLanguage.Russian] = "Главная" },
            ["Runtimes"] = new() { [SupportedLanguage.Portuguese] = "Runtimes", [SupportedLanguage.English] = "Runtimes", [SupportedLanguage.Russian] = "Компоненты" },
            ["Essentials"] = new() { [SupportedLanguage.Portuguese] = "Essenciais", [SupportedLanguage.English] = "Essentials", [SupportedLanguage.Russian] = "Основное" },
            ["Cleanup"] = new() { [SupportedLanguage.Portuguese] = "Limpeza", [SupportedLanguage.English] = "Cleanup", [SupportedLanguage.Russian] = "Очистка" },
            ["Optimize"] = new() { [SupportedLanguage.Portuguese] = "Otimização", [SupportedLanguage.English] = "Optimize", [SupportedLanguage.Russian] = "Оптимизация" },
            ["Monitor"] = new() { [SupportedLanguage.Portuguese] = "Monitor", [SupportedLanguage.English] = "Monitor", [SupportedLanguage.Russian] = "Монитор" },
            ["Games"] = new() { [SupportedLanguage.Portuguese] = "Jogos", [SupportedLanguage.English] = "Games", [SupportedLanguage.Russian] = "Игры" },
            ["Tools"] = new() { [SupportedLanguage.Portuguese] = "Ferramentas", [SupportedLanguage.English] = "Tools", [SupportedLanguage.Russian] = "Инструменты" },
            ["Search"] = new() { [SupportedLanguage.Portuguese] = "Buscar", [SupportedLanguage.English] = "Search", [SupportedLanguage.Russian] = "Поиск" },
            ["WhatToDo"] = new() { [SupportedLanguage.Portuguese] = "O que você quer fazer agora?", [SupportedLanguage.English] = "What do you want to do?", [SupportedLanguage.Russian] = "Что вы хотите сделать?" },
            ["InstallRuntimes"] = new() { [SupportedLanguage.Portuguese] = "Instalar runtimes", [SupportedLanguage.English] = "Install runtimes", [SupportedLanguage.Russian] = "Установить компоненты" },
            ["CleanPC"] = new() { [SupportedLanguage.Portuguese] = "Limpar o PC", [SupportedLanguage.English] = "Clean the PC", [SupportedLanguage.Russian] = "Очистить ПК" },
            ["OptimizeWindows"] = new() { [SupportedLanguage.Portuguese] = "Otimizar o Windows", [SupportedLanguage.English] = "Optimize Windows", [SupportedLanguage.Russian] = "Оптимизировать Windows" },
            ["CPUUsage"] = new() { [SupportedLanguage.Portuguese] = "Processador em uso", [SupportedLanguage.English] = "CPU usage", [SupportedLanguage.Russian] = "Загрузка ЦП" },
            ["MemoryUsage"] = new() { [SupportedLanguage.Portuguese] = "Memória em uso", [SupportedLanguage.English] = "Memory usage", [SupportedLanguage.Russian] = "Память" },
            ["SystemDisk"] = new() { [SupportedLanguage.Portuguese] = "Disco do sistema", [SupportedLanguage.English] = "System disk", [SupportedLanguage.Russian] = "Системный диск" },
            ["Drives"] = new() { [SupportedLanguage.Portuguese] = "Discos do PC", [SupportedLanguage.English] = "Drives", [SupportedLanguage.Russian] = "Диски" },
            ["GraphicsCards"] = new() { [SupportedLanguage.Portuguese] = "Placas de vídeo", [SupportedLanguage.English] = "Graphics cards", [SupportedLanguage.Russian] = "Видеокарты" },
            ["OpenDrive"] = new() { [SupportedLanguage.Portuguese] = "Abrir disco", [SupportedLanguage.English] = "Open drive", [SupportedLanguage.Russian] = "Открыть диск" },
            ["PickGameFolder"] = new() { [SupportedLanguage.Portuguese] = "1. Escolha a pasta do jogo.  2. Instale só o que ele pedir.", [SupportedLanguage.English] = "1. Pick the game folder.  2. Install only what it needs.", [SupportedLanguage.Russian] = "1. Выберите папку игры.  2. Установите только нужное." },
            ["ChooseFolder"] = new() { [SupportedLanguage.Portuguese] = "Escolher pasta", [SupportedLanguage.English] = "Choose folder", [SupportedLanguage.Russian] = "Выбрать папку" },
            ["CheckInstalled"] = new() { [SupportedLanguage.Portuguese] = "Verificar instalados", [SupportedLanguage.English] = "Check installed", [SupportedLanguage.Russian] = "Проверить" },
            ["OpenBackups"] = new() { [SupportedLanguage.Portuguese] = "Abrir backups", [SupportedLanguage.English] = "Open backups", [SupportedLanguage.Russian] = "Резервные копии" },
            ["InstallOrRepair"] = new() { [SupportedLanguage.Portuguese] = "Instalar ou reparar", [SupportedLanguage.English] = "Install or repair", [SupportedLanguage.Russian] = "Установить или восстановить" },
            ["All"] = new() { [SupportedLanguage.Portuguese] = "Todos", [SupportedLanguage.English] = "All", [SupportedLanguage.Russian] = "Все" },
            ["Download"] = new() { [SupportedLanguage.Portuguese] = "Baixar", [SupportedLanguage.English] = "Download", [SupportedLanguage.Russian] = "Скачать" },
            ["Open"] = new() { [SupportedLanguage.Portuguese] = "Abrir", [SupportedLanguage.English] = "Open", [SupportedLanguage.Russian] = "Открыть" },
            ["Analyze"] = new() { [SupportedLanguage.Portuguese] = "Analisar", [SupportedLanguage.English] = "Analyze", [SupportedLanguage.Russian] = "Анализ" },
            ["Clean"] = new() { [SupportedLanguage.Portuguese] = "Limpar", [SupportedLanguage.English] = "Clean", [SupportedLanguage.Russian] = "Очистить" },
            ["AnalyzeAll"] = new() { [SupportedLanguage.Portuguese] = "Analisar tudo", [SupportedLanguage.English] = "Analyze all", [SupportedLanguage.Russian] = "Анализировать всё" },
            ["EmptyRecycleBin"] = new() { [SupportedLanguage.Portuguese] = "Esvaziar Lixeira", [SupportedLanguage.English] = "Empty Recycle Bin", [SupportedLanguage.Russian] = "Очистить корзину" },
            ["Enable"] = new() { [SupportedLanguage.Portuguese] = "Ativar", [SupportedLanguage.English] = "Enable", [SupportedLanguage.Russian] = "Включить" },
            ["Undo"] = new() { [SupportedLanguage.Portuguese] = "Desfazer", [SupportedLanguage.English] = "Undo", [SupportedLanguage.Russian] = "Отменить" },
            ["Back"] = new() { [SupportedLanguage.Portuguese] = "Voltar", [SupportedLanguage.English] = "Back", [SupportedLanguage.Russian] = "Назад" },
            ["Close"] = new() { [SupportedLanguage.Portuguese] = "Fechar", [SupportedLanguage.English] = "Close", [SupportedLanguage.Russian] = "Закрыть" },
            ["Restore"] = new() { [SupportedLanguage.Portuguese] = "Restaurar", [SupportedLanguage.English] = "Restore", [SupportedLanguage.Russian] = "Восстановить" },
            ["Check"] = new() { [SupportedLanguage.Portuguese] = "Verificar", [SupportedLanguage.English] = "Check", [SupportedLanguage.Russian] = "Проверить" },
            ["Copy"] = new() { [SupportedLanguage.Portuguese] = "Copiar", [SupportedLanguage.English] = "Copy", [SupportedLanguage.Russian] = "Копировать" },
            ["Export"] = new() { [SupportedLanguage.Portuguese] = "Exportar", [SupportedLanguage.English] = "Export", [SupportedLanguage.Russian] = "Экспорт" },
            ["Refresh"] = new() { [SupportedLanguage.Portuguese] = "Atualizar", [SupportedLanguage.English] = "Refresh", [SupportedLanguage.Russian] = "Обновить" },
            ["TurnOff"] = new() { [SupportedLanguage.Portuguese] = "Desligar", [SupportedLanguage.English] = "Turn off", [SupportedLanguage.Russian] = "Выключить" },
            ["Uninstall"] = new() { [SupportedLanguage.Portuguese] = "Desinstalar", [SupportedLanguage.English] = "Uninstall", [SupportedLanguage.Russian] = "Удалить" },
            ["Startup"] = new() { [SupportedLanguage.Portuguese] = "Inicialização", [SupportedLanguage.English] = "Startup", [SupportedLanguage.Russian] = "Автозагрузка" },
            ["Leftovers"] = new() { [SupportedLanguage.Portuguese] = "Restos", [SupportedLanguage.English] = "Leftovers", [SupportedLanguage.Russian] = "Остатки" },
            ["DiskMap"] = new() { [SupportedLanguage.Portuguese] = "Mapa do disco", [SupportedLanguage.English] = "Disk map", [SupportedLanguage.Russian] = "Карта диска" },
            ["SortDownloads"] = new() { [SupportedLanguage.Portuguese] = "Organizar Downloads", [SupportedLanguage.English] = "Sort Downloads", [SupportedLanguage.Russian] = "Сортировать загрузки" },
            ["List"] = new() { [SupportedLanguage.Portuguese] = "Listar", [SupportedLanguage.English] = "List", [SupportedLanguage.Russian] = "Список" },
            ["UpdateOne"] = new() { [SupportedLanguage.Portuguese] = "Atualizar um", [SupportedLanguage.English] = "Update one", [SupportedLanguage.Russian] = "Обновить одну" },
            ["Read"] = new() { [SupportedLanguage.Portuguese] = "Ler", [SupportedLanguage.English] = "Read", [SupportedLanguage.Russian] = "Считать" },
            ["Test"] = new() { [SupportedLanguage.Portuguese] = "Testar", [SupportedLanguage.English] = "Test", [SupportedLanguage.Russian] = "Тест" },
            ["Graphics"] = new() { [SupportedLanguage.Portuguese] = "Gráficos", [SupportedLanguage.English] = "Graphics", [SupportedLanguage.Russian] = "Графики" },
            ["Hardware"] = new() { [SupportedLanguage.Portuguese] = "Hardware", [SupportedLanguage.English] = "Hardware", [SupportedLanguage.Russian] = "Оборудование" },
            ["System"] = new() { [SupportedLanguage.Portuguese] = "Sistema", [SupportedLanguage.English] = "System", [SupportedLanguage.Russian] = "Система" },
            ["FloatingPanel"] = new() { [SupportedLanguage.Portuguese] = "Painel flutuante", [SupportedLanguage.English] = "Floating panel", [SupportedLanguage.Russian] = "Плавающая панель" },
            ["GameMode"] = new() { [SupportedLanguage.Portuguese] = "Modo jogo", [SupportedLanguage.English] = "Game mode", [SupportedLanguage.Russian] = "Игровой режим" },
            ["DisksAndFiles"] = new() { [SupportedLanguage.Portuguese] = "Discos e arquivos", [SupportedLanguage.English] = "Disks and files", [SupportedLanguage.Russian] = "Диски и файлы" },
            ["Programs"] = new() { [SupportedLanguage.Portuguese] = "Programas", [SupportedLanguage.English] = "Programs", [SupportedLanguage.Russian] = "Программы" },
            ["UpdatePrograms"] = new() { [SupportedLanguage.Portuguese] = "Atualizar programas", [SupportedLanguage.English] = "Update programs", [SupportedLanguage.Russian] = "Обновление программ" },
            ["Temperatures"] = new() { [SupportedLanguage.Portuguese] = "Temperaturas", [SupportedLanguage.English] = "Temperatures", [SupportedLanguage.Russian] = "Температуры" },
            ["DirectRead"] = new() { [SupportedLanguage.Portuguese] = "Leitura direta pelo CEBEP", [SupportedLanguage.English] = "Read directly by CEBEP", [SupportedLanguage.Russian] = "Читается самим CEBEP" },
            ["Wizard"] = new() { [SupportedLanguage.Portuguese] = "Assistente", [SupportedLanguage.English] = "Wizard", [SupportedLanguage.Russian] = "Помощник" },
            ["DuplicateFiles"] = new() { [SupportedLanguage.Portuguese] = "Arquivos duplicados", [SupportedLanguage.English] = "Duplicate files", [SupportedLanguage.Russian] = "Дубликаты файлов" },
            ["ColorTheme"] = new() { [SupportedLanguage.Portuguese] = "Tema de cores", [SupportedLanguage.English] = "Color theme", [SupportedLanguage.Russian] = "Цветовая тема" },
            ["Language"] = new() { [SupportedLanguage.Portuguese] = "Idioma", [SupportedLanguage.English] = "Language", [SupportedLanguage.Russian] = "Язык" },
            ["RestorePoint"] = new() { [SupportedLanguage.Portuguese] = "Ponto de restauração", [SupportedLanguage.English] = "Restore point", [SupportedLanguage.Russian] = "Точка восстановления" },
            ["CreatePoint"] = new() { [SupportedLanguage.Portuguese] = "Criar ponto", [SupportedLanguage.English] = "Create point", [SupportedLanguage.Russian] = "Создать точку" },
            ["History"] = new() { [SupportedLanguage.Portuguese] = "Histórico", [SupportedLanguage.English] = "History", [SupportedLanguage.Russian] = "История" },
            ["LargeOldFiles"] = new() { [SupportedLanguage.Portuguese] = "Arquivos grandes e antigos", [SupportedLanguage.English] = "Large old files", [SupportedLanguage.Russian] = "Большие старые файлы" },
            ["DiskSpeed"] = new() { [SupportedLanguage.Portuguese] = "Velocidade do disco", [SupportedLanguage.English] = "Disk speed", [SupportedLanguage.Russian] = "Скорость диска" },
            ["FaultyDrivers"] = new() { [SupportedLanguage.Portuguese] = "Drivers com problema", [SupportedLanguage.English] = "Faulty drivers", [SupportedLanguage.Russian] = "Проблемные драйверы" },
            ["InstallPrograms"] = new() { [SupportedLanguage.Portuguese] = "Instalar programas", [SupportedLanguage.English] = "Install programs", [SupportedLanguage.Russian] = "Установка программ" },
            ["RestoreOriginalDlls"] = new() { [SupportedLanguage.Portuguese] = "Restaurar DLLs originais", [SupportedLanguage.English] = "Restore original DLLs", [SupportedLanguage.Russian] = "Вернуть исходные DLL" },
            ["NewVersions"] = new() { [SupportedLanguage.Portuguese] = "Versões novas", [SupportedLanguage.English] = "New versions", [SupportedLanguage.Russian] = "Новые версии" },
            ["VideoDrivers"] = new() { [SupportedLanguage.Portuguese] = "Drivers de vídeo", [SupportedLanguage.English] = "Video drivers", [SupportedLanguage.Russian] = "Видеодрайверы" },
            ["UseInRuntimes"] = new() { [SupportedLanguage.Portuguese] = "Usar nos runtimes", [SupportedLanguage.English] = "Use in runtimes", [SupportedLanguage.Russian] = "Использовать" },
            ["ClearShaders"] = new() { [SupportedLanguage.Portuguese] = "Limpar shaders", [SupportedLanguage.English] = "Clear shaders", [SupportedLanguage.Russian] = "Очистить шейдеры" },
            ["Network"] = new() { [SupportedLanguage.Portuguese] = "Rede", [SupportedLanguage.English] = "Network", [SupportedLanguage.Russian] = "Сеть" },
            ["GpuTempLoad"] = new() { [SupportedLanguage.Portuguese] = "Temperatura e uso da GPU", [SupportedLanguage.English] = "GPU temperature and load", [SupportedLanguage.Russian] = "Температура и загрузка GPU" },
            ["TopMemoryUsers"] = new() { [SupportedLanguage.Portuguese] = "Programas que mais usam memória", [SupportedLanguage.English] = "Top memory users", [SupportedLanguage.Russian] = "Больше всего памяти" },
            ["DiskHealth"] = new() { [SupportedLanguage.Portuguese] = "Saúde dos discos", [SupportedLanguage.English] = "Disk health", [SupportedLanguage.Russian] = "Состояние дисков" },
            ["PCSpecs"] = new() { [SupportedLanguage.Portuguese] = "Ficha do PC", [SupportedLanguage.English] = "PC specs", [SupportedLanguage.Russian] = "Характеристики ПК" },
            ["SloganRuntimes"] = new() { [SupportedLanguage.Portuguese] = "MAIS QUADROS, CAMARADA", [SupportedLanguage.English] = "MORE FRAMES, COMRADE", [SupportedLanguage.Russian] = "БОЛЬШЕ КАДРОВ, ТОВАРИЩ" },
            ["SloganEssentials"] = new() { [SupportedLanguage.Portuguese] = "BASE FORTE, PC FORTE", [SupportedLanguage.English] = "STRONG BASE, STRONG PC", [SupportedLanguage.Russian] = "КРЕПКАЯ ОСНОВА — МОЩНЫЙ ПК" },
            ["SloganCleanup"] = new() { [SupportedLanguage.Portuguese] = "ORDEM NO DISCO", [SupportedLanguage.English] = "ORDER ON THE DISK", [SupportedLanguage.Russian] = "ПОРЯДОК НА ДИСКЕ" },
            ["SloganOptimize"] = new() { [SupportedLanguage.Portuguese] = "FORÇA TOTAL", [SupportedLanguage.English] = "FULL POWER", [SupportedLanguage.Russian] = "ПОЛНАЯ МОЩНОСТЬ" },
            ["SloganMonitor"] = new() { [SupportedLanguage.Portuguese] = "VIGILÂNCIA DA MÁQUINA", [SupportedLanguage.English] = "MACHINE WATCH", [SupportedLanguage.Russian] = "НАДЗОР ЗА МАШИНОЙ" },
            ["SloganGames"] = new() { [SupportedLanguage.Portuguese] = "HORA DO JOGO", [SupportedLanguage.English] = "GAME TIME", [SupportedLanguage.Russian] = "ВРЕМЯ ИГРАТЬ" },
            ["SloganTools"] = new() { [SupportedLanguage.Portuguese] = "A OFICINA", [SupportedLanguage.English] = "THE WORKSHOP", [SupportedLanguage.Russian] = "МАСТЕРСКАЯ" },
            ["Ready"] = new() { [SupportedLanguage.Portuguese] = "Pronto.", [SupportedLanguage.English] = "Ready.", [SupportedLanguage.Russian] = "Готово." },
            ["Installing"] = new() { [SupportedLanguage.Portuguese] = "Instalando...", [SupportedLanguage.English] = "Installing...", [SupportedLanguage.Russian] = "Установка..." },
            ["Downloading"] = new() { [SupportedLanguage.Portuguese] = "Baixando...", [SupportedLanguage.English] = "Downloading...", [SupportedLanguage.Russian] = "Скачивание..." },
            ["Verifying"] = new() { [SupportedLanguage.Portuguese] = "Verificando...", [SupportedLanguage.English] = "Verifying...", [SupportedLanguage.Russian] = "Проверка..." },
            ["Extracting"] = new() { [SupportedLanguage.Portuguese] = "Extraindo...", [SupportedLanguage.English] = "Extracting...", [SupportedLanguage.Russian] = "Распаковка..." },
            ["InstallComplete"] = new() { [SupportedLanguage.Portuguese] = "Instalação concluída.", [SupportedLanguage.English] = "Installation complete.", [SupportedLanguage.Russian] = "Установка завершена." },
            ["Error"] = new() { [SupportedLanguage.Portuguese] = "Erro", [SupportedLanguage.English] = "Error", [SupportedLanguage.Russian] = "Ошибка" },
            ["Success"] = new() { [SupportedLanguage.Portuguese] = "Sucesso", [SupportedLanguage.English] = "Success", [SupportedLanguage.Russian] = "Успех" },
            ["Warning"] = new() { [SupportedLanguage.Portuguese] = "Atenção", [SupportedLanguage.English] = "Warning", [SupportedLanguage.Russian] = "Предупреждение" },
            ["Confirm"] = new() { [SupportedLanguage.Portuguese] = "Confirmar", [SupportedLanguage.English] = "Confirm", [SupportedLanguage.Russian] = "Подтвердить" },
            ["Cancel"] = new() { [SupportedLanguage.Portuguese] = "Cancelar", [SupportedLanguage.English] = "Cancel", [SupportedLanguage.Russian] = "Отмена" },
            ["Yes"] = new() { [SupportedLanguage.Portuguese] = "Sim", [SupportedLanguage.English] = "Yes", [SupportedLanguage.Russian] = "Да" },
            ["No"] = new() { [SupportedLanguage.Portuguese] = "Não", [SupportedLanguage.English] = "No", [SupportedLanguage.Russian] = "Нет" },
            ["OK"] = new() { [SupportedLanguage.Portuguese] = "OK", [SupportedLanguage.English] = "OK", [SupportedLanguage.Russian] = "ОК" },
            ["AdminRequired"] = new() { [SupportedLanguage.Portuguese] = "Requer administrador", [SupportedLanguage.English] = "Requires administrator", [SupportedLanguage.Russian] = "Требует администратора" },
            ["NotAvailable"] = new() { [SupportedLanguage.Portuguese] = "Indisponível", [SupportedLanguage.English] = "Not available", [SupportedLanguage.Russian] = "Недоступно" },
            ["AlreadyInstalled"] = new() { [SupportedLanguage.Portuguese] = "Já instalado", [SupportedLanguage.English] = "Already installed", [SupportedLanguage.Russian] = "Уже установлено" },
            ["NotInstalled"] = new() { [SupportedLanguage.Portuguese] = "Não instalado", [SupportedLanguage.English] = "Not installed", [SupportedLanguage.Russian] = "Не установлено" },
            ["Verified"] = new() { [SupportedLanguage.Portuguese] = "Verificado", [SupportedLanguage.English] = "Verified", [SupportedLanguage.Russian] = "Проверено" },
            ["Incomplete"] = new() { [SupportedLanguage.Portuguese] = "Incompleto", [SupportedLanguage.English] = "Incomplete", [SupportedLanguage.Russian] = "Неполный" },
            ["Absent"] = new() { [SupportedLanguage.Portuguese] = "Ausente", [SupportedLanguage.English] = "Absent", [SupportedLanguage.Russian] = "Отсутствует" },
            ["AntiCheatWarning"] = new() { [SupportedLanguage.Portuguese] = "Anti-cheat detectado. Trocar DLLs pode causar banimento. Continuar?", [SupportedLanguage.English] = "Anti-cheat detected. Replacing DLLs may cause ban. Continue?", [SupportedLanguage.Russian] = "Обнаружен античит. Замена DLL может привести к бану. Продолжить?" },
            ["CreateRestorePoint"] = new() { [SupportedLanguage.Portuguese] = "Criar ponto de restauração antes?", [SupportedLanguage.English] = "Create restore point first?", [SupportedLanguage.Russian] = "Создать точку восстановления?" },
            ["RestartRequired"] = new() { [SupportedLanguage.Portuguese] = "Reinicie o PC para aplicar tudo.", [SupportedLanguage.English] = "Restart PC to apply all.", [SupportedLanguage.Russian] = "Перезагрузите ПК, чтобы применить всё." },
            ["BackupCreated"] = new() { [SupportedLanguage.Portuguese] = "Backup criado em", [SupportedLanguage.English] = "Backup created at", [SupportedLanguage.Russian] = "Резервная копия создана в" },
            ["FilesRestored"] = new() { [SupportedLanguage.Portuguese] = "Arquivos restaurados", [SupportedLanguage.English] = "Files restored", [SupportedLanguage.Russian] = "Файлы восстановлены" },
            ["ItemsProcessed"] = new() { [SupportedLanguage.Portuguese] = "itens processados", [SupportedLanguage.English] = "items processed", [SupportedLanguage.Russian] = "элементов обработано" },
            ["AppsRemoved"] = new() { [SupportedLanguage.Portuguese] = "apps removidos", [SupportedLanguage.English] = "apps removed", [SupportedLanguage.Russian] = "приложений удалено" },
            ["CleanupComplete"] = new() { [SupportedLanguage.Portuguese] = "Limpeza concluída", [SupportedLanguage.English] = "Cleanup complete", [SupportedLanguage.Russian] = "Очистка завершена" },
            ["OptimizationApplied"] = new() { [SupportedLanguage.Portuguese] = "Otimização aplicada", [SupportedLanguage.English] = "Optimization applied", [SupportedLanguage.Russian] = "Оптимизация применена" },
            ["ThemeChanged"] = new() { [SupportedLanguage.Portuguese] = "Tema alterado", [SupportedLanguage.English] = "Theme changed", [SupportedLanguage.Russian] = "Тема изменена" },
            ["LanguageChanged"] = new() { [SupportedLanguage.Portuguese] = "Idioma alterado", [SupportedLanguage.English] = "Language changed", [SupportedLanguage.Russian] = "Язык изменен" },
            ["UpdateFound"] = new() { [SupportedLanguage.Portuguese] = "Atualização encontrada", [SupportedLanguage.English] = "Update found", [SupportedLanguage.Russian] = "Найдено обновление" },
            ["UpdateNotFound"] = new() { [SupportedLanguage.Portuguese] = "Nenhuma atualização disponível", [SupportedLanguage.English] = "No updates available", [SupportedLanguage.Russian] = "Обновлений нет" },
            ["UpdateError"] = new() { [SupportedLanguage.Portuguese] = "Erro ao atualizar", [SupportedLanguage.English] = "Update error", [SupportedLanguage.Russian] = "Ошибка обновления" },
            ["CheckingUpdate"] = new() { [SupportedLanguage.Portuguese] = "Verificando atualização...", [SupportedLanguage.English] = "Checking for update...", [SupportedLanguage.Russian] = "Проверка обновлений..." },
            ["DownloadingUpdate"] = new() { [SupportedLanguage.Portuguese] = "Baixando atualização...", [SupportedLanguage.English] = "Downloading update...", [SupportedLanguage.Russian] = "Скачивание обновления..." },
            ["InstallingUpdate"] = new() { [SupportedLanguage.Portuguese] = "Instalando atualização...", [SupportedLanguage.English] = "Installing update...", [SupportedLanguage.Russian] = "Установка обновления..." },
            ["RestartingApp"] = new() { [SupportedLanguage.Portuguese] = "Reiniciando aplicação...", [SupportedLanguage.English] = "Restarting app...", [SupportedLanguage.Russian] = "Перезапуск приложения..." }
        };
    }
}