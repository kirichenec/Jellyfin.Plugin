using Jellyfin.Plugin.UserStats.Repositories;
using Jellyfin.Plugin.UserStats.Services;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.UserStats;

public sealed class PluginServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddScoped<IUserStatsRepository, JellyfinUserStatsRepository>();
        serviceCollection.AddScoped<IUserStatsService, UserStatsService>();
    }
}
