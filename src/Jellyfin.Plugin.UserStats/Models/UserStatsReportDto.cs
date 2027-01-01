namespace Jellyfin.Plugin.UserStats.Models;

public sealed record MediaCardDto(
    string Title,
    string Poster,
    string TimeStr,
    string PlaysStr
    );

public sealed record MediaCategoryDto(
    IReadOnlyList<MediaCardDto> Time,
    IReadOnlyList<MediaCardDto> Plays
    );

public sealed record UserStatsReportDto(
    string UserName,
    int Year,
    string DateRange,
    int TotalH,
    int TotalM,
    int TotalLaunches,
    string TotalLaunchesLabel,
    int ActiveDays,
    string ActiveDaysLabel,
    int BestStreak,
    string BestStreakUnit,
    string StreakSub,
    int EveningPct,
    string HeroComment,
    string SeriesSub,
    string MoviesSub,
    IReadOnlyList<string> CollageIds,
    MediaCategoryDto Series,
    MediaCategoryDto Movies,
    string DataSource
    );
