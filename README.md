# CEBEP | URSS Store

> **Windows launcher, runtime manager and maintenance tools for gamers and power users.**

Modern rewrite of the original PowerShell/WPF application in **C# + WPF (.NET 8)** with a Fluent-inspired interface and MVVM architecture.

## ✨ Features

### 🎮 Runtimes (Game Components)
- **NVIDIA**: DLSS, Ray Reconstruction, Frame Warp, Neural Rendering (NR), INT8 Accelerator
- **AMD**: FidelityFX FSR 2.4.0 (Upscaling + Frame Gen)
- **Intel**: XeSS 3.0.2 (Upscaling + Frame Gen)
- **NVIDIA Streamline** 2.14.16 (DLSS FG + Reflex integration)
- **Community**: MFG-Unlocker, SDL3, Direct3D 12 Agility SDK
- SHA-256 verified downloads with atomic staging
- Per-game-folder profiles with one-click reinstall

### 🛠️ Essentials (Third-party Tools)
| Tool | Description | License |
|------|-------------|---------|
| **RustyFiles** | Fast file manager with tabs & dual panes | MIT |
| **Bugio** | AI agent island, dictation, reminders | Closed |
| **Argus** | Modern task manager with history | AGPL-3.0 |
| **Pilune** | Customizable Win11 taskbar (Rust) | GPL-3.0 |
| **Topgrade** | Bulk updater for CLI tools | GPL-3.0 |
| **Window Switcher** | Alt+Tab alternative (Rust) | MIT |

### 🧹 Cleanup
- Temp files, crash dumps, Windows error reports
- Chrome/Edge cache, NVIDIA shader cache
- Recycle bin with size preview
- Safe deletion with reparse-point protection

### ⚡ Optimization
- **System**: Game Mode, Graphics settings, Startup apps, Windows Update
- **Network**: Cable tuning (disable LSO, EEE, Green Ethernet, fix Full Duplex) — reversible
- **Power**: High Performance / Balanced plans (reversible)
- **Disk**: SFC, DISM, Defrag/Trim, WinSAT speed test

### 🧽 Debloat (Faxina CEBEP)
Adapted from [Win11Debloat](https://github.com/Raphire/Win11Debloat) (MIT)
- Privacy: Telemetry, advertising ID, tailored experiences
- UI: Widgets, Copilot, suggestions, Start menu cleanup
- AI: Disable Copilot, Recall, Paint/Notepad AI, Edge/Chrome AI
- Gaming: DVR, Game Bar
- Explorer: Extensions, hidden files, dark mode, classic context menu
- System: Fast startup, lock screen, auto-reboot, driver updates
- **All reversible** with registry backups + restore points

### 📊 Monitor
- Real-time CPU, RAM, Disk, GPU (NVIDIA via nvidia-smi), Network
- Drive health (SMART via WMI)
- Top processes by memory/CPU
- Floating HUD (draggable, multi-monitor)
- PC specs summary

### 🔧 Tools
- Disk map (folder sizes as bars)
- Downloads organizer by type (with undo)
- Installed programs uninstaller
- Startup manager (reversible)
- Leftover folder finder
- Duplicate file finder (hash-based, read-only)
- Large old files finder (>500MB, 6+ months)
- Game Mode toggle (reversible)
- Disk speed test (WinSAT)
- Faulty driver detector
- Popular apps installer (winget)
- Temperature reader (admin)
- Restore point creator
- App self-updater (signed GitHub releases)

## 🏗️ Architecture

```
CEBEP_URSS_STORE2/
├── src/
│   ├── CEBEP.URSS.Store.Core/      # Business logic, models and services
│   ├── CEBEP.URSS.Store.Wpf/       # Main WPF desktop application
│   │   ├── Views/                  # WPF pages
│   │   ├── ViewModels/             # MVVM view models
│   │   ├── Services/               # Navigation, theme and localization
│   │   └── Styles/                 # WPF themes and controls
│   └── CEBEP.URSS.Store.Installer/ # Separate MSIX packaging project
├── .github/workflows/              # Windows build and publish
└── build-and-run.ps1               # Local Windows x64 build
```

## 🛠️ Tech Stack

| Layer | Technology |
|-------|------------|
| **UI** | WPF (.NET 8) |
| **Architecture** | MVVM (CommunityToolkit.Mvvm) |
| **DI** | Microsoft.Extensions.DependencyInjection |
| **Packaging** | MSIX project (separate packaging step) |
| **Distribution** | Self-contained Windows x64 build artifact |
| **CI/CD** | GitHub Actions |
| **Languages** | C# 12, .NET 8, XAML |
| **Design** | Fluent Design (Mica, Acrylic, Reveal) |

## 🚀 Getting Started

### Prerequisites
- **Windows 10 19041+** or **Windows 11**
- **.NET 8 SDK** (Visual Studio 2022 is optional for command-line builds)

### Build
```bash
# Clone
git clone https://github.com/KHAOS-OC97/CEBEP_URSS_STORE2.git
cd CEBEP_URSS_STORE2

# Open in Visual Studio
# Or build from CLI:
dotnet restore src/CEBEP.URSS.Store.Wpf/CEBEP.URSS.Store.Wpf.csproj
dotnet build src/CEBEP.URSS.Store.Wpf/CEBEP.URSS.Store.Wpf.csproj -c Release -p:Platform=x64

# Run
dotnet run --project src/CEBEP.URSS.Store.Wpf/CEBEP.URSS.Store.Wpf.csproj -c Release -p:Platform=x64
```

### Publish portable build (Windows x64)
```powershell
.\build-and-run.ps1
# Publish and launch immediately:
.\build-and-run.ps1 -Run
```

The self-contained application is written to `artifacts/CEBEP-URSS-Store-win-x64`. It can also be downloaded from the GitHub Actions artifact named `CEBEP-URSS-Store-win-x64`. The MSIX project remains separate from the portable CI build.

## Download portátil (Windows x64)

Para gerar a distribuição local, execute:

```powershell
.\build-and-run.ps1
```

O script cria:
- `artifacts/CEBEP-URSS-Store-win-x64/` — pasta completa do aplicativo.
- `artifacts/CEBEP-URSS-Store-win-x64.zip` — pacote portátil para compartilhar.

Extraia o ZIP inteiro e execute `CEBEP.URSS.Store.Wpf.exe`. Não copie o EXE sozinho. A publicação padrão é self-contained e inclui os arquivos necessários do .NET.

Quando o GitHub Actions completar uma execução Windows com sucesso, o artefato `CEBEP-URSS-Store-win-x64` ficará disponível na página **Actions** por 30 dias. Ainda não há uma release pública/assinada nem publicação no winget ou Microsoft Store.

## 🔐 Security

- **Code signing**: EV certificate required for MSIX
- **Update verification**: RSA-2048 signature + SHA-512 hash on all payloads
- **Sandbox**: MSIX container with `runFullTrust` for admin operations
- **File operations**: Path validation, reparse-point blocking, allow-list for cleanup

## 🌐 Localization

- **Português (pt-BR)** - Default
- **English (en-US)**
- **Русский (ru-RU)**

## 📄 License

MIT License - See [LICENSE](LICENSE) for details.

Third-party components retain their original licenses (MIT, GPL, AGPL, Closed).

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Run tests: `dotnet test`
5. Submit a PR

## 📞 Support

- **Issues**: [GitHub Issues](https://github.com/KHAOS-OC97/CEBEP_URSS_STORE2/issues)
- **Discussions**: [GitHub Discussions](https://github.com/KHAOS-OC97/CEBEP_URSS_STORE2/discussions)

---

**Made with ❤️ by CEBEP** — *More frames, comrade.*