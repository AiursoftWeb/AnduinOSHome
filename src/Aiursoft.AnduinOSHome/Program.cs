using System.Diagnostics.CodeAnalysis;
using Aiursoft.ClickhouseLoggerProvider;
using Aiursoft.DbTools;
using Aiursoft.AnduinOSHome.Entities;
using Aiursoft.WebTools.OfficialPlugins;
using static Aiursoft.WebTools.Extends;

namespace Aiursoft.AnduinOSHome;

[ExcludeFromCodeCoverage]
public abstract class Program
{
    public static async Task Main(string[] args)
    {
        var app = await AppAsync<Startup>(args, disabledPlugins: [typeof(HandleRobotsPlugin)]);
        await app.Services.InitLoggingTableAsync();
        await app.UpdateDbAsync<AnduinOSHomeDbContext>();
        await app.SeedAsync();
        await app.CopyAvatarFileAsync();
        await app.RunAsync();
    }
}
