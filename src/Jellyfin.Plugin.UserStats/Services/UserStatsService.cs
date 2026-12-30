// Services/UserStatsService.cs
using Jellyfin.Plugin.UserStats.Constants;
using Jellyfin.Plugin.UserStats.Models;
using Jellyfin.Plugin.UserStats.Repositories;
using System.Globalization;

namespace Jellyfin.Plugin.UserStats.Services;

public sealed class UserStatsService(IUserStatsRepository repository) : IUserStatsService
{
    private readonly IUserStatsRepository _repository = repository;

    public IReadOnlyList<UserSummaryDto> GetUsers() => _repository.GetUsers();

    public UserStatsReportDto? BuildReport(Guid? userId, int? year)
    {
        var targetYear = year ?? Plugin.Instance?.Configuration.DefaultYear ?? DateTime.Now.Year;
        var user = _repository.GetUser(userId);
        if (user is null)
        {
            return null;
        }

        var records = _repository.GetPlayedItemsForYear(user.Id, targetYear);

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
                var sTitle = rec.SeriesTitle ?? "Неизвестный сериал";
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
        var heroComment = BuildHeroComment(allByTime, totalSeconds);
        var seriesSub = BuildSeriesSubtitle(topSeriesByTime);
        var moviesSub = BuildMoviesSubtitle(topMoviesByTime);

        var (activeDays, bestStreak, streakSub, eveningPct) = CalcStreaksAndHours(playDatetimes);
        var (totalH, totalM) = FormatHm(totalSeconds);

        return new UserStatsReportDto(
            user.Name,
            targetYear,
            $"01.01 — {DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)}",
            totalH,
            totalM,
            totalLaunches,
            PluralRu(totalLaunches, "запуск видео", "запуска видео", "запусков видео"),
            activeDays,
            PluralRu(activeDays, "день с запусками", "дня с запусками", "дней с запусками"),
            bestStreak,
            PluralRu(bestStreak, "день", "дня", "дней"),
            streakSub,
            eveningPct,
            heroComment,
            seriesSub,
            moviesSub,
            collageIds,
            new MediaCategoryDto(SerializeCards(topSeriesByTime), SerializeCards(topSeriesByPlays)),
            new MediaCategoryDto(SerializeCards(topMoviesByTime), SerializeCards(topMoviesByPlays)));
    }

    private static string BuildHeroComment(IReadOnlyList<MediaStat> allByTime, double totalSeconds)
    {
        if (allByTime.Count == 0 || totalSeconds <= 0)
        {
            return "Столько времени проведено за просмотром фильмов и сериалов на домашнем сервере.";
        }

        var leader = allByTime[0];
        var share = leader.Seconds / totalSeconds;
        var shareTxt =
            share >= 0.45 ? "Почти половину этого времени занял"
            : share >= 0.25 ? "Почти треть этого времени занял"
            : "Главным фаворитом года стал";

        return $"Столько времени вы провели за просмотром контента. {shareTxt} «{leader.Title}».";
    }

    private static string BuildSeriesSubtitle(IReadOnlyList<MediaStat> topSeries)
    {
        if (topSeries.Count < 3)
        {
            return string.Empty;
        }

        var (s1, s2, s3) = (topSeries[0], topSeries[1], topSeries[2]);
        var comp = s1.Seconds > (s2.Seconds + s3.Seconds) ? "Это больше, чем" : "Вслед за ним идут";
        return $"«{s1.Title}» занял {FormatHmStr(s1.Seconds)}. {comp} «{s2.Title}» и «{s3.Title}».";
    }

    private static string BuildMoviesSubtitle(IReadOnlyList<MediaStat> topMovies)
    {
        if (topMovies.Count < 3)
        {
            return string.Empty;
        }

        var (m1, m2, m3) = (topMovies[0], topMovies[1], topMovies[2]);
        return $"Лидер среди фильмов — «{m1.Title}» ({FormatHmStr(m1.Seconds)}). Также в тройке «{m2.Title}» и «{m3.Title}».";
    }

    private static IReadOnlyList<MediaCardDto> SerializeCards(IEnumerable<MediaStat> items)
    {
        return [.. items.Select(it => new MediaCardDto(
            it.Title,
            $"/Items/{it.Id:N}/Images/Primary?maxWidth=450&quality=90",
            FormatHmStr(it.Seconds),
            $"{it.Plays} {PluralRu(it.Plays, "запуск", "запуска", "запусков")}"))];
    }

    private static (int H, int M) FormatHm(double seconds)
    {
        var totalMin = (int)Math.Round(seconds / 60.0);
        return (totalMin / 60, totalMin % 60);
    }

    private static string FormatHmStr(double seconds)
    {
        var (h, m) = FormatHm(seconds);
        return h > 0 ? $"{h} ч {m} мин" : $"{m} мин";
    }

    private static string PluralRu(int n, string f1, string f2, string f5)
    {
        n = Math.Abs(n);
        if (n % 10 == 1 && n % 100 != 11)
        {
            return f1;
        }

        if (n % 10 is >= 2 and <= 4 && (n % 100 < 10 || n % 100 >= 20))
        {
            return f2;
        }

        return f5;
    }

    private static (int ActiveDays, int BestLen, string StreakSub, int EveningPct) CalcStreaksAndHours(
        List<DateTime> dates)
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
            streakSub = $"{bestStart.Day} {Date.MonthsGen[bestStart.Month]}";
        }
        else if (bestStart.Month == bestEnd.Month)
        {
            streakSub = $"подряд, с {bestStart.Day} по {bestEnd.Day} {Date.MonthsGen[bestEnd.Month]}";
        }
        else
        {
            streakSub = $"подряд, с {bestStart.Day} {Date.MonthsGen[bestStart.Month]} по {bestEnd.Day} {Date.MonthsGen[bestEnd.Month]}";
        }

        var eveningPlays = dates.Count(d => d.Hour is >= 18 and <= 23);
        var eveningPct = (int)Math.Round((eveningPlays / (double)dates.Count) * 100.0);
        return (uniqueDays.Count, bestLen, streakSub, eveningPct);
    }


    private sealed class MediaStat
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public double Seconds { get; set; }

        public int Plays { get; set; }
    }
}
