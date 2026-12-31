<# 
.SYNOPSIS
    Build completo do CEBEP URSS Store - instala dependências, compila e gera instalador
.DESCRIPTION
    1. Verifica/instala .NET 9 SDK
    2. Verifica/instala Windows App SDK 1.6+
    3. Compila solution em Release x64
    4. Gera MSIX bundle para instalação
    5. Abre pasta com o instalador
#>

param(
    [switch]$InstallDependencies,
    [switch]$SkipBuild,
    [switch]$OpenFolder
)

$ErrorActionPreference = "Stop"
$ProjectDir = "C:\Users\Henry 7 OC\Documents\CEBEP-URSS-Store-Modern"
$SolutionFile = "$ProjectDir\CEBEP.URSS.Store.sln"
$ArtifactsDir = "$ProjectDir\artifacts"

Write-Host "╔══════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║     CEBEP | URSS Store - Build Automatizado v1.10.0         ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan

# Função para verificar se comando existe
function Test-Command($cmd) {
    try { Get-Command $cmd -ErrorAction Stop; return $true } catch { return $false }
}

# 1. Verificar .NET 9 SDK
Write-Host "`n[1/5] Verificando .NET 9 SDK..." -ForegroundColor Yellow
if (-not (Test-Command "dotnet")) {
    Write-Host "  .NET não encontrado. Instalando via winget..." -ForegroundColor Red
    if ($InstallDependencies) {
        winget install --id Microsoft.DotNet.SDK.9 -e --accept-source-agreements --accept-package-agreements
    } else {
        Write-Host "  Execute com -InstallDependencies para instalar automaticamente" -ForegroundColor Red
        exit 1
    }
} else {
    $ver = dotnet --version
    Write-Host "  OK: $ver" -ForegroundColor Green
}

# 2. Verificar Windows App SDK Runtime
Write-Host "`n[2/5] Verificando Windows App SDK 1.6+..." -ForegroundColor Yellow
try {
    $wasdk = Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\WindowsAppSDK\1.6" -ErrorAction Stop
    Write-Host "  OK: Windows App SDK 1.6 instalado" -ForegroundColor Green
} catch {
    Write-Host "  Windows App SDK não encontrado. Instalando..." -ForegroundColor Red
    if ($InstallDependencies) {
        winget install --id Microsoft.WindowsAppRuntime.1.6 -e --accept-source-agreements --accept-package-agreements
    } else {
        Write-Host "  Execute com -InstallDependencies para instalar automaticamente" -ForegroundColor Red
        exit 1
    }
}

# 3. Restaurar dependências
if (-not $SkipBuild) {
    Write-Host "`n[3/5] Restaurando dependências NuGet..." -ForegroundColor Yellow
    cd $ProjectDir
    dotnet restore $SolutionFile
    Write-Host "  OK" -ForegroundColor Green

    # 4. Build Release
    Write-Host "`n[4/5] Compilando Release x64..." -ForegroundColor Yellow
    dotnet build $SolutionFile -c Release -p:Platform=x64 --no-restore
    Write-Host "  OK" -ForegroundColor Green

    # 5. Gerar MSIX
    Write-Host "`n[5/5] Gerando instalador MSIX..." -ForegroundColor Yellow
    if (Test-Path $ArtifactsDir) { Remove-Item $ArtifactsDir -Recurse -Force }
    New-Item -ItemType Directory -Path $ArtifactsDir | Out-Null

    dotnet publish "$ProjectDir\src\CEBEP.URSS.Store.Installer\CEBEP.URSS.Store.Installer.wapproj" `
        -c Release -r win10-x64 --self-contained true `
        -p:Platform=x64 `
        -p:AppxPackageDir="$ArtifactsDir\" `
        -p:AppxBundle=Always `
        -p:UapAppxPackageBuildMode=SideLoadOnly

    Write-Host "  OK" -ForegroundColor Green
}

# Resultado
Write-Host "`n╔══════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║                        BUILD CONCLUÍDO                        ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan

$msixFiles = Get-ChildItem "$ArtifactsDir\*.msixbundle" -ErrorAction SilentlyContinue
$appxFiles = Get-ChildItem "$ArtifactsDir\*.msix" -ErrorAction SilentlyContinue
$appinstaller = Get-ChildItem "$ArtifactsDir\*.appinstaller" -ErrorAction SilentlyContinue

if ($msixFiles.Count -gt 0) {
    Write-Host "`n📦 Instalador MSIX Bundle:" -ForegroundColor Green
    $msixFiles | ForEach-Object { Write-Host "  $($_.FullName)" }
    Write-Host "`n→ Clique 2x no .msixbundle para instalar" -ForegroundColor Yellow
}
if ($appxFiles.Count -gt 0) {
    Write-Host "`n📦 Instaladores MSIX individuais:" -ForegroundColor Green
    $appxFiles | ForEach-Object { Write-Host "  $($_.FullName)" }
}
if ($appinstaller.Count -gt 0) {
    Write-Host "`n📦 AppInstaller (para winget/auto-update):" -ForegroundColor Green
    $appinstaller | ForEach-Object { Write-Host "  $($_.FullName)" }
}

# EXE direto (para debug)
$exePath = "$ProjectDir\src\CEBEP.URSS.Store.UI\bin\x64\Release\net9.0-windows10.0.19041.0\win10-x64\CEBEP.URSS.Store.UI.exe"
if (Test-Path $exePath) {
    Write-Host "`n🚀 EXE direto (standalone):" -ForegroundColor Green
    Write-Host "  $exePath"
    Write-Host "`n→ Pode rodar direto (precisa Windows App SDK instalado)" -ForegroundColor Yellow
}

if ($OpenFolder -or $OpenFolder.IsPresent) {
    Invoke-Item $ArtifactsDir
}

Write-Host "`nPressione qualquer tecla para sair..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")