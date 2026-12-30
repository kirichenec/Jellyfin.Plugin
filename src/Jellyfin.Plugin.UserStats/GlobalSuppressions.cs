using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Minor Code Smell",
    "S3358:Ternary operators should not be nested",
    Justification = "Вложенный тернарный оператор оставлен для компактного выбора подписи по доле времени",
    Scope = "member",
    Target = "~M:Jellyfin.Plugin.UserStats.Services.UserStatsService.BuildHeroComment(System.Collections.Generic.IReadOnlyList{Jellyfin.Plugin.UserStats.Services.UserStatsService.MediaStat},System.Double)~System.String")]
