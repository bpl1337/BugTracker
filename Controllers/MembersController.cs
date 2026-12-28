using BugTracker.Auth;
using BugTracker.Dtos.Members;
using BugTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Controllers;

[ApiController]
[Authorize]
[Route("api/projects/{key}/members")]
public class MembersController : ControllerBase
{
    private readonly BugTrackerService _service;

    public MembersController(BugTrackerService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<MemberResponse>>> GetAll(string key)
    {
        var members = await _service.GetMembersAsync(User.GetUserId(), key);
        return Ok(members.Select(MemberResponse.From).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<MemberResponse>> Add(string key, AddMemberRequest request)
    {
        var membership = await _service.AddMemberAsync(User.GetUserId(), key, request.Email, request.Role);
        return Ok(MemberResponse.From(membership));
    }

    [HttpPut("{userId:guid}/role")]
    public async Task<IActionResult> ChangeRole(string key, Guid userId, ChangeMemberRoleRequest request)
    {
        await _service.ChangeMemberRoleAsync(User.GetUserId(), key, userId, request.Role);
        return NoContent();
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Remove(string key, Guid userId)
    {
        await _service.RemoveMemberAsync(User.GetUserId(), key, userId);
        return NoContent();
    }
}
