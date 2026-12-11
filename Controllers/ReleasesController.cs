using BugTracker.Auth;
using BugTracker.Dtos.Releases;
using BugTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Controllers;

[ApiController]
[Authorize]
[Route("api/projects/{key}/releases")]
public class ReleasesController : ControllerBase
{
    private readonly BugTrackerService _service;

    // Получает сервис через DI, чтобы методы контроллера могли работать с данными.
    public ReleasesController(BugTrackerService service)
    {
        _service = service;
    }

    // GET /api/projects/{key}/releases: отдаёт релизы проекта; нужен для страницы релизов и выбора релиза.
    [HttpGet]
    public async Task<ActionResult<List<ReleaseResponse>>> GetAll(string key)
    {
        var releases = await _service.GetReleasesAsync(User.GetUserId(), key);
        return Ok(releases.Select(ReleaseResponse.From).ToList());
    }

    // POST /api/projects/{key}/releases: добавляет релиз с версией и датой; нужен для формы создания релиза.
    [HttpPost]
    public async Task<ActionResult<ReleaseResponse>> Add(string key, AddReleaseRequest request)
    {
        var release = await _service.AddReleaseAsync(User.GetUserId(), key, request.Version, request.DueDate);
        return Ok(ReleaseResponse.From(release));
    }

    // POST /api/projects/{key}/releases/{version}/release: помечает релиз выпущенным (тимлидом); нужен для кнопки «Выпустить».
    [HttpPost("{version}/release")]
    public async Task<IActionResult> MarkReleased(string key, string version)
    {
        await _service.MarkReleasedAsync(User.GetUserId(), key, version);
        return NoContent();
    }
}
