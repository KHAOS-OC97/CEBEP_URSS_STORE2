using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using CEBEP.URSS.Store.Core.Infrastructure;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Cleanup;

public interface ICleanupService
{
    Task<IReadOnlyList<CleanupTarget>> GetTargetsAsync();
    Task<CleanupResult> CleanAsync(string targetId, CancellationToken cancellationToken = default);
    Task<CleanupResult> CleanAllAsync(IProgress<CleanupProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<long> GetRecycleBinSizeAsync();
    Task EmptyRecycleBinAsync();
}

public record CleanupProgress(string CurrentTarget, long BytesFreed, int TargetsCompleted, int TotalTargets);

public sealed class CleanupService : ICleanupService
{
    private readonly ILogger<CleanupService> _logger;
    private readonly IFileOperationsService _fileOps;

    public CleanupService(ILogger<CleanupService> logger, IFileOperationsService fileOps)
    {
        _logger = logger;
        _fileOps = fileOps;
    }

    public Task<IReadOnlyList<CleanupTarget>> GetTargetsAsync()
    {
        var targets = new List<CleanupTarget>(CleanupCatalog.DefaultTargets);

        // Adicionar caches de navegadores dinamicamente
        var chromePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\User Data\Default\Cache");
        if (Directory.Exists(chromePath))
        {
            targets.Add(new CleanupTarget("chrome", "Cache do Chrome", chromePath,
                "Cache do perfil principal. Feche o navegador antes.", "Os sites serão baixados novamente quando visitados."));
        }

        var edgePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\User Data\Default\Cache");
        if (Directory.Exists(edgePath))
        {
            targets.Add(new CleanupTarget("edge", "Cache do Edge", edgePath,
                "Cache do perfil principal. Feche o navegador antes.", "Os sites serão baixados novamente quando visitados."));
        }

        return Task.FromResult<IReadOnlyList<CleanupTarget>>(targets);
    }

    public async Task<CleanupResult> CleanAsync(string targetId, CancellationToken cancellationToken = default)
    {
        var targets = await GetTargetsAsync();
        var target = targets.FirstOrDefault(t => t.Id == targetId);
        if (target == null)
            return new CleanupResult(false, "Alvo não encontrado", 0, 0, 0);

        return await CleanTargetAsync(target, cancellationToken);
    }

    public async Task<CleanupResult> CleanAllAsync(IProgress<CleanupProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var targets = await GetTargetsAsync();
        long totalBytes = 0;
        long totalFiles = 0;
        long totalSkipped = 0;
        int completed = 0;

        // Lixeira primeiro
        try
        {
            var recycleSize = await GetRecycleBinSizeAsync();
            if (recycleSize > 0)
            {
                await EmptyRecycleBinAsync();
                totalBytes += recycleSize;
                _logger.LogInformation("Lixeira esvaziada: {Size}", recycleSize);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to empty recycle bin");
        }

        foreach (var target in targets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new CleanupProgress(target.Title, totalBytes, completed, targets.Count));

            var result = await CleanTargetAsync(target, cancellationToken);
            totalFiles += result.FilesDeleted;
            totalBytes += result.BytesFreed;
            totalSkipped += result.Skipped;
            completed++;
        }

        progress?.Report(new CleanupProgress("Concluído", totalBytes, completed, targets.Count));

        return new CleanupResult(true, $"Limpeza concluída. {totalFiles} arquivos, {_fileOps.FormatBytes(totalBytes)} liberados.", totalFiles, totalBytes, totalSkipped);
    }

    private async Task<CleanupResult> CleanTargetAsync(CleanupTarget target, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(target.Path))
            return new CleanupResult(true, "Pasta não existe", 0, 0, 0);

        long filesBefore = 0;
        long bytesBefore = 0;

        try
        {
            foreach (var file in Directory.EnumerateFiles(target.Path, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var fi = new FileInfo(file);
                    if ((fi.Attributes & FileAttributes.ReparsePoint) == 0)
                    {
                        filesBefore++;
                        bytesBefore += fi.Length;
                    }
                }
                catch { }
            }
        }
        catch { }

        await _fileOps.CleanDirectoryAsync(target.Path, cancellationToken);

        long filesAfter = 0;
        long bytesAfter = 0;
        try
        {
            foreach (var file in Directory.EnumerateFiles(target.Path, "*", SearchOption.AllDirectories))
            {
                try
                {
                    var fi = new FileInfo(file);
                    if ((fi.Attributes & FileAttributes.ReparsePoint) == 0)
                    {
                        filesAfter++;
                        bytesAfter += fi.Length;
                    }
                }
                catch { }
            }
        }
        catch { }

        var filesDeleted = filesBefore - filesAfter;
        var bytesFreed = bytesBefore - bytesAfter;

        return new CleanupResult(true, $"{target.Title}: {filesDeleted} arquivos, {_fileOps.FormatBytes(bytesFreed)} liberados", filesDeleted, bytesFreed, 0);
    }

    public Task<long> GetRecycleBinSizeAsync()
    {
        try
        {
            var shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!);
            var recycleBin = shell.GetType().InvokeMember("NameSpace", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { 10 });
            long total = 0;
            var items = recycleBin.GetType().InvokeMember("Items", System.Reflection.BindingFlags.InvokeMethod, null, recycleBin, null);
            foreach (var item in (System.Collections.IEnumerable)items)
            {
                total += Convert.ToInt64(item.GetType().InvokeMember("Size", System.Reflection.BindingFlags.GetProperty, null, item, null));
            }
            return Task.FromResult(total);
        }
        catch
        {
            return Task.FromResult(0L);
        }
    }

    public Task EmptyRecycleBinAsync()
    {
        try
        {
            var shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!);
            var recycleBin = shell.GetType().InvokeMember("NameSpace", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { 10 });
            recycleBin.GetType().InvokeMember("InvokeVerb", System.Reflection.BindingFlags.InvokeMethod, null, recycleBin, new object[] { "Empty" });
        }
        catch
        {
            // Fallback para Clear-RecycleBin se disponível
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -Command \"Clear-RecycleBin -Force -ErrorAction Stop\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                })?.WaitForExit();
            }
            catch { }
        }
        return Task.CompletedTask;
    }
}