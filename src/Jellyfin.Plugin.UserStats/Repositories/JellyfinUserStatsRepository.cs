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


    public IReadOnlyList<PlayedItemRecord> GetPlayedItemsForYear(Guid userId, int year)
    {
        var user = _userManager.GetUserById(userId);
        if (user is null)
        {
            return [];
        }

        var items = _libraryManager.GetItemList(new InternalItemsQuery(user)
        {
            Recursive = true,
            IsPlayed = true,
            IncludeItemTypes = [BaseItemKind.Movie, BaseItemKind.Episode],
        });

        var result = new List<PlayedItemRecord>();

        foreach (var item in items)
        {
            var ud = _userDataManager.GetUserData(user, item);
            if (ud?.LastPlayedDate is null)
            {
                continue;
            }

            var utc = DateTime.SpecifyKind(ud.LastPlayedDate.Value, DateTimeKind.Utc);
            if (utc.Year != year)
            {
                continue;
            }

            var playCount = Math.Max(1, ud.PlayCount);
            var totalSeconds = ((item.RunTimeTicks ?? 0) / 10_000_000.0) * playCount;
            var localDt = utc.ToLocalTime();

            if (item is Episode ep)
            {
                var seriesId = ep.SeriesId != Guid.Empty ? ep.SeriesId : ep.Id;
                var seriesTitle = string.IsNullOrWhiteSpace(ep.SeriesName)
                    ? "Неизвестный сериал"
                    : ep.SeriesName;

                result.Add(new PlayedItemRecord(
                    item.Id,
                    item.Name ?? "Эпизод",
                    PlayedMediaKind.Episode,
                    seriesId,
                    seriesTitle,
                    localDt,
                    playCount,
                    totalSeconds));
            }
            else if (item is Movie)
            {
                result.Add(new PlayedItemRecord(
                    item.Id,
                    item.Name ?? "Фильм",
                    PlayedMediaKind.Movie,
                    null,
                    null,
                    localDt,
                    playCount,
                    totalSeconds));
            }
        }

        return result;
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
