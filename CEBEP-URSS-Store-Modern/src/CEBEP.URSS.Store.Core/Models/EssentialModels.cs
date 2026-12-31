using System;

namespace CEBEP.URSS.Store.Core.Models;

public enum EssentialKind
{
    RustyFiles,
    Bugio,
    Argus,
    Pilune,
    Topgrade,
    WindowSwitcher
}

public record EssentialApp(
    EssentialKind Kind,
    string Title,
    string Description,
    string Version,
    string Url,
    string Sha256,
    string License,
    string SourceUrl,
    bool RequiresAdmin,
    string MinOsVersion,
    bool Is64BitOnly,
    string InstallArgs,
    string UninstallKey,
    string ExecutableName,
    string InstallCheckPath
);

public static class EssentialCatalog
{
    public static System.Collections.Generic.IReadOnlyList<EssentialApp> All => new System.Collections.Generic.List<EssentialApp>
    {
        new EssentialApp(
            Kind: EssentialKind.RustyFiles,
            Title: "RustyFiles",
            Description: "Gerenciador de arquivos rápido, com abas e dois painéis.",
            Version: "1.3.5",
            Url: "https://github.com/gelenmedya/rustyfiles/releases/download/v1.3.5/rustyfiles-win-Setup.exe",
            Sha256: "a5d15f64d6b2fc692d145aa2e6d9f44713c93ccb385b381b142581f406d195a9",
            License: "MIT",
            SourceUrl: "https://github.com/gelenmedya/rustyfiles",
            RequiresAdmin: false,
            MinOsVersion: "10.0.17763",
            Is64BitOnly: true,
            InstallArgs: "",
            UninstallKey: "rustyfiles",
            ExecutableName: "rustyfiles.exe",
            InstallCheckPath: @"%LOCALAPPDATA%\rustyfiles\current\rustyfiles.exe"
        ),
        new EssentialApp(
            Kind: EssentialKind.Bugio,
            Title: "Bugio",
            Description: "Ilha no topo da tela com agentes de IA, ditado e lembretes.",
            Version: "0.8.1",
            Url: "https://github.com/ptkdaherr/bugio-releases/releases/download/windows-v0.8.1/Bugio-0.8.1-setup.exe",
            Sha256: "d9245e3364e864e2ce46cfd29cb2940e37b659eba11fd9d7cb17f52158e7f374",
            License: "Closed Source",
            SourceUrl: "https://macaquinho.pages.dev/bugio",
            RequiresAdmin: false,
            MinOsVersion: "10.0.17763",
            Is64BitOnly: true,
            InstallArgs: "",
            UninstallKey: "Bugio",
            ExecutableName: "bugio.exe",
            InstallCheckPath: @"%LOCALAPPDATA%\Bugio\bugio.exe"
        ),
        new EssentialApp(
            Kind: EssentialKind.Argus,
            Title: "Argus",
            Description: "Gerenciador de tarefas moderno, com histórico de uso.",
            Version: "0.10.1",
            Url: "", // Dynamic based on arch
            Sha256: "", // Dynamic based on arch
            License: "AGPL-3.0",
            SourceUrl: "https://argustask.com/en/",
            RequiresAdmin: true,
            MinOsVersion: "10.0.19045",
            Is64BitOnly: true,
            InstallArgs: "",
            UninstallKey: "Argus",
            ExecutableName: "argus.exe",
            InstallCheckPath: @"%PROGRAMFILES%\Argus\argus.exe"
        ),
        new EssentialApp(
            Kind: EssentialKind.Pilune,
            Title: "Pilune",
            Description: "Barra de tarefas personalizável para Windows 11, feita em Rust.",
            Version: "0.1.0",
            Url: "https://github.com/JunnDung/pilune/releases/download/v0.1.0/Pilune-Setup.exe",
            Sha256: "c7e52753ac03e3ffc7ac91e5b665865d87f9df38a7fc065f7f57ef6f4c267bfb",
            License: "GPL-3.0",
            SourceUrl: "https://github.com/JunnDung/pilune",
            RequiresAdmin: false,
            MinOsVersion: "10.0.22000",
            Is64BitOnly: true,
            InstallArgs: "",
            UninstallKey: "Pilune",
            ExecutableName: "pilune.exe",
            InstallCheckPath: @"%LOCALAPPDATA%\Programs\Pilune\pilune.exe"
        ),
        new EssentialApp(
            Kind: EssentialKind.Topgrade,
            Title: "Topgrade",
            Description: "Atualiza vários programas de uma vez, pelo terminal.",
            Version: "18.0.0",
            Url: "https://github.com/topgrade-rs/topgrade/releases/download/v18.0.0/topgrade-v18.0.0-x86_64-pc-windows-msvc.zip",
            Sha256: "05f047dcf655a21f3caaa7021202af7a8bf1306a8c8e97de0187be646a027973",
            License: "GPL-3.0",
            SourceUrl: "https://github.com/topgrade-rs/topgrade",
            RequiresAdmin: false,
            MinOsVersion: "10.0.17763",
            Is64BitOnly: true,
            InstallArgs: "",
            UninstallKey: "",
            ExecutableName: "topgrade.exe",
            InstallCheckPath: @"%LOCALAPPDATA%\CEBEP\Topgrade\topgrade.exe"
        ),
        new EssentialApp(
            Kind: EssentialKind.WindowSwitcher,
            Title: "Window Switcher",
            Description: "Alt+Tab alternativo feito em Rust, leve, para Windows x64.",
            Version: "latest",
            Url: "winget",
            Sha256: "",
            License: "MIT",
            SourceUrl: "https://github.com/sigoden/window-switcher",
            RequiresAdmin: false,
            MinOsVersion: "10.0.17763",
            Is64BitOnly: true,
            InstallArgs: "--id sigoden.WindowSwitcher -e --source winget --accept-source-agreements --accept-package-agreements",
            UninstallKey: "sigoden.WindowSwitcher",
            ExecutableName: "window-switcher.exe",
            InstallCheckPath: @"%LOCALAPPDATA%\Microsoft\WinGet\Packages\sigoden.WindowSwitcher*\window-switcher.exe"
        )
    };

    public static EssentialApp? GetByKind(EssentialKind kind) => All.FirstOrDefault(a => a.Kind == kind);
}