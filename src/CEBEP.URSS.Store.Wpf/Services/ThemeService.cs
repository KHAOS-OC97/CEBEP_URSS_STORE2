using System;
using System.Windows;
using System.Windows.Media;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Core.Infrastructure;
using Microsoft.Extensions.Configuration;

namespace CEBEP.URSS.Store.Wpf.Services;

public interface IThemeService
{
    event Action<ThemeName>? ThemeChanged;
    ThemeName CurrentTheme { get; }
    void SetTheme(ThemeName theme);
    void Initialize();
    ResourceDictionary GetThemeResources();
}

public sealed class ThemeService : IThemeService
{
    private readonly ILogger<ThemeService> _logger;
    private readonly ISettingsService _settingsService;
    private readonly IConfiguration _configuration;
    private ThemeName _currentTheme = ThemeName.Red;
    private ResourceDictionary? _appliedThemeResources;

    public event Action<ThemeName>? ThemeChanged;

    public ThemeName CurrentTheme => _currentTheme;

    public ThemeService(ILogger<ThemeService> logger, ISettingsService settingsService, IConfiguration configuration)
    {
        _logger = logger;
        _settingsService = settingsService;
        _configuration = configuration;
    }

    public void Initialize()
    {
        _currentTheme = _settingsService.CurrentTheme;
        ApplyTheme(_currentTheme);
    }

    public void SetTheme(ThemeName theme)
    {
        if (_currentTheme == theme) return;

        _currentTheme = theme;
        _settingsService.CurrentTheme = theme;
        _settingsService.SaveAsync().ConfigureAwait(false);

        ApplyTheme(theme);
        ThemeChanged?.Invoke(theme);
    }

    private void ApplyTheme(ThemeName theme)
    {
        try
        {
            var resources = GetThemeResources();
            var mergedDictionaries = Application.Current.Resources.MergedDictionaries;

            if (_appliedThemeResources is not null)
                mergedDictionaries.Remove(_appliedThemeResources);

            mergedDictionaries.Add(resources);
            _appliedThemeResources = resources;

            _logger.LogInformation("Theme changed to {Theme}", theme);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to apply theme {Theme}", theme);
        }
    }

    public ResourceDictionary GetThemeResources()
    {
        var resources = new ResourceDictionary();
        var themeDef = ThemeCatalog.Get(_currentTheme);

        // Base colors
        resources["AppBackgroundColor"] = ParseColor(themeDef.Colors.Background);
        resources["AppSidebarColor"] = ParseColor(themeDef.Colors.Sidebar);
        resources["AppPanelColor"] = ParseColor(themeDef.Colors.Panel);
        resources["AppPanel2Color"] = ParseColor(themeDef.Colors.Panel2);
        resources["AppBorderColor"] = ParseColor(themeDef.Colors.Border);
        resources["AppTextColor"] = ParseColor(themeDef.Colors.Text);
        resources["AppMutedColor"] = ParseColor(themeDef.Colors.Muted);
        resources["AppAccentColor"] = ParseColor(themeDef.Colors.Accent);
        resources["AppAccent2Color"] = ParseColor(themeDef.Colors.Accent2);
        resources["AppGreenColor"] = ParseColor(themeDef.Colors.Green);
        resources["AppYellowColor"] = ParseColor(themeDef.Colors.Yellow);
        resources["AppGoldColor"] = ParseColor(themeDef.Colors.Gold);
        resources["AppRedColor"] = ParseColor(themeDef.Colors.Red);
        resources["AppOrangeColor"] = ParseColor(themeDef.Colors.Orange);

        // Brushes
        resources["AppBackgroundBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Background));
        resources["AppSidebarBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Sidebar));
        resources["AppPanelBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Panel));
        resources["AppPanel2Brush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Panel2));
        resources["AppBorderBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Border));
        resources["AppTextBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Text));
        resources["AppMutedBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Muted));
        resources["AppAccentBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Accent));
        resources["AppAccent2Brush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Accent2));
        resources["AppGreenBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Green));
        resources["AppYellowBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Yellow));
        resources["AppGoldBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Gold));
        resources["AppRedBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Red));
        resources["AppOrangeBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Orange));

        return resources;
    }

    private static Color ParseColor(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 6)
        {
            var r = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
            var g = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
            var b = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);
            return Color.FromRgb(r, g, b);
        }
        else if (hex.Length == 8)
        {
            var a = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
            var r = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
            var g = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);
            var b = byte.Parse(hex.Substring(6, 2), System.Globalization.NumberStyles.HexNumber);
            return Color.FromArgb(a, r, g, b);
        }
        return Colors.Transparent;
    }
}