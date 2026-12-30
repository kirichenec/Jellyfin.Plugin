using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.UserStats;

public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }


    // ToDo: Сгенерируйте свой GUID при публикации, для локальной сборки подойдёт этот
    public override Guid Id => Guid.Parse("7e4a9c2b-51d4-4f8b-9a3e-202612240001");

    public static Plugin? Instance { get; private set; }

    public override string Name => "Статистика пользователей";


    public IEnumerable<PluginPageInfo> GetPages()
    {
        return
        [
            new PluginPageInfo
            {
                Name = "UserStats",
                EmbeddedResourcePath = $"{GetType().Namespace}.Web.userstats.html",
                EnableInMainMenu = true,
                MenuSection = "server",
                MenuIcon = "insights",
                DisplayName = "Статистика пользователей",
            },
        ];
    }
}
