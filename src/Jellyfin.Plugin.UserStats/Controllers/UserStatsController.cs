using Jellyfin.Plugin.UserStats.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.UserStats.Controllers;

[ApiController]
[Authorize]
[Route("[controller]")]
public class UserStatsController(IUserStatsService service) : ControllerBase
{
    private readonly IUserStatsService _service = service;


    [HttpGet("Users")]
    public IActionResult GetUsers()
    {
        return Ok(_service.GetUsers());
    }

    [HttpGet("Report")]
    public IActionResult GetReport([FromQuery] Guid? userId, [FromQuery] int? year)
    {
        var report = _service.BuildReport(userId, year);
        return report is null
            ? NotFound(new { error = "Пользователь не найден" })
            : Ok(report);
    }
}
