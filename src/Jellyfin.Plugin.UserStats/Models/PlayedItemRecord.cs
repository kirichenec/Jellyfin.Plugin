// Models/PlayedItemRecord.cs
namespace Jellyfin.Plugin.UserStats.Models;

public enum PlayedMediaKind
{
    Movie,
    Episode,
}

public sealed record PlayedItemRecord(
    Guid ItemId,
    string Title,
    PlayedMediaKind Kind,
    Guid? SeriesId,
    string? SeriesTitle,
    DateTime PlayedAtLocal,
    int PlayCount,
    double TotalSeconds
    );
