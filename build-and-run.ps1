<#
.SYNOPSIS
  Compila, publica e empacota o CEBEP URSS Store para Windows x64.
.DESCRIPTION
  Usa a pasta deste script como raiz do repositório. Gera uma publicação
  self-contained em artifacts\CEBEP-URSS-Store-win-x64 e um ZIP portátil
  em artifacts\CEBEP-URSS-Store-win-x64.zip.
#>
[CmdletBinding()]
param(
    [switch]$InstallDependencies,
    [switch]$Run,
    [switch]$OpenFolder,
    [switch]$FrameworkDependent
)

$ErrorActionPreference = "Stop"
$ProjectRoot = $PSScriptRoot
$Project = Join-Path $ProjectRoot "src\CEBEP.URSS.Store.Wpf\CEBEP.URSS.Store.Wpf.csproj"
$Artifacts = Join-Path $ProjectRoot "artifacts"
$Output = Join-Path $Artifacts "CEBEP-URSS-Store-win-x64"
$Archive = Join-Path $Artifacts "CEBEP-URSS-Store-win-x64.zip"

function Assert-LastExitCode([string]$Step) {
    if ($LASTEXITCODE -ne 0) {
        throw "$Step falhou (código $LASTEXITCODE). Consulte os erros acima."
    }
}

Write-Host ""
Write-Host "CEBEP | URSS Store - Build Windows x64" -ForegroundColor Cyan
Write-Host "Repositório: $ProjectRoot" -ForegroundColor DarkGray

if (-not (Test-Path $Project)) {
    throw "Projeto WPF não encontrado: $Project"
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    if (-not $InstallDependencies) {
        throw "O .NET 8 SDK não foi encontrado. Instale-o ou execute com -InstallDependencies."
    }

    winget install --id Microsoft.DotNet.SDK.8 -e --accept-source-agreements --accept-package-agreements
    Assert-LastExitCode "Instalação do .NET 8 SDK"
}

$sdkList = dotnet --list-sdks
Assert-LastExitCode "Verificação do .NET SDK"
if (-not ($sdkList | Where-Object { $_ -match '^8\.' })) {
    if (-not $InstallDependencies) {
        throw "O projeto requer .NET 8 SDK. Execute com -InstallDependencies para instalar."
    }

    winget install --id Microsoft.DotNet.SDK.8 -e --accept-source-agreements --accept-package-agreements
    Assert-LastExitCode "Instalação do .NET 8 SDK"
}

New-Item -ItemType Directory -Path $Artifacts -Force | Out-Null
if (Test-Path $Output) {
    Remove-Item $Output -Recurse -Force
}
if (Test-Path $Archive) {
    Remove-Item $Archive -Force
}
New-Item -ItemType Directory -Path $Output -Force | Out-Null

$selfContained = if ($FrameworkDependent) { "false" } else { "true" }

Write-Host "Restaurando, compilando e publicando..." -ForegroundColor Yellow
$publishArgs = @(
    "publish", $Project,
    "--configuration", "Release",
    "--runtime", "win-x64",
    "--self-contained", $selfContained,
    "-p:Platform=x64",
    "-p:PublishSingleFile=false",
    "-o", $Output
)
& dotnet @publishArgs
Assert-LastExitCode "Publicação do CEBEP URSS Store"

$exe = Join-Path $Output "CEBEP.URSS.Store.Wpf.exe"
if (-not (Test-Path $exe)) {
    throw "A publicação não gerou o executável esperado: $exe"
}

$portableReadme = Join-Path $Output "LEIA-ME.txt"
@"
CEBEP | URSS Store - Pacote portátil Windows x64

EXECUÇÃO
1. Extraia todos os arquivos desta pasta/ZIP para um diretório.
2. Execute CEBEP.URSS.Store.Wpf.exe.
3. Não mova o EXE isoladamente: mantenha os arquivos e DLLs ao lado dele.

REQUISITOS
- Windows 10 versão 19041 ou superior, ou Windows 11.
- Arquitetura x64.
- Esta publicação é self-contained quando criada sem -FrameworkDependent:
  não exige instalação separada do .NET Desktop Runtime.

OBSERVAÇÃO
Esta é uma compilação de teste. Revise as operações antes de aplicar limpeza,
debloat ou otimizações que alterem o Windows. O pacote ainda não possui
assinatura Authenticode de distribuição.
"@ | Set-Content -LiteralPath $portableReadme -Encoding UTF8

Write-Host "Criando pacote ZIP portátil..." -ForegroundColor Yellow
Compress-Archive -Path (Join-Path $Output "*") -DestinationPath $Archive -CompressionLevel Optimal -Force
if (-not (Test-Path $Archive)) {
    throw "O pacote ZIP não foi criado: $Archive"
}

Write-Host ""
Write-Host "Build e pacote concluídos." -ForegroundColor Green
Write-Host "Executável: $exe" -ForegroundColor Green
Write-Host "ZIP portátil: $Archive" -ForegroundColor Green

if ($Run) {
    Start-Process -FilePath $exe -WorkingDirectory $Output
}
if ($OpenFolder) {
    Invoke-Item $Artifacts
}
