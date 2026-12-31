using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.UI.Services;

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
            // Carregar do arquivo JSON embutido
            var assembly = typeof(LocalizationService).Assembly;
            var resourceName = "CEBEP.URSS.Store.UI.Data.translations.json";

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
                // Fallback para catálogo embutido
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
        // Catálogo mínimo embutido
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
            // ... mais traduções seriam carregadas do JSON
        };
    }
}