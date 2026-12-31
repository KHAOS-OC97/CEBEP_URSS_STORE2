using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace CEBEP.URSS.Store.Core.Models;

public enum ThemeName
{
    Red,        // Vermelho (padrão)
    Black,      // Preto
    Classic,    // Clássico
    NeonSunset  // Neon Sunset
}

public record ThemeColors(
    string Background,
    string Sidebar,
    string Panel,
    string Panel2,
    string Border,
    string Text,
    string Muted,
    string Accent,
    string Accent2,
    string Green,
    string Yellow,
    string Gold,
    string Red,
    string Orange
);

public record ThemeDefinition(
    ThemeName Name,
    string DisplayName,
    ThemeColors Colors,
    Dictionary<string, string> ColorMap // Para compatibilidade com map de substituição hex
);

public static class ThemeCatalog
{
    private static readonly ThemeColors DefaultColors = new(
        Background: "#090A0E",
        Sidebar: "#0D0F14",
        Panel: "#14161C",
        Panel2: "#1D2028",
        Border: "#392D2F",
        Text: "#F6F2EB",
        Muted: "#9DA1A9",
        Accent: "#9D162A",
        Accent2: "#E03745",
        Green: "#69B584",
        Yellow: "#DAB164",
        Gold: "#E2B45C",
        Red: "#FF4D5E",
        Orange: "#FFB357"
    );

    private static readonly ThemeColors BlackColors = new(
        Background: "#010101",
        Sidebar: "#0A0A0A",
        Panel: "#141414",
        Panel2: "#222222",
        Border: "#262626",
        Text: "#F6F2EB",
        Muted: "#9DA1A9",
        Accent: "#8A6D24",
        Accent2: "#B8860B",
        Green: "#69B584",
        Yellow: "#DAB164",
        Gold: "#E2B45C",
        Red: "#FF4D5E",
        Orange: "#FFB357"
    );

    private static readonly ThemeColors ClassicColors = new(
        Background: "#2A0507",
        Sidebar: "#4A0A0E",
        Panel: "#4F0D12",
        Panel2: "#6B1218",
        Border: "#6B1218",
        Text: "#F6F2EB",
        Muted: "#9DA1A9",
        Accent: "#CC0000",
        Accent2: "#FF3333",
        Green: "#69B584",
        Yellow: "#DAB164",
        Gold: "#E2B45C",
        Red: "#FF4D5E",
        Orange: "#FFB357"
    );

    private static readonly ThemeColors NeonSunsetColors = new(
        Background: "#120A2A",
        Sidebar: "#1C0F3D",
        Panel: "#27134F",
        Panel2: "#3D1C6B",
        Border: "#3D1C6B",
        Text: "#F6F2EB",
        Muted: "#9DA1A9",
        Accent: "#E0247E",
        Accent2: "#FF007F",
        Green: "#69B584",
        Yellow: "#DAB164",
        Gold: "#FFB357",
        Red: "#FF4D5E",
        Orange: "#FFB357"
    );

    public static IReadOnlyDictionary<ThemeName, ThemeDefinition> All { get; } = new Dictionary<ThemeName, ThemeDefinition>
    {
        [ThemeName.Red] = new ThemeDefinition(
            ThemeName.Red,
            "Vermelho",
            DefaultColors,
            BuildColorMap(DefaultColors)
        ),
        [ThemeName.Black] = new ThemeDefinition(
            ThemeName.Black,
            "Preto",
            BlackColors,
            BuildColorMap(BlackColors)
        ),
        [ThemeName.Classic] = new ThemeDefinition(
            ThemeName.Classic,
            "Clássico",
            ClassicColors,
            BuildColorMap(ClassicColors)
        ),
        [ThemeName.NeonSunset] = new ThemeDefinition(
            ThemeName.NeonSunset,
            "Neon Sunset",
            NeonSunsetColors,
            BuildColorMap(NeonSunsetColors)
        )
    };

    private static Dictionary<string, string> BuildColorMap(ThemeColors colors)
    {
        // Mapeia as cores padrão (Red) para as cores do tema
        var defaultHex = new Dictionary<string, string>
        {
            ["090A0E"] = colors.Background.TrimStart('#'),
            ["0D0F14"] = colors.Sidebar.TrimStart('#'),
            ["14161C"] = colors.Panel.TrimStart('#'),
            ["1D2028"] = colors.Panel2.TrimStart('#'),
            ["392D2F"] = colors.Border.TrimStart('#'),
            ["F6F2EB"] = colors.Text.TrimStart('#'),
            ["9DA1A9"] = colors.Muted.TrimStart('#'),
            ["9D162A"] = colors.Accent.TrimStart('#'),
            ["E03745"] = colors.Accent2.TrimStart('#'),
            ["69B584"] = colors.Green.TrimStart('#'),
            ["DAB164"] = colors.Yellow.TrimStart('#'),
            ["E2B45C"] = colors.Gold.TrimStart('#'),
            ["FF4D5E"] = colors.Red.TrimStart('#'),
            ["FFB357"] = colors.Orange.TrimStart('#')
        };
        return defaultHex;
    }

    public static ThemeDefinition Get(ThemeName name) => All[name];
    public static ThemeDefinition Default => All[ThemeName.Red];
}