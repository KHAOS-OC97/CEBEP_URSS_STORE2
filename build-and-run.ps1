<#
.SYNOPSIS
  Compila, publica e empacota o CEBEP URSS Store para Windows x64.
.DESCRIPTION
  Gera uma publicação self-contained em artifacts\CEBEP-URSS-Store-win-x64,
  um ZIP portátil e um executável único self-contained para distribuição.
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
$SingleFileOutput = Join-Path $Artifacts "single-file"
$SingleExecutable = Join-Path $Artifacts "CEBEP-URSS-Store-win-x64.exe"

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
foreach ($path in @($Output, $SingleFileOutput)) {
    if (Test-Path $path) {
        Remove-Item $path -Recurse -Force
    }
}
foreach ($path in @($Archive, $SingleExecutable)) {
    if (Test-Path $path) {
        Remove-Item $path -Force
    }
}
New-Item -ItemType Directory -Path $Output -Force | Out-Null

$selfContained = if ($FrameworkDependent) { "false" } else { "true" }

Write-Host "Restaurando, compilando e publicando pacote portátil..." -ForegroundColor Yellow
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
Assert-LastExitCode "Publicação do pacote portátil"

$exe = Join-Path $Output "CEBEP.URSS.Store.Wpf.exe"
if (-not (Test-Path $exe)) {
    throw "A publicação não gerou o executável esperado: $exe"
}

$portableReadme = Join-Path $Output "LEIA-ME.txt"
@"
CEBEP | URSS Store - Pacote portátil Windows x64

OPÇÃO 1 - ZIP PORTÁTIL
1. Extraia todos os arquivos desta pasta/ZIP para um diretório.
2. Execute CEBEP.URSS.Store.Wpf.exe.
3. Não mova o EXE isoladamente: mantenha os arquivos e DLLs ao lado dele.

OPÇÃO 2 - EXECUTÁVEL ÚNICO
O arquivo CEBEP-URSS-Store-win-x64.exe, gerado na pasta artifacts,
é uma publicação self-contained para execução como arquivo único.

REQUISITOS
- Windows 10 versão 19041 ou superior, ou Windows 11.
- Arquitetura x64.
- A publicação self-contained não exige instalação separada do .NET Desktop Runtime.

OBSERVAÇÃO
Esta é uma compilação de teste. Revise as operações antes de aplicar limpeza,
debloat ou otimizações que alterem o Windows. O pacote ainda não possui
assinatura Authenticode de distribuição.
"@ | Set-Content -LiteralPath $portableReadme -Encoding UTF8

if (-not $FrameworkDependent) {
    Write-Host "Gerando executável único self-contained..." -ForegroundColor Yellow
    $singleFileArgs = @(
        "publish", $Project,
        "--configuration", "Release",
        "--runtime", "win-x64",
        "--self-contained", "true",
        "-p:Platform=x64",
        "-p:PublishSingleFile=true",
        "-p:IncludeNativeLibrariesForSelfExtract=true",
        "-p:EnableCompressionInSingleFile=true",
        "-o", $SingleFileOutput
    )
    & dotnet @singleFileArgs
    Assert-LastExitCode "Publicação do executável único"

    $singleExeSource = Join-Path $SingleFileOutput "CEBEP.URSS.Store.Wpf.exe"
    if (-not (Test-Path $singleExeSource)) {
        throw "A publicação não gerou o executável único esperado: $singleExeSource"
    }
    Copy-Item -LiteralPath $singleExeSource -Destination $SingleExecutable -Force
}
else {
    Write-Warning "Modo FrameworkDependent: o executável único self-contained não será gerado."
}

Write-Host "Criando pacote ZIP portátil..." -ForegroundColor Yellow
Compress-Archive -Path (Join-Path $Output "*") -DestinationPath $Archive -CompressionLevel Optimal -Force
if (-not (Test-Path $Archive)) {
    throw "O pacote ZIP não foi criado: $Archive"
}

Write-Host ""
Write-Host "Build e pacote concluídos." -ForegroundColor Green
Write-Host "Pasta completa: $Output" -ForegroundColor Green
Write-Host "ZIP portátil: $Archive" -ForegroundColor Green
if (Test-Path $SingleExecutable) {
    Write-Host "Executável único: $SingleExecutable" -ForegroundColor Green
}

if ($Run) {
    Start-Process -FilePath $exe -WorkingDirectory $Output
}
if ($OpenFolder) {
    Invoke-Item $Artifacts
}
