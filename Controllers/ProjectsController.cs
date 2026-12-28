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

    public ProjectsController(BugTrackerService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProjectResponse>>> GetMine()
    {
        var projects = await _service.GetProjectsAsync(User.GetUserId());
        return Ok(projects.Select(ProjectResponse.From).ToList());
    }

    [HttpGet("{key}")]
    public async Task<ActionResult<ProjectResponse>> Get(string key)
    {
        var project = await _service.GetProjectAsync(User.GetUserId(), key);
        return Ok(ProjectResponse.From(project));
    }

    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> Create(CreateProjectRequest request)
    {
        var project = await _service.CreateProjectAsync(User.GetUserId(), request.Name, request.Key, request.RepositoryUrl, request.Description);
        return Ok(ProjectResponse.From(project));
    }
}
