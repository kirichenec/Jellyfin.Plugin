// Models/UserSummaryDto.cs
namespace Jellyfin.Plugin.UserStats.Models;

public sealed record UserSummaryDto(Guid Id, string Name);
