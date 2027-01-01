using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Windows;
using CEBEP.URSS.Store.Core.Extensions;
using CEBEP.URSS.Store.Wpf.ViewModels;
using CEBEP.URSS.Store.Wpf.Views;

namespace CEBEP.URSS.Store.Wpf;

public partial class App : Application
{
    public static IHost? Host { get; private set; }
    public static IServiceProvider? Services => Host?.Services;

    protected override void OnStartup(StartupEventArgs e)
    {
        Host = Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                services.AddCebepCore();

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

                // Views
                services.AddSingleton<MainWindow>();
                services.AddTransient<HomeView>();
                services.AddTransient<RuntimesView>();
                services.AddTransient<EssentialsView>();
                services.AddTransient<CleanupView>();
                services.AddTransient<OptimizeView>();
                services.AddTransient<DebloatView>();
                services.AddTransient<MonitorView>();
                services.AddTransient<GamesView>();
                services.AddTransient<ToolsView>();
            })
            .ConfigureLogging(builder =>
            {
                builder.AddDebug();
                builder.AddConsole();
            })
            .Build();

        var mainWindow = Host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Host?.Dispose();
        base.OnExit(e);
    }
}