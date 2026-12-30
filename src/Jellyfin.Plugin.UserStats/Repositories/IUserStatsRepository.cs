using Jellyfin.Plugin.UserStats.Models;

namespace Jellyfin.Plugin.UserStats.Repositories;

public interface IUserStatsRepository
{
    IReadOnlyList<UserSummaryDto> GetUsers();

    UserSummaryDto? GetUser(Guid? userId);

    IReadOnlyList<PlayedItemRecord> GetPlayedItemsForYear(Guid userId, int year);
}
