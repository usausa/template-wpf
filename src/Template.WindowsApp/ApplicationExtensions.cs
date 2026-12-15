namespace Template.WindowsApp;

using System.Net.Http.Headers;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Text.Unicode;

using BunnyTail.DependencyInjection;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Rester;

using Serilog;

using Smart.Data;
using Smart.Data.Accessor.Attributes;

using Template.WindowsApp.Components;
using Template.WindowsApp.Extender;
using Template.WindowsApp.Services;
using Template.WindowsApp.Settings;
using Template.WindowsApp.Shell;
using Template.WindowsApp.Views;

public static partial class ApplicationExtensions
{
    //--------------------------------------------------------------------------------
    // Container
    //--------------------------------------------------------------------------------

    public static IHostApplicationBuilder ConfigureContainer(this IHostApplicationBuilder builder)
    {
        builder.ConfigureContainer(new GeneratedServiceProviderFactory(static options => options.TrackTransientDisposables = false));

        return builder;
    }

    //--------------------------------------------------------------------------------
    // Logging
    //--------------------------------------------------------------------------------

    public static IHostApplicationBuilder ConfigureLogging(this IHostApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        builder.Services.AddSerilog((services, options) =>
        {
            options.ReadFrom.Configuration(builder.Configuration);
            options.WriteTo.Sink(services.GetRequiredService<MemoryLogSink>());
        });

        return builder;
    }

    //--------------------------------------------------------------------------------
    // Components
    //--------------------------------------------------------------------------------

    public static IHostApplicationBuilder ConfigureComponents(this IHostApplicationBuilder builder)
    {
        // System
        builder.Services.AddSingleton(TimeProvider.System);

        // Setting
        builder.Services.AddOptions<ClientSetting>().BindConfiguration("Client").ValidateDataAnnotations().ValidateOnStart();
        builder.Services.AddSingleton(static p => p.GetRequiredService<IOptions<ClientSetting>>().Value);
        builder.Services.AddSingleton(static p => p.GetRequiredService<ClientSetting>().Greet);

        // Messenger
        builder.Services.AddSingleton<IReactiveMessenger>(ReactiveMessenger.Default);

        // Navigation
        builder.Services.AddNavigator(static (_, config) =>
        {
            config.UseWindowsNavigationProvider(static options => options.RegisterEffect<EntranceEffect>(EntranceEffect.Name));
#if DEBUG
            config.AddPlugin<LeakDetectionPlugin>();
#endif
            config.UseIdViewMapper(static m => m.AutoRegister(ViewSource()));
        });

        // Rest
        RestConfig.Default.UseJsonSerializer(static config =>
        {
            config.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            config.PropertyNameCaseInsensitive = true;
            config.Converters.Add(new Template.WindowsApp.Helpers.Json.DateTimeConverter());
            config.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
            config.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        });

        var apiAddress = new Uri(builder.Configuration["Api:BaseAddress"]!);
        builder.Services
            .AddHttpClient(ApiNames.Default, client =>
            {
                client.BaseAddress = apiAddress;
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));
                client.DefaultRequestHeaders.AcceptEncoding.Add(new StringWithQualityHeaderValue("deflate"));
            })
            .ConfigurePrimaryHttpMessageHandler(static () => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                PooledConnectionLifetime = TimeSpan.FromMinutes(1)
            });

        // Components
        builder.Services.AddSingleton<MemoryLogSink>();
        builder.Services.AddSingleton<IDialog, Dialog>();
        builder.Services.AddSingleton<NotificationCenter>();
        builder.Services.AddSingleton<IClipboard, SystemClipboard>();
        builder.Services.AddSingleton<IExplorerLauncher, ExplorerLauncher>();
        builder.Services.AddSingleton<TaskbarManager>();
        builder.Services.AddSingleton<ProcessMonitor>();

        // Data
        var connectionString = builder.Configuration.GetConnectionString("Default");
        builder.Services.AddSingleton<IDbProvider>(new DelegateDbProvider(() => new SqliteConnection(connectionString)));
        builder.Services.AddSingleton<IDialect>(new DelegateDialect(
            static ex => ex is SqliteException { SqliteExtendedErrorCode: 1555 or 2067 },
            static ex => ex is SqliteException { SqliteExtendedErrorCode: 787 },
            static x => Regex.Replace(x, @"[%_\\]", @"\$0")));
        builder.Services.AddDataAccessors();

        // Service
        builder.Services.AddServices();

        // Window
        builder.Services.AddSingleton<IWindowManager, WindowManager>();
        builder.Services.AddSingleton<NavigationMenu>();
        builder.Services.AddSingleton<DialogHost>();
        builder.Services.AddSingleton<MainWindow>();
        // View & ViewModel
        builder.Services.AddViews();
        builder.Services.AddViewModels();

        return builder;
    }

    //--------------------------------------------------------------------------------
    // Navigation
    //--------------------------------------------------------------------------------

    [ViewSource]
    public static partial IEnumerable<KeyValuePair<ViewId, Type>> ViewSource();

    //--------------------------------------------------------------------------------
    // Data
    //--------------------------------------------------------------------------------

    [DataAccessorRegistration]
    public static partial IServiceCollection AddDataAccessors(this IServiceCollection services);

    //--------------------------------------------------------------------------------
    // Service
    //--------------------------------------------------------------------------------

    [ComponentRegistration(Lifetime.Singleton, "Service$")]
    public static partial IServiceCollection AddServices(this IServiceCollection services);

    //--------------------------------------------------------------------------------
    // View & ViewModel
    //--------------------------------------------------------------------------------

    [ComponentRegistration(Lifetime.Transient, "View$")]
    public static partial IServiceCollection AddViews(this IServiceCollection services);

    [ComponentRegistration(Lifetime.Transient, "ViewModel$")]
    public static partial IServiceCollection AddViewModels(this IServiceCollection services);
}
