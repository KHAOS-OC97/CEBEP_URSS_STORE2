using System;

namespace CEBEP.URSS.Store.Core.Models;

public record CleanupTarget(
    string Id,
    string Title,
    string Path,
    string Description,
    string Warning
);

public record CleanupResult(
    bool Success,
    string Message,
    long FilesDeleted,
    long BytesFreed,
    long Skipped
);

public record FaxinaItem(
    string Id,
    string Category,
    string Label,
    int MinBuild,
    int MaxBuild,
    System.Collections.Generic.List<string> RegistryLines,
    string? AppPackageId = null
);

public record FaxinaResult(
    bool Success,
    string Message,
    int ItemsApplied,
    int AppsRemoved,
    System.Collections.Generic.List<string> FailedItems
);

public record FaxinaUndoFile(
    string FilePath,
    DateTime CreatedAt,
    int ItemsCount
);

public static class CleanupCatalog
{
    public static System.Collections.Generic.IReadOnlyList<CleanupTarget> DefaultTargets => new System.Collections.Generic.List<CleanupTarget>
    {
        new("crash", "Application Crash Dumps",
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps"),
            "Despejos de memória criados quando aplicativos falham. Apagá-los remove material útil para diagnóstico.",
            "Relatórios de falha serão removidos. Se você está investigando travamentos, mantenha esses arquivos."),
        new("wer", "Windows Error Reports",
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\WER\ReportArchive"),
            "Relatórios antigos de erros do Windows armazenados localmente.",
            "Os relatórios de erro serão excluídos. O Windows poderá gerar novos relatórios no futuro."),
        new("temp", "Arquivos TEMP",
            Environment.GetEnvironmentVariable("TEMP") ?? @"C:\Temp",
            "Arquivos temporários do usuário. Arquivos em uso ou protegidos serão ignorados.",
            "Arquivos temporários serão removidos. Arquivos abertos serão ignorados e não haverá reinicialização forçada de aplicativos."),
        new("nvidia", "NVIDIA Shader Cache (DXCache)",
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"NVIDIA\DXCache"),
            "Cache DirectX de shaders da NVIDIA. Pode ser recriado automaticamente pelos jogos.",
            "O cache será recriado ao jogar novamente. A primeira inicialização de alguns jogos pode apresentar stutter enquanto os shaders são recompilados."),
        new("chrome", "Cache do Chrome",
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\User Data\Default\Cache"),
            "Cache do perfil principal do Chrome. Feche o navegador antes.",
            "Os sites serão baixados novamente quando visitados."),
        new("edge", "Cache do Edge",
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\User Data\Default\Cache"),
            "Cache do perfil principal do Edge. Feche o navegador antes.",
            "Os sites serão baixados novamente quando visitados.")
    };

    public static System.Collections.Generic.IReadOnlyList<string> FxAppsToRemove => new[]
    {
        "Clipchamp.Clipchamp", "Microsoft.3DBuilder", "Microsoft.549981C3F5F10", "Microsoft.BingFinance",
        "Microsoft.BingFoodAndDrink", "Microsoft.BingHealthAndFitness", "Microsoft.BingNews", "Microsoft.BingSports",
        "Microsoft.BingTranslator", "Microsoft.BingTravel", "Microsoft.BingWeather", "XP9CXNGPPJ97XX",
        "Microsoft.Copilot", "ARP\\Machine\\X86\\Microsoft Copilot", "Microsoft.Windows.AIHub",
        "Microsoft.PCManager", "Microsoft.MicrosoftPCManager", "Microsoft.Getstarted", "Microsoft.Messaging",
        "Microsoft.Microsoft3DViewer", "Microsoft.MicrosoftJournal", "Microsoft.MicrosoftOfficeHub",
        "Microsoft.MicrosoftPowerBIForWindows", "Microsoft.MicrosoftSolitaireCollection", "Microsoft.MicrosoftStickyNotes",
        "Microsoft.MixedReality.Portal", "Microsoft.NetworkSpeedTest", "Microsoft.Office.OneNote",
        "Microsoft.Office.Sway", "Microsoft.OneConnect", "Microsoft.Print3D", "Microsoft.PowerAutomateDesktop",
        "Microsoft.SkypeApp", "Microsoft.Todos", "Microsoft.Windows.DevHome", "Microsoft.WindowsAlarms",
        "Microsoft.WindowsFeedbackHub", "Microsoft.WindowsMaps", "Microsoft.WindowsSoundRecorder",
        "Microsoft.XboxApp", "Microsoft.ZuneVideo", "MicrosoftCorporationII.MicrosoftFamily",
        "MicrosoftCorporationII.QuickAssist", "MicrosoftTeams", "MSTeams", "ACGMediaPlayer",
        "ActiproSoftwareLLC", "AdobeSystemsIncorporated.AdobePhotoshopExpress", "Amazon.com.Amazon",
        "AmazonVideo.PrimeVideo", "Asphalt8Airborne", "Asphalt8AirborneWP", "AutodeskSketchBook",
        "CaesarsSlotsFreeCasino", "COOKINGFEVER", "CyberLinkMediaSuiteEssentials", "DisneyMagicKingdoms",
        "Disney.37853FC22B2CE", "DrawboardPDF", "Duolingo-LearnLanguagesforFree", "FACEBOOK.FACEBOOK",
        "FarmVille2CountryEscape", "Flipboard", "HiddenCity", "HiddenCityMysteryofShadows", "HULULLC.HULUPLUS",
        "iHeartRadio", "Facebook.Instagram", "Facebook.InstagramBeta", "king.com.BubbleWitch3Saga",
        "king.com.CandyCrushSaga", "king.com.CandyCrushSodaSaga", "LinkedInforWindows", "MarchofEmpires",
        "4DF9E0F8.Netflix", "NYTCrossword", "OneCalendar", "PandoraMediaInc", "PhototasticCollage",
        "PicsArt-PhotoStudio", "PolarrPhotoEditorAcademicEdition", "flaregamesGmbH.RoyalRevolt",
        "flaregamesGmbH.RoyalRevolt2", "Sidia.LiveWallpaper", "SlingTV", "SpotifyAB.SpotifyMusic",
        "BytedancePte.Ltd.TikTok", "TuneInRadio", "WinZipUniversal", "Microsoft.People",
        "Microsoft.windowscommunicationsapps"
    };
}