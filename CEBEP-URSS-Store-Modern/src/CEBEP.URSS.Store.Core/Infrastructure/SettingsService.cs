using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Infrastructure;

public interface ISettingsService
{
    ThemeName CurrentTheme { get; set; }
    SupportedLanguage CurrentLanguage { get; set; }
    string TargetGamePath { get; set; }
    bool AlwaysRunAsAdmin { get; set; }
    bool AutoCheckUpdates { get; set; }
    bool ShowToasts { get; set; }
    bool EnableAnimations { get; set; }
    Task LoadAsync();
    Task SaveAsync();
    void ResetToDefaults();
}

public sealed class SettingsService : ISettingsService
{
    private readonly ILogger<SettingsService> _logger;
    private readonly string _settingsPath;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public ThemeName CurrentTheme { get; set; } = ThemeName.Red;
    public SupportedLanguage CurrentLanguage { get; set; } = SupportedLanguage.Portuguese;
    public string TargetGamePath { get; set; } = string.Empty;
    public bool AlwaysRunAsAdmin { get; set; } = false;
    public bool AutoCheckUpdates { get; set; } = true;
    public bool ShowToasts { get; set; } = true;
    public bool EnableAnimations { get; set; } = true;

    public SettingsService(ILogger<SettingsService> logger)
    {
        _logger = logger;
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dir = Path.Combine(appData, "CEBEP", "URSS Store");
        Directory.CreateDirectory(dir);
        _settingsPath = Path.Combine(dir, "settings.json");
    }

    public async Task LoadAsync()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = await File.ReadAllTextAsync(_settingsPath);
                var settings = JsonSerializer.Deserialize<SettingsDto>(json, _jsonOptions);
                if (settings != null)
                {
                    CurrentTheme = settings.CurrentTheme;
                    CurrentLanguage = settings.CurrentLanguage;
                    TargetGamePath = settings.TargetGamePath ?? string.Empty;
                    AlwaysRunAsAdmin = settings.AlwaysRunAsAdmin;
                    AutoCheckUpdates = settings.AutoCheckUpdates;
                    ShowToasts = settings.ShowToasts;
                    EnableAnimations = settings.EnableAnimations;
                }
                _logger.LogInformation("Settings loaded from {Path}", _settingsPath);
            }
            else
            {
                _logger.LogInformation("No settings file found, using defaults");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings, using defaults");
            ResetToDefaults();
        }
    }

    public async Task SaveAsync()
    {
        try
        {
            var settings = new SettingsDto
            {
                CurrentTheme = CurrentTheme,
                CurrentLanguage = CurrentLanguage,
                TargetGamePath = TargetGamePath,
                AlwaysRunAsAdmin = AlwaysRunAsAdmin,
                AutoCheckUpdates = AutoCheckUpdates,
                ShowToasts = ShowToasts,
                EnableAnimations = EnableAnimations
            };
            var json = JsonSerializer.Serialize(settings, _jsonOptions);
            await File.WriteAllTextAsync(_settingsPath, json);
            _logger.LogInformation("Settings saved to {Path}", _settingsPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");
        }
    }

    public void ResetToDefaults()
    {
        CurrentTheme = ThemeName.Red;
        CurrentLanguage = SupportedLanguage.Portuguese;
        TargetGamePath = string.Empty;
        AlwaysRunAsAdmin = false;
        AutoCheckUpdates = true;
        ShowToasts = true;
        EnableAnimations = true;
    }

    private record SettingsDto
    {
        public ThemeName CurrentTheme { get; init; }
        public SupportedLanguage CurrentLanguage { get; init; }
        public string TargetGamePath { get; init; } = string.Empty;
        public bool AlwaysRunAsAdmin { get; init; }
        public bool AutoCheckUpdates { get; init; }
        public bool ShowToasts { get; init; }
        public bool EnableAnimations { get; init; }
    }
}