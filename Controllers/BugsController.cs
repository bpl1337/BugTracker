using BugTracker.Auth;
using BugTracker.Domain.Enums;
using BugTracker.Dtos.Bugs;
using BugTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Controllers;

[ApiController]
[Authorize]
[Route("api/projects/{key}/bugs")]
public class BugsController : ControllerBase
{
    private readonly BugTrackerService _service;

    public BugsController(BugTrackerService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<BugListItemResponse>>> GetAll(
        string key, [FromQuery] BugFilter filter = BugFilter.All, [FromQuery] string? query = null)
    {
        var bugs = await _service.GetBugsAsync(User.GetUserId(), key, filter, query);
        var today = _service.GetToday();
        return Ok(bugs.Select(b => BugListItemResponse.From(b, today)).ToList());
    }

    [HttpGet("{code}")]
    public async Task<ActionResult<BugDetailsResponse>> Get(string key, string code)
    {
        var (bug, viewer) = await _service.GetBugAsync(User.GetUserId(), key, code);
        return Ok(BugDetailsResponse.From(bug, viewer, _service.GetToday()));
    }
}
