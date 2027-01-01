<#
.SYNOPSIS
  Compila e publica o CEBEP URSS Store para Windows x64.
.DESCRIPTION
  Usa a pasta deste script como raiz do repositório. Gera uma publicação
  self-contained em artifacts\CEBEP-URSS-Store-win-x64.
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
$Output = Join-Path $ProjectRoot "artifacts\CEBEP-URSS-Store-win-x64"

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

if (Test-Path $Output) {
    Remove-Item $Output -Recurse -Force
}
New-Item -ItemType Directory -Path $Output -Force | Out-Null

$selfContained = if ($FrameworkDependent) { "false" } else { "true" }

Write-Host "Restaurando e compilando..." -ForegroundColor Yellow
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

Write-Host ""
Write-Host "Build concluído." -ForegroundColor Green
Write-Host "Executável: $exe" -ForegroundColor Green

if ($Run) {
    Start-Process -FilePath $exe -WorkingDirectory $Output
}
if ($OpenFolder) {
    Invoke-Item $Output
}
