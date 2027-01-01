using Jellyfin.Plugin.UserStats.Constants;
using Jellyfin.Plugin.UserStats.Models;
using Jellyfin.Plugin.UserStats.Repositories;
using System.Globalization;

namespace Jellyfin.Plugin.UserStats.Services;

public sealed class UserStatsService(IUserStatsRepository repository) : IUserStatsService
{
    private readonly IUserStatsRepository _repository = repository;


    public IReadOnlyList<UserSummaryDto> GetUsers()
    {
        return _repository.GetUsers();
    }

    public UserStatsReportDto? BuildReport(Guid? userId, int? year, string? lang = null)
    {
        var culture = Localization.ResolveCulture(lang);
        var targetYear = year ?? Plugin.Instance?.Configuration.DefaultYear ?? DateTime.Now.Year;
        var user = _repository.GetUser(userId);
        if (user is null)
        {
            return null;
        }

        var queryResult = _repository.GetPlayedItemsForYear(user.Id, targetYear);
        var records = queryResult.Items;

        double totalSeconds = 0;
        var totalLaunches = 0;
        var playDatetimes = new List<DateTime>(records.Count);
        var seriesMap = new Dictionary<Guid, MediaStat>();
        var moviesList = new List<MediaStat>();

        foreach (var rec in records)
        {
            totalSeconds += rec.TotalSeconds;
            totalLaunches += rec.PlayCount;
            playDatetimes.Add(rec.PlayedAtLocal);

            if (rec.Kind == PlayedMediaKind.Episode)
            {
                var sId = rec.SeriesId ?? rec.ItemId;
                var sTitle = rec.SeriesTitle ?? string.Empty;
                if (!seriesMap.TryGetValue(sId, out var stat))
                {
                    stat = new MediaStat { Id = sId, Title = sTitle };
                    seriesMap[sId] = stat;
                }

                stat.Seconds += rec.TotalSeconds;
                stat.Plays += rec.PlayCount;
            }
            else
            {
                moviesList.Add(new MediaStat
                {
                    Id = rec.ItemId,
                    Title = rec.Title,
                    Seconds = rec.TotalSeconds,
                    Plays = rec.PlayCount,
                });
            }
        }

        var seriesList = seriesMap.Values.ToList();
        var topSeriesByTime = seriesList.OrderByDescending(x => x.Seconds).Take(6).ToList();
        var topSeriesByPlays = seriesList.OrderByDescending(x => x.Plays).Take(6).ToList();
        var topMoviesByTime = moviesList.OrderByDescending(x => x.Seconds).Take(6).ToList();
        var topMoviesByPlays = moviesList.OrderByDescending(x => x.Plays).Take(6).ToList();

        var collageIds = topSeriesByTime
            .Concat(topMoviesByTime)
            .Take(3)
            .Select(x => x.Id.ToString("N"))
            .ToList();
        while (collageIds.Count < 3)
        {
            collageIds.Add(string.Empty);
        }

        var allByTime = seriesList.Concat(moviesList).OrderByDescending(x => x.Seconds).ToList();
        var heroComment = BuildHeroComment(allByTime, totalSeconds, culture);
        var seriesSub = BuildSeriesSubtitle(topSeriesByTime, culture);
        var moviesSub = BuildMoviesSubtitle(topMoviesByTime, culture);

        var (activeDays, bestStreak, streakSub, eveningPct) = CalcStreaksAndHours(playDatetimes, culture);
        var (totalH, totalM) = FormatHm(totalSeconds);

        return new UserStatsReportDto(
            user.Name,
            targetYear,
            $"01.01 — {DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)}",
            totalH,
            totalM,
            totalLaunches,
            Localization.Plural(totalLaunches, culture, "VideoPlay"),
            activeDays,
            Localization.Plural(activeDays, culture, "ActiveDay"),
            bestStreak,
            Localization.Plural(bestStreak, culture, "Day"),
            streakSub,
            eveningPct,
            heroComment,
            seriesSub,
            moviesSub,
            collageIds,
            new MediaCategoryDto(SerializeCards(topSeriesByTime, culture), SerializeCards(topSeriesByPlays, culture)),
            new MediaCategoryDto(SerializeCards(topMoviesByTime, culture), SerializeCards(topMoviesByPlays, culture)),
            Localization.Get(queryResult.SourceKey, culture));
    }

    public Stream? GetScriptStream()
    {
        return typeof(Plugin).Assembly.GetManifestResourceStream(
            $"{typeof(Plugin).Namespace}.Web.userstats.js");
    }

    public Stream? GetTranslationsStream(string? lang)
    {
        var assembly = typeof(Plugin).Assembly;
        var prefix = $"{typeof(Plugin).Namespace}.Web.translations.";
        var normalized = (lang ?? Localization.DEFAULT_LANG).Trim().ToLowerInvariant();
        var shortCode = normalized
            .Split('-', '_', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault() ?? Localization.DEFAULT_LANG;

        string[] candidates =
        [
            $"{prefix}{normalized}.json",
            $"{prefix}{shortCode}.json",
            $"{prefix}{Localization.DEFAULT_LANG}.json",
        ];

        foreach (var resourceName in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is not null)
            {
                return stream;
            }
        }

        return null;
    }


    private static string BuildHeroComment(
        IReadOnlyList<MediaStat> allByTime,
        double totalSeconds,
        CultureInfo culture)
    {
        if (allByTime.Count == 0 || totalSeconds <= 0)
        {
            return Localization.Get("HeroEmpty", culture);
        }

        var leader = allByTime[0];
        var share = leader.Seconds / totalSeconds;
        var shareKey =
            share >= 0.45 ? "ShareHalf"
            : share >= 0.25 ? "ShareThird"
            : "ShareLeader";

        return Localization.Format("HeroWithLeader", culture, Localization.Get(shareKey, culture), leader.Title);
    }

    private static string BuildMoviesSubtitle(IReadOnlyList<MediaStat> topMovies, CultureInfo culture)
    {
        if (topMovies.Count < 3)
        {
            return string.Empty;
        }

        var (m1, m2, m3) = (topMovies[0], topMovies[1], topMovies[2]);
        return Localization.Format(
            "MoviesSub",
            culture,
            m1.Title,
            Localization.FormatHm(m1.Seconds, culture),
            m2.Title,
            m3.Title);
    }

    private static string BuildSeriesSubtitle(IReadOnlyList<MediaStat> topSeries, CultureInfo culture)
    {
        if (topSeries.Count < 3)
        {
            return string.Empty;
        }

        var (s1, s2, s3) = (topSeries[0], topSeries[1], topSeries[2]);
        var compKey = s1.Seconds > (s2.Seconds + s3.Seconds) ? "SeriesMore" : "SeriesNext";
        return Localization.Format(
            "SeriesSub",
            culture,
            s1.Title,
            Localization.FormatHm(s1.Seconds, culture),
            Localization.Get(compKey, culture),
            s2.Title,
            s3.Title);
    }

    private static (int ActiveDays, int BestLen, string StreakSub, int EveningPct) CalcStreaksAndHours(
        List<DateTime> dates,
        CultureInfo culture)
    {
        if (dates.Count == 0)
        {
            return (0, 0, string.Empty, 0);
        }

        var uniqueDays = dates.Select(d => d.Date).Distinct().OrderBy(d => d).ToList();
        var bestLen = 1;
        var bestStart = uniqueDays[0];
        var bestEnd = uniqueDays[0];
        var curLen = 1;
        var curStart = uniqueDays[0];

        for (var i = 1; i < uniqueDays.Count; i++)
        {
            if (uniqueDays[i] == uniqueDays[i - 1].AddDays(1))
            {
                curLen++;
                if (curLen > bestLen)
                {
                    bestLen = curLen;
                    bestStart = curStart;
                    bestEnd = uniqueDays[i];
                }
            }
            else
            {
                curLen = 1;
                curStart = uniqueDays[i];
            }
        }

        string streakSub;
        if (bestLen == 1)
        {
            streakSub = Localization.Format("StreakSingle", culture, bestStart);
        }
        else if (bestStart.Month == bestEnd.Month)
        {
            var monthGen = culture.DateTimeFormat.MonthGenitiveNames[bestEnd.Month - 1];
            streakSub = Localization.Format("StreakSameMonth", culture, bestStart.Day, bestEnd.Day, monthGen);
        }
        else
        {
            streakSub = Localization.Format("StreakCrossMonth", culture, bestStart, bestEnd);
        }

        var eveningPlays = dates.Count(d => d.Hour is >= 18 and <= 23);
        var eveningPct = (int)Math.Round((eveningPlays / (double)dates.Count) * 100.0);
        return (uniqueDays.Count, bestLen, streakSub, eveningPct);
    }

    private static (int H, int M) FormatHm(double seconds)
    {
        var totalMin = (int)Math.Round(seconds / 60.0);
        return (totalMin / 60, totalMin % 60);
    }

    private static List<MediaCardDto> SerializeCards(IEnumerable<MediaStat> items, CultureInfo culture) =>
        [.. items.Select(it => new MediaCardDto(
            it.Title,
            $"/Items/{it.Id:N}/Images/Primary?maxWidth=450&quality=90",
            Localization.FormatHm(it.Seconds, culture),
            $"{it.Plays} {Localization.Plural(it.Plays, culture, "Play")}"))];


    private sealed class MediaStat
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public double Seconds { get; set; }

        public int Plays { get; set; }
    }
}
