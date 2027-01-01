namespace Jellyfin.Plugin.UserStats.Models;

public sealed record PlayedItemsQueryResult(
    IReadOnlyList<PlayedItemRecord> Items,
    string SourceKey
    );
