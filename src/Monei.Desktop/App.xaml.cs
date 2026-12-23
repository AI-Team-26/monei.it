using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Monei.Core.Configuration;
using Monei.Core.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Monei.Core.Data;
using Monei.Core.Entities;
using Monei.Core.Repositories;

namespace Monei.Desktop;

public partial class App : Application
{
    private readonly IHost _host;
    private AppLogger? _logger;

    public App()
    {
        _host = CreateHostBuilder().Build();
        ConfigureServices(_host.Services);
    }

    private static IHostBuilder CreateHostBuilder()
    {
        var basePath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppDomain.CurrentDomain.BaseDirectory;

        return Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration(config =>
            {
                config.SetBasePath(basePath);
                config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            })
            .ConfigureServices((context, services) =>
            {
                ConfigureServices(services, context.Configuration);
            });
    }

    private static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        var sqlServerSettings = configuration.GetSection(SqlServerSettings.SectionName).Get<SqlServerSettings>()
            ?? new SqlServerSettings();

        // DbContext is not thread-safe, so repositories create a fresh
        // short-lived context for each method through this factory.
        services.AddDbContextFactory<MoneiDbContext>(options => options.UseSqlServer(sqlServerSettings.ConnectionString));

        services.AddSingleton<AppLogger>();
        services.AddTransient<IRegistryEntryRepository, RegistryEntryRepository>();
        services.AddTransient<IRepository<Category, int>, CategoryRepository>();
        services.AddTransient<IRepository<Subcategory, int>, SubcategoryRepository>();
        services.AddTransient<MainWindow>();
        services.AddTransient<MainWindowViewModel>();
    }

    private static void ConfigureServices(IServiceProvider serviceProvider)
    {
        Ioc.Default.ConfigureServices(serviceProvider);
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        // Wire unhandled exception handlers before starting the app.
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;

        await _host.StartAsync();

        _logger = _host.Services.GetRequiredService<AppLogger>();
        _logger.WriteStartupInfo();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();

        base.OnStartup(e);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        AppDomain.CurrentDomain.UnhandledException -= OnAppDomainUnhandledException;
        DispatcherUnhandledException -= OnDispatcherUnhandledException;

        await _host.StopAsync();
        _host.Dispose();
        _logger?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            _logger?.WriteError("Unhandled UI thread exception", e.Exception);
        }
        catch
        {
            // Ignore logging failures during crash.
        }

        e.Handled = true;
    }

    private void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            try
            {
                _logger?.WriteError("Unhandled application exception", ex);
            }
            catch
            {
                // Ignore logging failures during crash.
            }
        }
    }
}