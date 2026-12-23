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
    private readonly IErrorLogger errorLogger;

    public App()
    {
        _host = CreateHostBuilder().Build();
        ConfigureServices(_host.Services);
        errorLogger = _host.Services.GetRequiredService<IErrorLogger>();

        // Log crashes that would otherwise disappear with the process.
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Show the crash text so the user can copy it; the log file keeps a copy either way.
        var logPath = errorLogger.LogFailure("Unhandled UI exception", e.Exception);
        e.Handled = true;
        new ErrorDialog(new OperationFailure("Unhandled UI exception", e.Exception, logPath)).ShowDialog();
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.IsTerminating && e.ExceptionObject is Exception ex)
        {
            errorLogger.LogFailure("Fatal unhandled exception", ex);
        }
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

        services.AddTransient<IRegistryEntryRepository, RegistryEntryRepository>();
        services.AddTransient<IRepository<Category, int>, CategoryRepository>();
        services.AddTransient<IRepository<Subcategory, int>, SubcategoryRepository>();
        services.AddSingleton<IErrorLogger>(_ => new FileErrorLogger());

        services.AddTransient<MainWindow>();
        services.AddTransient<MainWindowViewModel>();
    }

    private static void ConfigureServices(IServiceProvider serviceProvider)
    {
        Ioc.Default.ConfigureServices(serviceProvider);
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        errorLogger.LogStartup();

        await _host.StartAsync();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();

        base.OnStartup(e);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await _host.StopAsync();
        _host.Dispose();
        base.OnExit(e);
    }
}