using BugTracker.Auth;
using BugTracker.Dtos.Projects;
using BugTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Controllers;

[ApiController]
[Authorize]
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly BugTrackerService _service;

    // Получает сервис через DI, чтобы методы контроллера могли работать с данными.
    public ProjectsController(BugTrackerService service)
    {
        _service = service;
    }

    // GET /api/projects: отдаёт проекты, в которых состоит текущий пользователь; нужен для списка проектов.
    [HttpGet]
    public async Task<ActionResult<List<ProjectResponse>>> GetMine()
    {
        var projects = await _service.GetProjectsAsync(User.GetUserId());
        return Ok(projects.Select(ProjectResponse.From).ToList());
    }

    // GET /api/projects/{key}: отдаёт один проект по ключу, если пользователь в нём участвует; нужен для шапки страниц проекта.
    [HttpGet("{key}")]
    public async Task<ActionResult<ProjectResponse>> Get(string key)
    {
        var project = await _service.GetProjectAsync(User.GetUserId(), key);
        return Ok(ProjectResponse.From(project));
    }

    // POST /api/projects: создаёт проект; нужен для формы создания проекта.
    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> Create(CreateProjectRequest request)
    {
        var project = await _service.CreateProjectAsync(User.GetUserId(), request.Name, request.Key, request.RepositoryUrl, request.Description);
        return Ok(ProjectResponse.From(project));
    }
}
