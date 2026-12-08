using BugTracker.Domain.Entities;
using BugTracker.Domain.Enums;
using BugTracker.Dtos.Reference;
using BugTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BugTracker.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class ReferenceController : ControllerBase
{
    private readonly BugTrackerService _service;

    public ReferenceController(BugTrackerService service)
    {
        _service = service;
    }

    [HttpGet("today")]
    public ActionResult<TodayResponse> GetToday()
    {
        return Ok(new TodayResponse(_service.GetToday()));
    }

    [HttpGet("suggestions/priority")]
    public ActionResult<PriorityResponse> SuggestPriority([FromQuery, BindRequired] Severity severity)
    {
        return Ok(new PriorityResponse(Bug.SuggestPriority(severity).ToString()));
    }

    [HttpGet("suggestions/deadline")]
    public ActionResult<DeadlineResponse> SuggestDeadline([FromQuery, BindRequired] BugPriority priority)
    {
        return Ok(new DeadlineResponse(Bug.SuggestDeadline(priority, _service.GetToday())));
    }
}
