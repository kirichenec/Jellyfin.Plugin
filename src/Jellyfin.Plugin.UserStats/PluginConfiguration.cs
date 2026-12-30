using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.UserStats;

public class PluginConfiguration : BasePluginConfiguration
{
    public int DefaultYear { get; set; } = DateTime.Now.Year;
}
