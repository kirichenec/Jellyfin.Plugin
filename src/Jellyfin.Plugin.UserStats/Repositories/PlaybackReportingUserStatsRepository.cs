using Jellyfin.Plugin.UserStats.Models;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using SQLitePCL.pretty;
using System.Globalization;

namespace Jellyfin.Plugin.UserStats.Repositories;

public sealed class PlaybackReportingUserStatsRepository(
    IApplicationPaths applicationPaths,
    JellyfinUserStatsRepository fallback,
    ILibraryManager libraryManager
    ) : IUserStatsRepository
{
    private readonly IApplicationPaths _applicationPaths = applicationPaths;
    private readonly JellyfinUserStatsRepository _fallback = fallback;
    private readonly ILibraryManager _libraryManager = libraryManager;


    public IReadOnlyList<UserSummaryDto> GetUsers()
    {
        return _fallback.GetUsers();
    }

    public UserSummaryDto? GetUser(Guid? userId)
    {
        return _fallback.GetUser(userId);
    }

    public PlayedItemsQueryResult GetPlayedItemsForYear(Guid userId, int year)
    {
        var dbPath = Path.Combine(_applicationPaths.DataPath, "playback_reporting.db");
        if (!File.Exists(dbPath))
        {
            return _fallback.GetPlayedItemsForYear(userId, year);
        }

        var items = ReadFromSqlite(dbPath, userId, year);
        return items.Count > 0
            ? new PlayedItemsQueryResult(items, "DataSourcePlaybackReporting")
            : _fallback.GetPlayedItemsForYear(userId, year);
    }


    private List<PlayedItemRecord> ReadFromSqlite(string dbPath, Guid userId, int year)
    {
        var yearStart = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Local);
        var yearEnd = yearStart.AddYears(1);
        var results = new List<PlayedItemRecord>();

        using var db = SQLite3.Open(dbPath, ConnectionFlags.ReadOnly, null);
        using var stmt = db.PrepareStatement(
            """
            SELECT DateCreated, ItemId, ItemType, ItemName, PlayDuration
            FROM PlaybackActivity
            WHERE REPLACE(LOWER(UserId), '-', '') = ?
                AND ItemType IN ('Episode', 'Movie')
                AND DateCreated >= ?
                AND DateCreated < ?
                AND PlayDuration >= 60
            """);

        stmt.BindParameters[0].Bind(userId.ToString("N"));
        stmt.BindParameters[1].Bind(yearStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        stmt.BindParameters[2].Bind(yearEnd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        var episodeCache = new Dictionary<Guid, (Guid SeriesId, string SeriesTitle)>();
        while (stmt.MoveNext())
        {
            if (MapRow(stmt.Current, yearStart, yearEnd, episodeCache) is { } record)
            {
                results.Add(record);
            }
        }

        return results;
    }

    private PlayedItemRecord? MapRow(
    IReadOnlyList<ResultSetValue> row,
    DateTime yearStart,
    DateTime yearEnd,
    Dictionary<Guid, (Guid SeriesId, string SeriesTitle)> episodeCache)
    {
        if (row[0].SQLiteType == SQLiteType.Null
            || row[1].SQLiteType == SQLiteType.Null
            || !DateTime.TryParse(
                row[0].ToString(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal,
                out var rawDate))
        {
            return null;
        }

        var playedAtLocal = rawDate.Kind == DateTimeKind.Utc ? rawDate.ToLocalTime() : rawDate;
        if (playedAtLocal < yearStart || playedAtLocal >= yearEnd
            || !Guid.TryParse(row[1].ToString(), out var itemId))
        {
            return null;
        }

        var itemType = row[2].SQLiteType == SQLiteType.Null ? string.Empty : row[2].ToString();
        var rawName = row[3].SQLiteType == SQLiteType.Null ? string.Empty : row[3].ToString();
        var durationSec = row[4].SQLiteType == SQLiteType.Null ? 0d : Math.Max(0d, row[4].ToDouble());

        if (!string.Equals(itemType, "Episode", StringComparison.OrdinalIgnoreCase))
        {
            return new PlayedItemRecord(
                itemId,
                rawName,
                PlayedMediaKind.Movie,
                null,
                null,
                playedAtLocal,
                1,
                durationSec);
        }

        if (!episodeCache.TryGetValue(itemId, out var seriesInfo))
        {
            var episode = _libraryManager.GetItemById(itemId) as Episode;
            var seriesId = episode?.SeriesId ?? itemId;
            var seriesTitle = !string.IsNullOrWhiteSpace(episode?.SeriesName)
                ? episode.SeriesName
                : ExtractSeriesFallback(rawName);
            seriesInfo = (seriesId, seriesTitle);
            episodeCache[itemId] = seriesInfo;
        }

        return new PlayedItemRecord(
            itemId,
            rawName,
            PlayedMediaKind.Episode,
            seriesInfo.SeriesId,
            seriesInfo.SeriesTitle,
            playedAtLocal,
            1,
            durationSec);
    }

    private static string ExtractSeriesFallback(string itemName)
    {
        var sep = itemName.IndexOf(" - ", StringComparison.Ordinal);
        return sep > 0 ? itemName[..sep].Trim() : itemName;
    }
}
