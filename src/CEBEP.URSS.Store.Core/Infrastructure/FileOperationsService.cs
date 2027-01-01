using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Infrastructure;

public interface IFileOperationsService
{
    Task<string> ComputeSha256Async(string filePath, CancellationToken cancellationToken = default);
    Task<bool> VerifySha256Async(string filePath, string expectedHash, CancellationToken cancellationToken = default);
    Task<long> GetDirectorySizeAsync(string path, CancellationToken cancellationToken = default);
    Task CleanDirectoryAsync(string path, CancellationToken cancellationToken = default);
    Task<bool> SafeCopyAsync(string source, string destination, string expectedHash, string targetRoot, CancellationToken cancellationToken = default);
    string GetFullPath(string path);
    bool IsPathSafe(string path, string targetRoot);
    void AssertNoReparsePoint(string path, string boundary);
    string FormatBytes(long bytes);
}

public sealed class FileOperationsService : IFileOperationsService
{
    private readonly ILogger<FileOperationsService> _logger;
    private readonly string[] _protectedRoots;

    public FileOperationsService(ILogger<FileOperationsService> logger)
    {
        _logger = logger;
        _protectedRoots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        };
    }

    public async Task<string> ComputeSha256Async(string filePath, CancellationToken cancellationToken = default)
    {
        using var sha256 = SHA256.Create();
        using var stream = File.OpenRead(filePath);
        var hash = await sha256.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public async Task<bool> VerifySha256Async(string filePath, string expectedHash, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath)) return false;
        var actual = await ComputeSha256Async(filePath, cancellationToken);
        return actual.Equals(expectedHash, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<long> GetDirectorySizeAsync(string path, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(path)) return 0;

        long total = 0;
        try
        {
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var fi = new FileInfo(file);
                    if ((fi.Attributes & FileAttributes.ReparsePoint) == 0)
                        total += fi.Length;
                }
                catch { }
            }
        }
        catch { }
        return total;
    }

    public async Task CleanDirectoryAsync(string path, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(path)) return;

        try
        {
            var rootItem = new DirectoryInfo(path);
            if ((rootItem.Attributes & FileAttributes.ReparsePoint) != 0) return;

            foreach (var item in rootItem.EnumerateFileSystemInfos())
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    if ((item.Attributes & FileAttributes.ReparsePoint) != 0) continue;

                    if (item is DirectoryInfo dir)
                    {
                        await CleanDirectoryAsync(dir.FullName, cancellationToken);
                        try { dir.Delete(true); } catch { }
                    }
                    else
                    {
                        try { File.Delete(item.FullName); } catch { }
                    }
                }
                catch { }
            }
        }
        catch { }
    }

    public async Task<bool> SafeCopyAsync(string source, string destination, string expectedHash, string targetRoot, CancellationToken cancellationToken = default)
    {
        if (!await VerifySha256Async(source, expectedHash, cancellationToken))
        {
            throw new InvalidOperationException($"Falha de integridade SHA-256: {Path.GetFileName(source)}. O arquivo não será instalado.");
        }

        AssertNoReparsePoint(destination, targetRoot);

        var parent = Path.GetDirectoryName(destination);
        if (!string.IsNullOrEmpty(parent))
            Directory.CreateDirectory(parent);

        if (File.Exists(destination))
        {
            if (await VerifySha256Async(destination, expectedHash, cancellationToken))
                return true; // Já está correto

            // Backup do arquivo existente
            var backupRoot = Path.Combine(targetRoot, ".cebep-backups", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            var targetFull = GetFullPath(targetRoot).TrimEnd(Path.DirectorySeparatorChar);
            var destFull = GetFullPath(destination);

            if (!destFull.StartsWith(targetFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("O caminho de backup está fora da pasta de destino selecionada.");

            var relative = destFull.Substring(targetFull.Length).TrimStart(Path.DirectorySeparatorChar);
            var backupPath = Path.Combine(backupRoot, relative);
            AssertNoReparsePoint(backupPath, targetRoot);

            Directory.CreateDirectory(Path.GetDirectoryName(backupPath)!);
            File.Copy(destination, backupPath, true);
        }

        File.Copy(source, destination, true);

        if (!await VerifySha256Async(destination, expectedHash, cancellationToken))
            throw new InvalidOperationException($"A verificação após a cópia falhou: {Path.GetFileName(destination)}");

        return true;
    }

    public string GetFullPath(string path)
    {
        return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
    }

    public bool IsPathSafe(string path, string targetRoot)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;

        var full = GetFullPath(path);
        var root = Path.GetPathRoot(full)?.TrimEnd(Path.DirectorySeparatorChar);

        if (full.Equals(root, StringComparison.OrdinalIgnoreCase))
            return false; // Raiz de unidade não permitida

        var windows = GetFullPath(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
        if (full.Equals(windows, StringComparison.OrdinalIgnoreCase) ||
            full.StartsWith(windows + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return false;

        foreach (var protectedRoot in _protectedRoots)
        {
            var pr = GetFullPath(protectedRoot);
            if (full.Equals(pr, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        // Verifica se está dentro do targetRoot
        var targetFull = GetFullPath(targetRoot);
        return full.StartsWith(targetFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    public void AssertNoReparsePoint(string path, string boundary)
    {
        var boundaryFull = GetFullPath(boundary);
        var current = GetFullPath(path);

        if (!current.StartsWith(boundaryFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("O caminho solicitado está fora da pasta-alvo selecionada.");

        while (current.StartsWith(boundaryFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            if (File.Exists(current) || Directory.Exists(current))
            {
                var attrs = File.GetAttributes(current);
                if ((attrs & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException($"O CEBEP não grava através de links simbólicos/junctions: {current}");
            }

            var parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent) || parent == current) break;
            current = parent;
        }

        if (Directory.Exists(boundaryFull))
        {
            var rootAttrs = File.GetAttributes(boundaryFull);
            if ((rootAttrs & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("A pasta-alvo é um link/junction. Selecione o caminho físico da pasta.");
        }
    }

    public string FormatBytes(long bytes)
    {
        if (bytes >= 1L << 30) return $"{bytes / (double)(1L << 30):N2} GB";
        if (bytes >= 1L << 20) return $"{bytes / (double)(1L << 20):N1} MB";
        if (bytes >= 1L << 10) return $"{bytes / (double)(1L << 10):N1} KB";
        return $"{bytes} bytes";
    }
}