using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Windows;
using CEBEP.URSS.Store.Core.Extensions;
using CEBEP.URSS.Store.Wpf.ViewModels;
using CEBEP.URSS.Store.Wpf.Services;
using CEBEP.URSS.Store.Wpf.Views;

namespace CEBEP.URSS.Store.Wpf;

public partial class App : Application
{
    public static IHost? Host { get; private set; }
    public static IServiceProvider? Services => Host?.Services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Build host
        Host = Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                // Core services
                services.AddCebepCore();

                // UI services
                services.AddSingleton<INavigationService, NavigationService>();
                services.AddSingleton<IThemeService, ThemeService>();
                services.AddSingleton<ILocalizationService, LocalizationService>();
                services.AddSingleton<IDialogService, DialogService>();

                // ViewModels
                services.AddSingleton<MainViewModel>();
                services.AddTransient<HomeViewModel>();
                services.AddTransient<RuntimesViewModel>();
                services.AddTransient<EssentialsViewModel>();
                services.AddTransient<CleanupViewModel>();
                services.AddTransient<OptimizeViewModel>();
                services.AddTransient<DebloatViewModel>();
                services.AddTransient<MonitorViewModel>();
                services.AddTransient<GamesViewModel>();
                services.AddTransient<ToolsViewModel>();
            })
            .Build();

        // Initialize services
        var themeService = Host.Services.GetRequiredService<IThemeService>();
        themeService.Initialize();

        var localizationService = Host.Services.GetRequiredService<ILocalizationService>();
        localizationService.Initialize();

        // Create main window
        var window = new MainWindow();
        window.Show();
    }
    
    protected override void OnExit(ExitEventArgs e)
    {
        Host?.Dispose();
        Host = null;
        base.OnExit(e);
    }
}