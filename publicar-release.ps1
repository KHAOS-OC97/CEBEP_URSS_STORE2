<#
.SYNOPSIS
  Compila e publica uma Release do CEBEP URSS STORE 2 usando o GitHub CLI.
.DESCRIPTION
  Contingência para quando um runner hospedado do GitHub Actions não iniciar.
  Este script é deliberadamente restrito ao repositório KHAOS-OC97/CEBEP_URSS_STORE2.
.EXAMPLE
  .\publicar-release.ps1 -Version v1.0.1
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)]
    [string]$Version
)

$ErrorActionPreference = "Stop"
$Repository = "KHAOS-OC97/CEBEP_URSS_STORE2"
$ProjectRelative = "src\CEBEP.URSS.Store.Wpf\CEBEP.URSS.Store.Wpf.csproj"
$Runtime = "win-x64"
$Platform = "x64"
$Root = $PSScriptRoot
$Project = Join-Path $Root $ProjectRelative
$Artifacts = Join-Path $Root "artifacts"
$Portable = Join-Path $Artifacts "CEBEP-URSS-Store-win-x64"
$SingleOutput = Join-Path $Artifacts "single-file"
$Zip = Join-Path $Artifacts "CEBEP-URSS-Store-win-x64.zip"
$Exe = Join-Path $Artifacts "CEBEP-URSS-Store-win-x64.exe"
$Checksums = Join-Path $Artifacts "SHA256SUMS.txt"

function Invoke-Native {
    param(
        [Parameter(Mandatory = $true)][string]$File,
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][string]$Description
    )
    & $File @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Description falhou (código $LASTEXITCODE)."
    }
}

function Get-RemoteTagCommit {
    param([string]$Tag)
    $lines = & git -C $Root ls-remote origin "refs/tags/$Tag" "refs/tags/$Tag^{}"
    if ($LASTEXITCODE -ne 0) { throw "Não foi possível consultar a tag remota $Tag." }
    $peeled = $lines | Where-Object { $_ -match "\srefs/tags/$([regex]::Escape($Tag))\^\{\}$" } | Select-Object -First 1
    if ($peeled) { return (($peeled -split "\s+")[0]) }
    $direct = $lines | Where-Object { $_ -match "\srefs/tags/$([regex]::Escape($Tag))$" } | Select-Object -First 1
    if ($direct) { return (($direct -split "\s+")[0]) }
    return $null
}

Write-Host ""
Write-Host "CEBEP | PUBLICADOR DE RELEASE" -ForegroundColor Cyan
Write-Host "Repositório permitido: $Repository" -ForegroundColor DarkGray

if (-not (Test-Path $Project)) { throw "Projeto WPF não encontrado: $Project" }
if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw "Git não está instalado." }
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw ".NET SDK não encontrado. Instale o .NET 8 SDK." }
if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    throw "GitHub CLI (gh) não encontrado. Instale em https://cli.github.com/ e execute gh auth login."
}

$origin = (& git -C $Root remote get-url origin 2>$null)
if ($LASTEXITCODE -ne 0) { throw "Não foi possível ler o remote origin." }
$normalizedOrigin = ($origin.Trim() -replace "\.git$", "").ToLowerInvariant()
$allowedOrigins = @(
    "https://github.com/$($Repository.ToLowerInvariant())",
    "http://github.com/$($Repository.ToLowerInvariant())",
    "git@github.com:$($Repository.ToLowerInvariant())",
    "ssh://git@github.com/$($Repository.ToLowerInvariant())"
)
if ($allowedOrigins -notcontains $normalizedOrigin) {
    throw "Remote origin não corresponde ao repositório autorizado. Encontrado: $origin"
}

if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = Read-Host "Informe a versão (ex.: v1.0.1)"
}
$Version = $Version.Trim()
if ($Version -notmatch '^v\d+\.\d+\.\d+([.-][0-9A-Za-z.-]+)?$') {
    throw "Versão inválida. Use o formato vMAJOR.MINOR.PATCH, por exemplo v1.0.1."
}

Invoke-Native -File "gh" -Arguments @("auth", "status", "--hostname", "github.com") -Description "Autenticação do GitHub CLI"

$gitStatus = & git -C $Root status --porcelain
if ($LASTEXITCODE -ne 0) { throw "Não foi possível verificar o estado do Git." }
if ($gitStatus) {
    throw "Existem alterações locais não commitadas. Faça commit/stash ou limpe a cópia antes de publicar."
}

Write-Host "Atualizando a main..." -ForegroundColor Yellow
Invoke-Native -File "git" -Arguments @("-C", $Root, "fetch", "origin", "+refs/heads/main:refs/remotes/origin/main") -Description "Fetch da main"

$localMain = & git -C $Root branch --list main
if ($LASTEXITCODE -ne 0) { throw "Não foi possível consultar as branches locais." }
$currentBranch = (& git -C $Root branch --show-current).Trim()
if ($currentBranch -ne "main") {
    if ($localMain) {
        Invoke-Native -File "git" -Arguments @("-C", $Root, "switch", "main") -Description "Troca para main"
    }
    else {
        Invoke-Native -File "git" -Arguments @("-C", $Root, "switch", "--track", "-c", "main", "origin/main") -Description "Criação da main local"
    }
}
Invoke-Native -File "git" -Arguments @("-C", $Root, "pull", "--ff-only", "origin", "main") -Description "Atualização da main"

$headCommit = (& git -C $Root rev-parse HEAD).Trim()
$remoteTagCommit = Get-RemoteTagCommit -Tag $Version
if ($remoteTagCommit) {
    if ($remoteTagCommit -ne $headCommit) {
        throw "A tag remota $Version já existe em outro commit ($remoteTagCommit). Não vou sobrescrevê-la."
    }
    Write-Host "Tag remota $Version já aponta para a main atual; vou (re)publicar os arquivos dessa versão." -ForegroundColor Yellow
}
else {
    $localTag = & git -C $Root tag --list $Version
    if ($localTag) {
        $localTagCommit = (& git -C $Root rev-parse "$Version^{commit}").Trim()
        if ($localTagCommit -ne $headCommit) {
            throw "A tag local $Version aponta para outro commit. Não vou movê-la."
        }
    }
    else {
        Invoke-Native -File "git" -Arguments @("-C", $Root, "tag", "-a", $Version, "HEAD", "-m", "CEBEP URSS Store $Version") -Description "Criação da tag"
    }
    Invoke-Native -File "git" -Arguments @("-C", $Root, "push", "origin", "refs/tags/$Version") -Description "Envio da tag"
}

Write-Host "Restaurando dependências..." -ForegroundColor Yellow
Invoke-Native -File "dotnet" -Arguments @("restore", $Project, "--runtime", $Runtime) -Description "Restore"

foreach ($path in @($Portable, $SingleOutput)) {
    if (Test-Path $path) { Remove-Item -LiteralPath $path -Recurse -Force }
}
foreach ($path in @($Zip, $Exe, $Checksums)) {
    if (Test-Path $path) { Remove-Item -LiteralPath $path -Force }
}
New-Item -ItemType Directory -Path $Artifacts -Force | Out-Null

Write-Host "Publicando pacote portátil..." -ForegroundColor Yellow
Invoke-Native -File "dotnet" -Arguments @(
    "publish", $Project, "--configuration", "Release", "--runtime", $Runtime,
    "--self-contained", "true", "--no-restore", "-p:Platform=$Platform",
    "-p:PublishSingleFile=false", "-o", $Portable
) -Description "Publish portátil"

$portableExe = Join-Path $Portable "CEBEP.URSS.Store.Wpf.exe"
if (-not (Test-Path $portableExe)) { throw "O executável do pacote portátil não foi criado." }

@"
CEBEP | URSS Store - Pacote portátil Windows x64

ZIP PORTÁTIL
1. Extraia todo o conteúdo do ZIP para uma pasta.
2. Execute CEBEP.URSS.Store.Wpf.exe.
3. Mantenha todas as DLLs e arquivos junto do executável.

EXECUTÁVEL ÚNICO
O arquivo CEBEP-URSS-Store-win-x64.exe é uma publicação self-contained.

REQUISITOS
- Windows 10 versão 19041 ou superior, ou Windows 11.
- Windows x64.
- Não exige instalação separada do .NET Desktop Runtime.

SEGURANÇA
Esta compilação não possui assinatura Authenticode.
Crie um ponto de restauração e revise operações de limpeza/debloat/otimização.
"@ | Set-Content -LiteralPath (Join-Path $Portable "LEIA-ME.txt") -Encoding UTF8

Compress-Archive -Path (Join-Path $Portable "*") -DestinationPath $Zip -CompressionLevel Optimal -Force
if (-not (Test-Path $Zip)) { throw "O ZIP portátil não foi criado." }

Write-Host "Publicando executável único..." -ForegroundColor Yellow
Invoke-Native -File "dotnet" -Arguments @(
    "publish", $Project, "--configuration", "Release", "--runtime", $Runtime,
    "--self-contained", "true", "--no-restore", "-p:Platform=$Platform",
    "-p:PublishSingleFile=true", "-p:IncludeNativeLibrariesForSelfExtract=true",
    "-p:EnableCompressionInSingleFile=true", "-o", $SingleOutput
) -Description "Publish single-file"

$singleExe = Join-Path $SingleOutput "CEBEP.URSS.Store.Wpf.exe"
if (-not (Test-Path $singleExe)) { throw "O EXE único não foi criado." }
Copy-Item -LiteralPath $singleExe -Destination $Exe -Force

$zipHash = (Get-FileHash -LiteralPath $Zip -Algorithm SHA256).Hash.ToLowerInvariant()
$exeHash = (Get-FileHash -LiteralPath $Exe -Algorithm SHA256).Hash.ToLowerInvariant()
@(
    "$zipHash  $(Split-Path $Zip -Leaf)"
    "$exeHash  $(Split-Path $Exe -Leaf)"
) | Set-Content -LiteralPath $Checksums -Encoding ASCII

Write-Host "Enviando arquivos para a Release $Version..." -ForegroundColor Yellow
$releaseView = & gh release view $Version --repo $Repository 2>$null
$releaseExists = ($LASTEXITCODE -eq 0)
$assets = @($Zip, $Exe, $Checksums)

if ($releaseExists) {
    Invoke-Native -File "gh" -Arguments (@("release", "upload", $Version) + $assets + @("--repo", $Repository, "--clobber")) -Description "Upload dos assets"
}
else {
    $releaseArgs = @("release", "create", $Version) + $assets + @(
        "--repo", $Repository,
        "--title", "CEBEP | URSS Store $Version",
        "--generate-notes"
    )
    if ($Version -match "-") { $releaseArgs += "--prerelease" }
    else { $releaseArgs += "--latest" }
    Invoke-Native -File "gh" -Arguments $releaseArgs -Description "Criação da GitHub Release"
}

Write-Host ""
Write-Host "RELEASE PUBLICADA COM SUCESSO!" -ForegroundColor Green
Write-Host "https://github.com/$Repository/releases/tag/$Version" -ForegroundColor Cyan
Write-Host "ZIP: $Zip"
Write-Host "EXE: $Exe"
Write-Host "SHA256: $Checksums"
