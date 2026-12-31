# CEBEP | URSS Store

> **Windows launcher, runtime manager and maintenance tools for gamers and power users.**

Modern rewrite of the original PowerShell/WPF application in **C# + WinUI 3** with Fluent Design, MVVM architecture, and MSIX packaging.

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
CEBEP.URSS.Store/
├── src/
│   ├── CEBEP.URSS.Store.Core/      # Business logic, models, services
│   │   ├── Models/                 # Package, Hardware, Cleanup, etc.
│   │   ├── Runtimes/               # Package installation engine
│   │   ├── Essentials/             # Third-party app installers
│   │   ├── Cleanup/                # Disk cleanup services
│   │   ├── Optimize/               # System optimization
│   │   ├── Debloat/                # Registry/app debloat
│   │   ├── Monitor/                # Hardware monitoring
│   │   ├── Tools/                  # Utility tools
│   │   ├── Security/               # Update signature verification
│   │   └── Infrastructure/         # Settings, Files, Downloads
│   ├── CEBEP.URSS.Store.UI/        # WinUI 3 App (MVVM)
│   │   ├── ViewModels/             # Page ViewModels
│   │   ├── Views/Pages/            # XAML Pages
│   │   ├── Services/               # Navigation, Theme, Localization
│   │   ├── Converters/             # Value converters
│   │   └── Styles/                 # Theme, Control styles
│   └── CEBEP.URSS.Store.Installer/ # MSIX Packaging
├── .github/workflows/              # CI/CD (Build, Test, Package, Release)
├── assets/                         # Icons, textures
└── docs/                           # Documentation
```

## 🛠️ Tech Stack

| Layer | Technology |
|-------|------------|
| **UI** | WinUI 3 (Windows App SDK 1.6+) |
| **Architecture** | MVVM (CommunityToolkit.Mvvm) |
| **DI** | Microsoft.Extensions.DependencyInjection |
| **Packaging** | MSIX (Windows App SDK) |
| **Distribution** | GitHub Releases + winget + Microsoft Store |
| **CI/CD** | GitHub Actions |
| **Languages** | C# 12, .NET 9, XAML |
| **Design** | Fluent Design (Mica, Acrylic, Reveal) |

## 🚀 Getting Started

### Prerequisites
- **Windows 10 19041+** or **Windows 11**
- **Visual Studio 2022 17.8+** with "Universal Windows Platform development" workload
- **.NET 9 SDK**
- **Windows App SDK 1.6+**

### Build
```bash
# Clone
git clone https://github.com/KHAOS-OC97/CEBEP_URSS_STORE.git
cd CEBEP_URSS_STORE

# Open in Visual Studio
# Or build from CLI:
dotnet restore CEBEP.URSS.Store.sln
dotnet build CEBEP.URSS.Store.sln -c Release -p:Platform=x64

# Run
dotnet run --project src/CEBEP.URSS.Store.UI/CEBEP.URSS.Store.UI.csproj -c Release -p:Platform=x64
```

### Package (MSIX)
```bash
dotnet publish src/CEBEP.URSS.Store.Installer/CEBEP.URSS.Store.Installer.wapproj \
  -c Release -r win10-x64 --self-contained true \
  -p:Platform=x64 -p:AppxPackageDir="artifacts/" -p:AppxBundle=Always
```

### Install
- **winget**: `winget install CEBEP.URSS.Store`
- **GitHub Releases**: Download `.msixbundle` + `.appinstaller`
- **Microsoft Store**: Search "CEBEP URSS Store"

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

- **Issues**: [GitHub Issues](https://github.com/KHAOS-OC97/CEBEP_URSS_STORE/issues)
- **Discussions**: [GitHub Discussions](https://github.com/KHAOS-OC97/CEBEP_URSS_STORE/discussions)

---

**Made with ❤️ by CEBEP** — *More frames, comrade.*