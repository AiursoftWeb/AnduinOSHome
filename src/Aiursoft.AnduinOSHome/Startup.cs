using Aiursoft.AnduinOSHome.Configuration;
using Aiursoft.CSTools.Tools;
using Aiursoft.DbTools.Switchable;
using Aiursoft.Scanner;
using Aiursoft.WebTools.Abstractions.Models;
using Aiursoft.AnduinOSHome.InMemory;
using Aiursoft.AnduinOSHome.MySql;
using Aiursoft.AnduinOSHome.Services.Authentication;
using Aiursoft.AnduinOSHome.Sqlite;
using Aiursoft.UiStack.Layout;
using Aiursoft.UiStack.Navigation;
using Microsoft.AspNetCore.Mvc.Razor;
using Aiursoft.ClickhouseLoggerProvider;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Aiursoft.Canon;
using Aiursoft.GptClient;
using Aiursoft.Dotlang.Shared;
using Aiursoft.Canon.TaskQueue;
using Aiursoft.Canon.BackgroundJobs;
using Aiursoft.Canon.ScheduledTasks;

namespace Aiursoft.AnduinOSHome;

public class Startup : IWebStartup
{
    public void ConfigureServices(IConfiguration configuration, IWebHostEnvironment environment, IServiceCollection services)
    {
        // AppSettings.
        services.Configure<AppSettings>(configuration.GetSection("AppSettings"));
        services.Configure<List<string>>(configuration.GetSection("UpgradeScriptEndpoints"));
        services.AddOptions<ReleaseArtifactsOptions>()
            .Bind(configuration.GetSection(ReleaseArtifactsOptions.SectionName))
            .Validate(options => options.IsValid(),
                "Every release architecture must provide valid HTTPS ISO, torrent, and checksum URLs.")
            .ValidateOnStart();
        services.AddOptions<ProPreviewOptions>()
            .Bind(configuration.GetSection(ProPreviewOptions.SectionName))
            .Validate(options => options.IsValid(),
                "When ProPreview is enabled, ActivationCode, DurationDays (1-365), optional EndsOn (yyyy-MM-dd), and an HTTP/HTTPS FeedbackUrl must be configured.")
            .ValidateOnStart();

        // Relational database
        var (connectionString, dbType, allowCache) = configuration.GetDbSettings();
        services.AddSwitchableRelationalDatabase(
            dbType: EntryExtends.IsInUnitTests() ? "InMemory" : dbType,
            connectionString: connectionString,
            supportedDbs:
            [
                new MySqlSupportedDb(allowCache: allowCache, splitQuery: false),
                new SqliteSupportedDb(allowCache: allowCache, splitQuery: true),
                new InMemorySupportedDb()
            ]);

        services.AddLogging(builder =>
        {
            builder.AddClickhouse(options => configuration.GetSection("Logging:Clickhouse").Bind(options));
        });

        // Authentication and Authorization
        services.AddTemplateAuth(configuration);

        // Services
        services.AddMemoryCache();
        services.AddHttpClient();
        services.AddHttpClient<Services.OfflineUpdates.OfflineCatalogReader>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
            client.MaxResponseContentBufferSize = 1024 * 1024;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("AnduinOSHome/1.0");
        });
        services.AddHttpClient<Services.DistroWatchRatingService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
            client.MaxResponseContentBufferSize = 2 * 1024 * 1024;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("AnduinOSHome/1.0");
        });
        services.AddAssemblyDependencies(typeof(Startup).Assembly);
        services.AddSingleton<NavigationState<Startup>>();

        services.AddTaskCanon();
        services.AddGptClient();
        services.AddScoped<MarkdownShredder>();
        services.AddScoped<Services.IHardwareTextTranslator, Services.HardwareTextTranslator>();

        // Background job queue
        services.AddTaskQueueEngine();
        services.AddScheduledTaskEngine();
        services.RegisterBackgroundJob<Services.BackgroundJobs.DummyJob>();
        var hardwareTranslationJob = services.RegisterBackgroundJob<Services.BackgroundJobs.HardwareTranslationJob>();
        services.RegisterScheduledTask(registration: hardwareTranslationJob, period: TimeSpan.FromMinutes(30), startDelay: TimeSpan.FromMinutes(30));
        var orphanAvatarCleanupJob = services.RegisterBackgroundJob<Services.BackgroundJobs.OrphanAvatarCleanupJob>();
        services.RegisterScheduledTask(registration: orphanAvatarCleanupJob, period: TimeSpan.FromHours(6), startDelay: TimeSpan.FromMinutes(5));
        var distroWatchRatingJob = services.RegisterBackgroundJob<Services.BackgroundJobs.DistroWatchRatingRefreshJob>();
        services.RegisterScheduledTask(
            registration: distroWatchRatingJob,
            period: TimeSpan.FromHours(6),
            startDelay: EntryExtends.IsInUnitTests() ? TimeSpan.FromMinutes(10) : TimeSpan.FromSeconds(10));

        // Controllers and localization
        services.AddControllersWithViews()
            .AddNewtonsoftJson(options =>
            {
                options.SerializerSettings.DateTimeZoneHandling = DateTimeZoneHandling.Utc;
                options.SerializerSettings.ContractResolver = new DefaultContractResolver();
            })
            .AddApplicationPart(typeof(Startup).Assembly)
            .AddApplicationPart(typeof(UiStackLayoutViewModel).Assembly)
            .AddViewLocalization(LanguageViewLocationExpanderFormat.Suffix)
            .AddDataAnnotationsLocalization();
    }

    public void Configure(WebApplication app)
    {
        app.UseExceptionHandler("/Error/Code500");
        app.UseStatusCodePagesWithReExecute("/Error/Code{0}");
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapDefaultControllerRoute();
    }
}
