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


    [HttpGet("Report")]
    public IActionResult GetReport(
        [FromQuery] Guid? userId,
        [FromQuery] int? year,
        [FromQuery] string? lang)
    {
        var report = _service.BuildReport(userId, year, lang);
        return report is null
            ? NotFound(new { error = "User not found" })
            : Ok(report);
    }

    [AllowAnonymous]
    [HttpGet("Script")]
    public IActionResult GetScript()
    {
        var stream = _service.GetScriptStream();
        return stream is null
            ? NotFound()
            : File(stream, "application/javascript; charset=utf-8");
    }

    [HttpGet("Translations")]
    public IActionResult GetTranslations([FromQuery] string? lang)
    {
        var stream = _service.GetTranslationsStream(lang);
        return stream is null
            ? NotFound()
            : File(stream, "application/json; charset=utf-8");
    }

    [HttpGet("Users")]
    public IActionResult GetUsers()
    {
        return Ok(_service.GetUsers());
    }
}
