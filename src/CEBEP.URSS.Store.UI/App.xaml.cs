using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using CEBEP.URSS.Store.Core.Extensions;
using CEBEP.URSS.Store.UI.ViewModels;
using CEBEP.URSS.Store.UI.Services;

namespace CEBEP.URSS.Store.UI;

public partial class App : Application
{
    public static IHost? Host { get; private set; }
    public static IServiceProvider? Services => Host?.Services;
    public static MainViewModel? MainViewModel => Services?.GetService<MainViewModel>();

    public App()
    {
        InitializeComponent();
        UnhandledException += App_UnhandledException;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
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
                services.AddSingleton<IToastService, ToastService>();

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
        window.Activate();
    }

    private void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        var logger = Services?.GetService<ILogger<App>>();
        logger?.LogCritical(e.Exception, "Unhandled exception");
        e.Handled = true;
    }
}