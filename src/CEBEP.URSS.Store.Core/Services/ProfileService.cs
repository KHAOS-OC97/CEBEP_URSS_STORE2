using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Services;

public interface IProfileService
{
    Task<IReadOnlyList<string>> GetProfileAsync(string targetPath);
    Task SaveProfileAsync(string targetPath, IReadOnlyList<string> packageIds);
    Task<bool> ReinstallProfileAsync(string targetPath, Func<string, Task<bool>> installFunc);
}

public sealed class ProfileService : IProfileService
{
    private readonly ILogger<ProfileService> _logger;
    private readonly string _appDataPath;

    public ProfileService(ILogger<ProfileService> logger)
    {
        _logger = logger;
        _appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CEBEP", "URSS Store");
        Directory.CreateDirectory(_appDataPath);
    }

    public Task<IReadOnlyList<string>> GetProfileAsync(string targetPath)
    {
        if (string.IsNullOrWhiteSpace(targetPath)) return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

        var profileFile = GetProfileFile(targetPath);
        if (!File.Exists(profileFile)) return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

        try
        {
            var json = File.ReadAllText(profileFile);
            var ids = JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            return Task.FromResult<IReadOnlyList<string>>(ids);
        }
        catch
        {
            return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
        }
    }

    public Task SaveProfileAsync(string targetPath, IReadOnlyList<string> packageIds)
    {
        if (string.IsNullOrWhiteSpace(targetPath)) return Task.CompletedTask;

        var profileFile = GetProfileFile(targetPath);
        try
        {
            var json = JsonSerializer.Serialize(packageIds.Distinct().ToList(), new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(profileFile, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save profile for {Path}", targetPath);
        }
        return Task.CompletedTask;
    }

    public async Task<bool> ReinstallProfileAsync(string targetPath, Func<string, Task<bool>> installFunc)
    {
        var ids = await GetProfileAsync(targetPath);
        if (ids.Count == 0) return false;

        foreach (var id in ids)
        {
            try
            {
                await installFunc(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reinstall package {Id} for profile", id);
            }
        }
        return true;
    }

    private string GetProfileFile(string targetPath)
    {
        var safeName = string.Join("_", targetPath.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(_appDataPath, $"perfil_{safeName}.json");
    }
}