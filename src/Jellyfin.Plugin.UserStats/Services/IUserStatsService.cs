using Jellyfin.Plugin.UserStats.Models;

namespace Jellyfin.Plugin.UserStats.Services;

public interface IUserStatsService
{
    UserStatsReportDto? BuildReport(Guid? userId, int? year);
    IReadOnlyList<UserSummaryDto> GetUsers();
}
