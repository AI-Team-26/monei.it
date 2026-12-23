using System.IO;
using System.Reflection;
using System.Windows;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Monei.Core.Configuration;
using Microsoft.EntityFrameworkCore;
using Monei.Core.Data;
using Monei.Core.Entities;
using Monei.Core.Diagnostics;
using Monei.Core.Repositories;

namespace Monei.Desktop;

public partial class App : Application
{
    private readonly IHost _host;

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

        services.AddTransient<IRegistryEntryRepository, RegistryEntryRepository>();
        services.AddTransient<IRepository<Category, int>, CategoryRepository>();
        services.AddTransient<IRepository<Subcategory, int>, SubcategoryRepository>();
        services.AddSingleton(FileErrorLogger.CreateDefault());
        services.AddTransient<MainWindow>();
        services.AddTransient<MainWindowViewModel>();
    }

    private static void ConfigureServices(IServiceProvider serviceProvider)
    {
        Ioc.Default.ConfigureServices(serviceProvider);
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        var errorLogger = _host.Services.GetRequiredService<FileErrorLogger>();
        errorLogger.LogStartup(Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "1.0.0");
        DispatcherUnhandledException += (_, args) =>
        {
            var logFilePath = errorLogger.LogError("Unhandled exception", args.Exception);
            args.Handled = true;
            new ErrorDialog("Unhandled exception", args.Exception.ToString(), logFilePath).ShowDialog();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                errorLogger.LogError("Unhandled exception", ex);
            }
        };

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