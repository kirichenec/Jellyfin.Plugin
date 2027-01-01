using Jellyfin.Plugin.UserStats.Models;

namespace Jellyfin.Plugin.UserStats.Repositories;

public interface IUserStatsRepository
{
    IReadOnlyList<UserSummaryDto> GetUsers();

    UserSummaryDto? GetUser(Guid? userId);

    PlayedItemsQueryResult GetPlayedItemsForYear(Guid userId, int year);
}
