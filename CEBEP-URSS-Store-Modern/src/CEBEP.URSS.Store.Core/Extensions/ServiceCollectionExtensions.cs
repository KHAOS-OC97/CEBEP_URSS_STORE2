using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using CEBEP.URSS.Store.Core.Infrastructure;
using CEBEP.URSS.Store.Core.Runtimes;
using CEBEP.URSS.Store.Core.Services;
using CEBEP.URSS.Store.Core.Cleanup;
using CEBEP.URSS.Store.Core.Optimize;
using CEBEP.URSS.Store.Core.Debloat;
using CEBEP.URSS.Store.Core.Essentials;
using CEBEP.URSS.Store.Core.Tools;
using CEBEP.URSS.Store.Core.Monitor;
using CEBEP.URSS.Store.Core.Security;

namespace CEBEP.URSS.Store.Core.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCebepCore(this IServiceCollection services)
    {
        // Core infrastructure
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IFileOperationsService, FileOperationsService>();
        services.AddHttpClient<IDownloadService, DownloadService>();

        // Services
        services.AddSingleton<IPackageInstallerService, PackageInstallerService>();
        services.AddSingleton<IHardwareDetectionService, HardwareDetectionService>();
        services.AddSingleton<ICleanupService, CleanupService>();
        services.AddSingleton<IOptimizationService, OptimizationService>();
        services.AddSingleton<IDebloatService, DebloatService>();
        services.AddSingleton<IEssentialInstallerService, EssentialInstallerService>();
        services.AddSingleton<IToolsService, ToolsService>();
        services.AddSingleton<IMonitorService, MonitorService>();
        services.AddSingleton<IProfileService, ProfileService>();
        services.AddSingleton<IUpdateSecurityService, UpdateSecurityService>();

        // Logging
        services.AddLogging(builder =>
        {
            builder.AddDebug();
            builder.AddConsole();
        });

        return services;
    }
}