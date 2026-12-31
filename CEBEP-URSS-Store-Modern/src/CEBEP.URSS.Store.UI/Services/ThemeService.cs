using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.UI.Services;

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
    private ThemeName _currentTheme = ThemeName.Red;
    private ResourceDictionary? _themeResources;

    public event Action<ThemeName>? ThemeChanged;

    public ThemeName CurrentTheme => _currentTheme;

    public ThemeService(ILogger<ThemeService> logger, ISettingsService settingsService)
    {
        _logger = logger;
        _settingsService = settingsService;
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
            var appResources = Application.Current.Resources;

            // Update Mica/Acrylic backdrop
            if (Application.Current is App app)
            {
                // Theme will be applied via resource dictionary
            }

            _logger.LogInformation("Theme changed to {Theme}", theme);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to apply theme {Theme}", theme);
        }
    }

    public ResourceDictionary GetThemeResources()
    {
        if (_themeResources != null) return _themeResources;

        _themeResources = new ResourceDictionary();
        var themeDef = ThemeCatalog.Get(_currentTheme);

        // Base colors
        _themeResources["AppBackgroundColor"] = ParseColor(themeDef.Colors.Background);
        _themeResources["AppSidebarColor"] = ParseColor(themeDef.Colors.Sidebar);
        _themeResources["AppPanelColor"] = ParseColor(themeDef.Colors.Panel);
        _themeResources["AppPanel2Color"] = ParseColor(themeDef.Colors.Panel2);
        _themeResources["AppBorderColor"] = ParseColor(themeDef.Colors.Border);
        _themeResources["AppTextColor"] = ParseColor(themeDef.Colors.Text);
        _themeResources["AppMutedColor"] = ParseColor(themeDef.Colors.Muted);
        _themeResources["AppAccentColor"] = ParseColor(themeDef.Colors.Accent);
        _themeResources["AppAccent2Color"] = ParseColor(themeDef.Colors.Accent2);
        _themeResources["AppGreenColor"] = ParseColor(themeDef.Colors.Green);
        _themeResources["AppYellowColor"] = ParseColor(themeDef.Colors.Yellow);
        _themeResources["AppGoldColor"] = ParseColor(themeDef.Colors.Gold);
        _themeResources["AppRedColor"] = ParseColor(themeDef.Colors.Red);
        _themeResources["AppOrangeColor"] = ParseColor(themeDef.Colors.Orange);

        // Brushes
        _themeResources["AppBackgroundBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Background));
        _themeResources["AppSidebarBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Sidebar));
        _themeResources["AppPanelBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Panel));
        _themeResources["AppPanel2Brush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Panel2));
        _themeResources["AppBorderBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Border));
        _themeResources["AppTextBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Text));
        _themeResources["AppMutedBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Muted));
        _themeResources["AppAccentBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Accent));
        _themeResources["AppAccent2Brush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Accent2));
        _themeResources["AppGreenBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Green));
        _themeResources["AppYellowBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Yellow));
        _themeResources["AppGoldBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Gold));
        _themeResources["AppRedBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Red));
        _themeResources["AppOrangeBrush"] = new SolidColorBrush(ParseColor(themeDef.Colors.Orange));

        return _themeResources;
    }

    private static Windows.UI.Color ParseColor(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 6)
        {
            var r = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
            var g = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
            var b = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);
            return Windows.UI.Color.FromArgb(255, r, g, b);
        }
        else if (hex.Length == 8)
        {
            var a = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
            var r = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
            var g = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);
            var b = byte.Parse(hex.Substring(6, 2), System.Globalization.NumberStyles.HexNumber);
            return Windows.UI.Color.FromArgb(a, r, g, b);
        }
        return Windows.UI.Colors.Transparent;
    }
}