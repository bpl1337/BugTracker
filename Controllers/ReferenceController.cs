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

    // Получает сервис через DI, чтобы методы контроллера могли работать с данными.
    public ReferenceController(BugTrackerService service)
    {
        _service = service;
    }

    // GET /api/today: отдаёт текущую дату сервера; нужен фронтенду, чтобы считать просроченные сроки так же, как бэкенд.
    [HttpGet("today")]
    public ActionResult<TodayResponse> GetToday()
    {
        return Ok(new TodayResponse(_service.GetToday()));
    }

    // GET /api/suggestions/priority: предлагает приоритет по серьёзности бага; нужен для автозаполнения приоритета в формах.
    [HttpGet("suggestions/priority")]
    public ActionResult<PriorityResponse> SuggestPriority([FromQuery, BindRequired] Severity severity)
    {
        return Ok(new PriorityResponse(Bug.SuggestPriority(severity).ToString()));
    }

    // GET /api/suggestions/deadline: предлагает срок исправления по приоритету; нужен для автозаполнения срока при планировании.
    [HttpGet("suggestions/deadline")]
    public ActionResult<DeadlineResponse> SuggestDeadline([FromQuery, BindRequired] BugPriority priority)
    {
        return Ok(new DeadlineResponse(Bug.SuggestDeadline(priority, _service.GetToday())));
    }
}
