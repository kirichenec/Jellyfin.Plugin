using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.UserStats;

public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public static Plugin? Instance { get; private set; }

    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public override string Name => "Статистика пользователей";

    public override Guid Id => Guid.Parse("7e4a9c2b-51d4-4f8b-9a3e-202612240001");

    public IEnumerable<PluginPageInfo> GetPages()
    {
        return
        [
            new PluginPageInfo
            {
                Name = "userstats",
                EmbeddedResourcePath = $"{GetType().Namespace}.Web.userstats.html",
                EnableInMainMenu = true,
                MenuSection = "server",
                MenuIcon = "insights",
                DisplayName = "Статистика пользователей",
            },
        ];
    }
}
