using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Infrastructure;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Runtimes;

public interface IPackageInstallerService
{
    Task<PackageInstallResult> InstallAsync(Package package, string targetPath, IProgress<InstallProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<PackageState> GetPackageStateAsync(Package package, string targetPath);
}

public record InstallProgress(
    string CurrentFile,
    long BytesProcessed,
    long TotalBytes,
    double PercentComplete,
    string Status
);

public sealed class PackageInstallerService : IPackageInstallerService
{
    private readonly ILogger<PackageInstallerService> _logger;
    private readonly IFileOperationsService _fileOps;
    private readonly IDownloadService _downloadService;
    private readonly string _tempRoot;

    public PackageInstallerService(
        ILogger<PackageInstallerService> logger,
        IFileOperationsService fileOps,
        IDownloadService downloadService)
    {
        _logger = logger;
        _fileOps = fileOps;
        _downloadService = downloadService;
        _tempRoot = Path.Combine(Path.GetTempPath(), "CEBEP-URSS-Store");
        Directory.CreateDirectory(_tempRoot);
    }

    public async Task<PackageState> GetPackageStateAsync(Package package, string targetPath)
    {
        if (string.IsNullOrWhiteSpace(targetPath) || !Directory.Exists(targetPath))
            return PackageState.Absent;

        var allVerified = true;
        foreach (var member in package.Members)
        {
            var filePath = GetPackageFilePath(package, member, targetPath);
            if (!await _fileOps.VerifySha256Async(filePath, member.Sha256).ConfigureAwait(false))
            {
                allVerified = false;
                break;
            }
        }

        if (allVerified) return PackageState.Verified;

        var anyExists = package.Members.Any(m => File.Exists(GetPackageFilePath(package, m, targetPath)));
        return anyExists ? PackageState.Incomplete : PackageState.Absent;
    }

    public async Task<PackageInstallResult> InstallAsync(Package package, string targetPath, IProgress<InstallProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var workDir = Path.Combine(_tempRoot, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);

        try
        {
            var stagedFiles = new List<StagedFile>();

            progress?.Report(new InstallProgress("", 0, 0, 0, $"Preparando instalação de {package.Title}..."));

            // Baixar e extrair/validar todos os arquivos
            if (package.Kind == PackageKind.Archive)
            {
                await DownloadAndExtractArchiveAsync(package, workDir, stagedFiles, progress, cancellationToken).ConfigureAwait(false);
            }
            else if (package.Kind == PackageKind.Files)
            {
                await DownloadFilesAsync(package, workDir, stagedFiles, progress, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                throw new NotSupportedException($"Tipo de pacote não suportado: {package.Kind}");
            }

            if (string.IsNullOrWhiteSpace(targetPath) || !Directory.Exists(targetPath))
                throw new DirectoryNotFoundException("Selecione uma pasta de jogo existente antes de instalar runtimes.");

            var targetRoot = Path.GetFullPath(targetPath);
            var targetPrefix = targetRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            // Resolver e validar todos os destinos antes de tocar em qualquer arquivo.
            // Isso bloqueia caminhos absolutos e tentativas de sair da pasta do jogo.
            for (var index = 0; index < stagedFiles.Count; index++)
            {
                var staged = stagedFiles[index];
                if (string.IsNullOrWhiteSpace(staged.RelativePath) || Path.IsPathRooted(staged.RelativePath))
                    throw new InvalidOperationException($"Caminho relativo inválido no pacote: {staged.RelativePath}");

                var destination = Path.GetFullPath(Path.Combine(targetRoot, staged.RelativePath));
                if (!destination.StartsWith(targetPrefix, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"O membro {staged.RelativePath} tenta sair da pasta de jogo selecionada.");

                stagedFiles[index] = staged with { DestinationPath = destination };
            }

            // Verificar conflitos antes de copiar
            var conflicts = new List<string>();
            foreach (var staged in stagedFiles)
            {
                if (File.Exists(staged.DestinationPath))
                {
                    if (!await _fileOps.VerifySha256Async(staged.DestinationPath, staged.ExpectedSha).ConfigureAwait(false))
                        conflicts.Add(staged.RelativePath);
                }
            }

            if (conflicts.Count > 0)
            {
                // Em uma UI real, isso seria uma confirmação do usuário
                // Por enquanto, logamos e continuamos (a cópia fará backup)
                _logger.LogWarning("Conflitos detectados: {Conflicts}", string.Join(", ", conflicts));
            }

            // Copiar todos os arquivos validados
            int installed = 0;
            foreach (var staged in stagedFiles)
            {
                progress?.Report(new InstallProgress(
                    staged.RelativePath,
                    0, 0, 0,
                    $"Instalando {staged.RelativePath}..."
                ));

                await _fileOps.SafeCopyAsync(
                    staged.SourcePath,
                    staged.DestinationPath,
                    staged.ExpectedSha,
                    targetPath,
                    cancellationToken
                ).ConfigureAwait(false);
                installed++;
            }

            progress?.Report(new InstallProgress("", 0, 0, 100, "Instalação concluída"));

            _logger.LogInformation("Package {PackageId} installed successfully: {Count} files", package.Id, installed);

            return new PackageInstallResult(true, "Instalação concluída e arquivos verificados.", installed, PackageState.Verified);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to install package {PackageId}", package.Id);
            return new PackageInstallResult(false, ex.Message, 0, PackageState.Absent);
        }
        finally
        {
            try { Directory.Delete(workDir, true); } catch { }
        }
    }

    private async Task DownloadAndExtractArchiveAsync(Package package, string workDir, List<StagedFile> stagedFiles, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        var archivePath = Path.Combine(workDir, "package.download");

        // Download
        await _downloadService.DownloadFileAsync(package.Url, archivePath, package.Title, p =>
        {
            progress?.Report(new InstallProgress(
                "Baixando pacote",
                p.BytesReceived,
                p.TotalBytes,
                p.PercentComplete,
                $"Baixando {package.Title}: {p.BytesReceived / 1024.0 / 1024.0:N1} / {p.TotalBytes / 1024.0 / 1024.0:N1} MB"
            ));
        }, cancellationToken).ConfigureAwait(false);

        // Verificar hash do arquivo se fornecido
        if (!string.IsNullOrWhiteSpace(package.ArchiveSha))
        {
            progress?.Report(new InstallProgress("", 0, 0, 100, "Verificando hash do pacote..."));
            if (!await _fileOps.VerifySha256Async(archivePath, package.ArchiveSha).ConfigureAwait(false))
                throw new InvalidOperationException("Hash SHA-256 do pacote não corresponde ao catálogo. Nada foi instalado.");
        }

        // Extrair e validar cada membro
        using var zip = ZipFile.OpenRead(archivePath);
        foreach (var member in package.Members)
        {
            progress?.Report(new InstallProgress(
                member.Name,
                0, 0, 0,
                $"Extraindo e verificando {member.Name}..."
            ));

            var entry = zip.GetEntry(member.Entry);
            if (entry == null)
                throw new InvalidOperationException($"O arquivo {member.Entry} não foi encontrado no pacote.");

            if (entry.Length > 500L * 1024 * 1024)
                throw new InvalidOperationException($"O arquivo {member.Name} excede o limite de 500 MB por componente.");

            var tempMember = Path.Combine(workDir, Guid.NewGuid().ToString("N") + ".part");
            using (var sourceStream = entry.Open())
            using (var destStream = File.Create(tempMember))
            {
                await sourceStream.CopyToAsync(destStream, cancellationToken).ConfigureAwait(false);
            }

            if (!await _fileOps.VerifySha256Async(tempMember, member.Sha256).ConfigureAwait(false))
                throw new InvalidOperationException($"Falha de integridade SHA-256: {member.Name}. Nenhum arquivo deste pacote foi instalado.");

            var relative = string.IsNullOrWhiteSpace(package.Folder) ? member.Name : Path.Combine(package.Folder, member.Name);
            var destination = relative; // O caminho absoluto final é validado em InstallAsync.

            stagedFiles.Add(new StagedFile
            {
                SourcePath = tempMember,
                DestinationPath = destination, // Convertido para caminho absoluto e validado em InstallAsync.
                ExpectedSha = member.Sha256,
                RelativePath = relative
            });
        }
    }

    private async Task DownloadFilesAsync(Package package, string workDir, List<StagedFile> stagedFiles, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        foreach (var member in package.Members)
        {
            var fileUrl = package.Base.TrimEnd('/') + '/' + member.Name.Replace('\\', '/');
            var tempMember = Path.Combine(workDir, Guid.NewGuid().ToString("N") + ".part");

            await _downloadService.DownloadFileAsync(fileUrl, tempMember, member.Name, p =>
            {
                progress?.Report(new InstallProgress(
                    member.Name,
                    p.BytesReceived,
                    p.TotalBytes,
                    p.PercentComplete,
                    $"Baixando {member.Name}: {p.BytesReceived / 1024.0 / 1024.0:N1} MB"
                ));
            }, cancellationToken).ConfigureAwait(false);

            if (!await _fileOps.VerifySha256Async(tempMember, member.Sha256).ConfigureAwait(false))
                throw new InvalidOperationException($"Falha de integridade SHA-256: {member.Name}. Nenhum arquivo deste pacote foi instalado.");

            var relative = string.IsNullOrWhiteSpace(package.Folder) ? member.Name : Path.Combine(package.Folder, member.Name);
            stagedFiles.Add(new StagedFile
            {
                SourcePath = tempMember,
                DestinationPath = relative, // Convertido para caminho absoluto e validado em InstallAsync.
                ExpectedSha = member.Sha256,
                RelativePath = relative
            });
        }
    }

    private string GetPackageFilePath(Package package, PackageMember member, string targetPath)
    {
        var relative = string.IsNullOrWhiteSpace(package.Folder) ? member.Name : Path.Combine(package.Folder, member.Name);
        return Path.Combine(targetPath, relative);
    }

    private record StagedFile
    {
        public string SourcePath { get; init; } = "";
        public string DestinationPath { get; init; } = "";
        public string ExpectedSha { get; init; } = "";
        public string RelativePath { get; init; } = "";
    }
}