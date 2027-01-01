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
| **Distribution** | GitHub Releases (portable ZIP + standalone EXE) |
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

The build creates a complete self-contained folder, a portable ZIP and (in the default self-contained mode) a single-file Windows x64 executable. The MSIX project remains separate from this distribution flow.

## Download portátil (Windows x64)

Para gerar a distribuição local, execute:

```powershell
.\build-and-run.ps1
```

O script cria:
- `artifacts/CEBEP-URSS-Store-win-x64/` — pasta completa do aplicativo.
- `artifacts/CEBEP-URSS-Store-win-x64.zip` — pacote portátil completo, com as DLLs necessárias.
- `artifacts/CEBEP-URSS-Store-win-x64.exe` — executável único self-contained, para baixar e executar sem extrair a pasta de DLLs.

**Downloads permanentes:** [Abrir Releases](https://github.com/KHAOS-OC97/CEBEP_URSS_STORE2/releases). Depois da primeira publicação, os links da versão estável mais recente ficam disponíveis em:
- [ZIP portátil mais recente](https://github.com/KHAOS-OC97/CEBEP_URSS_STORE2/releases/latest/download/CEBEP-URSS-Store-win-x64.zip)
- [EXE único mais recente](https://github.com/KHAOS-OC97/CEBEP_URSS_STORE2/releases/latest/download/CEBEP-URSS-Store-win-x64.exe)

### Publicar uma nova versão automaticamente

**Fluxo automático:** depois de criar e enviar uma tag exclusiva `v*`, o GitHub Actions compila no Windows e publica o ZIP portátil, EXE único e hashes SHA-256 na Release.

Exemplo para uma nova versão:

```powershell
git checkout main
git pull --ff-only origin main
git tag -a v1.0.1 -m "CEBEP URSS Store v1.0.1"
git push origin v1.0.1
```

Use uma tag nova a cada versão (`v1.0.2`, `v1.1.0` etc.). Não reutilize tags já publicadas.

**Plano de contingência:** se o runner hospedado do GitHub não iniciar, publique diretamente no Windows com o GitHub CLI:

```powershell
gh auth login
.\PUBLICAR-CEBEP.bat v1.0.1
```

Ou execute `.\publicar-release.ps1 -Version v1.0.1`. O script confere se o remote é exatamente `KHAOS-OC97/CEBEP_URSS_STORE2`, atualiza a `main`, não move uma tag que aponte para outro commit, compila os dois pacotes, calcula SHA-256 e cria/atualiza a Release. O GitHub CLI precisa estar instalado e autenticado com permissão de escrita no repositório.

O workflow também pode ser reexecutado manualmente em **Actions → Publicar Release CEBEP → Run workflow**, informando uma tag existente. Para a compilação hospedada, usamos a imagem Windows 2025; ela é uma imagem padrão disponível para runners públicos. <Cite refs={["turn996495search1","turn996495search0"]}/>

A Release `v1.0.0` já foi publicada. A próxima publicação deve usar `v1.0.1`. Os pacotes atuais não possuem assinatura Authenticode e ainda não são distribuídos pelo winget ou pela Microsoft Store.

Consulte o mapa de paridade do aplicativo PowerShell em [docs/PARIDADE-POWERSHELL-WPF.md](docs/PARIDADE-POWERSHELL-WPF.md).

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