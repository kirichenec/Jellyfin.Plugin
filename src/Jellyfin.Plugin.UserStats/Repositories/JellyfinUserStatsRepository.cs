using Jellyfin.Data.Enums;
using Jellyfin.Plugin.UserStats.Models;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.UserStats.Repositories;

public sealed class JellyfinUserStatsRepository(
    ILibraryManager libraryManager,
    IUserDataManager userDataManager,
    IUserManager userManager
    ) : IUserStatsRepository
{
    private readonly ILibraryManager _libraryManager = libraryManager;
    private readonly IUserDataManager _userDataManager = userDataManager;
    private readonly IUserManager _userManager = userManager;


    public PlayedItemsQueryResult GetPlayedItemsForYear(Guid userId, int year)
    {
        var user = _userManager.GetUserById(userId);
        if (user is null)
        {
            return new PlayedItemsQueryResult([], "DataSourceJellyfin");
        }

        var query = new InternalItemsQuery(user)
        {
            IncludeItemTypes = [BaseItemKind.Episode, BaseItemKind.Movie],
            IsVirtualItem = false,
            Recursive = true,
        };

        var yearStart = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Local);
        var yearEnd = yearStart.AddYears(1);
        var results = new List<PlayedItemRecord>();

        foreach (var item in _libraryManager.GetItemList(query))
        {
            var userData = _userDataManager.GetUserData(user, item);
            if (userData?.LastPlayedDate is null || userData.PlayCount <= 0)
            {
                continue;
            }

            var playedAtLocal = userData.LastPlayedDate.Value.Kind == DateTimeKind.Utc
                ? userData.LastPlayedDate.Value.ToLocalTime()
                : userData.LastPlayedDate.Value;

            if (playedAtLocal < yearStart || playedAtLocal >= yearEnd)
            {
                continue;
            }

            var durationSec = (item.RunTimeTicks ?? 0L) / (double)TimeSpan.TicksPerSecond;

            if (item is Episode episode)
            {
                results.Add(new PlayedItemRecord(
                    episode.Id,
                    episode.Name ?? string.Empty,
                    PlayedMediaKind.Episode,
                    episode.SeriesId,
                    episode.SeriesName ?? string.Empty,
                    playedAtLocal,
                    userData.PlayCount,
                    durationSec * userData.PlayCount));
            }
            else if (item is Movie movie)
            {
                results.Add(new PlayedItemRecord(
                    movie.Id,
                    movie.Name ?? string.Empty,
                    PlayedMediaKind.Movie,
                    null,
                    null,
                    playedAtLocal,
                    userData.PlayCount,
                    durationSec * userData.PlayCount));
            }
        }

        return new PlayedItemsQueryResult(results, "DataSourceJellyfin");
    }

    public UserSummaryDto? GetUser(Guid? userId)
    {
        var user = userId.HasValue
            ? _userManager.GetUserById(userId.Value)
            : _userManager.GetUsers().FirstOrDefault();

        return user is null ? null : new UserSummaryDto(user.Id, user.Username);
    }

    public IReadOnlyList<UserSummaryDto> GetUsers()
    {
        return [.. _userManager.GetUsers()
            .Select(u => new UserSummaryDto(u.Id, u.Username))
            .OrderBy(u => u.Name)];
    }
}
