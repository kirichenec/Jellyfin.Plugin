using Jellyfin.Plugin.UserStats.Models;

namespace Jellyfin.Plugin.UserStats.Services;

public interface IUserStatsService
{
    UserStatsReportDto? BuildReport(Guid? userId, int? year, string? lang = null);
    Stream? GetScriptStream();
    Stream? GetTranslationsStream(string? lang);
    IReadOnlyList<UserSummaryDto> GetUsers();
}
