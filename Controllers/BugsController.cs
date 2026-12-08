using BugTracker.Auth;
using BugTracker.Domain.Entities;
using BugTracker.Domain.Enums;
using BugTracker.Dtos.Bugs;
using BugTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.StaticFiles;

namespace BugTracker.Controllers;

[ApiController]
[Authorize]
[Route("api/projects/{key}/bugs")]
public class BugsController : ControllerBase
{
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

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

    [HttpGet("similar")]
    public async Task<ActionResult<List<BugListItemResponse>>> GetSimilar(string key, [FromQuery] string? title)
    {
        var bugs = await _service.FindSimilarBugsAsync(User.GetUserId(), key, title ?? string.Empty);
        var today = _service.GetToday();
        return Ok(bugs.Select(b => BugListItemResponse.From(b, today)).ToList());
    }

    [HttpGet("{code}")]
    public async Task<ActionResult<BugDetailsResponse>> Get(string key, string code)
    {
        var (bug, viewer) = await _service.GetBugAsync(User.GetUserId(), key, code);
        return Ok(BugDetailsResponse.From(bug, viewer, _service.GetToday()));
    }

    [HttpPost]
    public async Task<ActionResult<BugDetailsResponse>> Create(string key, CreateBugRequest request)
    {
        var userId = User.GetUserId();
        var created = await _service.CreateBugAsync(userId, key, request.Title, request.Description,
            request.Steps, request.ExpectedResult, request.ActualResult,
            request.Severity, request.Priority, request.FoundIn);

        var (bug, viewer) = await _service.GetBugAsync(userId, key, created.GetCode());
        return CreatedAtAction(nameof(Get), new { key = bug.Project.Key, code = bug.GetCode() },
            BugDetailsResponse.From(bug, viewer, _service.GetToday()));
    }

    [HttpPost("{code}/comments")]
    public async Task<ActionResult<CommentResponse>> AddComment(string key, string code, AddCommentRequest request)
    {
        var comment = await _service.AddCommentAsync(User.GetUserId(), key, code, request.Text);
        return Ok(CommentResponse.From(comment));
    }

    [HttpPost("{code}/attachments")]
    [RequestSizeLimit(Attachment.MaxSizeBytes + 1048576)]
    public async Task<ActionResult<AttachmentResponse>> UploadAttachment(
        string key, string code, IFormFile file, [FromForm, BindRequired] AttachmentKind kind)
    {
        await using var content = file.OpenReadStream();
        var attachment = await _service.AddAttachmentAsync(User.GetUserId(), key, code,
            kind, file.FileName, file.Length, content);

        return CreatedAtAction(nameof(DownloadAttachment), new { key, code, id = attachment.Id },
            AttachmentResponse.From(attachment));
    }

    [HttpPost("{code}/plan")]
    public async Task<IActionResult> Plan(string key, string code, PlanBugRequest request)
    {
        await _service.PlanBugAsync(User.GetUserId(), key, code, request.Priority, request.Basis,
            request.Note, request.Release, request.Deadline, request.AssigneeUserId);
        return NoContent();
    }

    [HttpPost("{code}/reject")]
    public async Task<IActionResult> Reject(string key, string code, RejectBugRequest request)
    {
        await _service.RejectBugAsync(User.GetUserId(), key, code, request.Reason, request.DuplicateOf, request.Comment);
        return NoContent();
    }

    [HttpPost("{code}/assign")]
    public async Task<IActionResult> Assign(string key, string code, AssignBugRequest request)
    {
        await _service.AssignBugAsync(User.GetUserId(), key, code, request.UserId);
        return NoContent();
    }

    [HttpPost("{code}/take")]
    public async Task<IActionResult> Take(string key, string code)
    {
        await _service.TakeBugAsync(User.GetUserId(), key, code);
        return NoContent();
    }

    [HttpPost("{code}/submit")]
    public async Task<IActionResult> Submit(string key, string code, SubmitFixRequest request)
    {
        await _service.SubmitFixAsync(User.GetUserId(), key, code, request.Release, request.Links, request.Comment);
        return NoContent();
    }

    [HttpPost("{code}/verify")]
    public async Task<IActionResult> Verify(string key, string code, VerifyFixRequest request)
    {
        await _service.VerifyFixAsync(User.GetUserId(), key, code, request.Result, request.Release, request.Reason);
        return NoContent();
    }

    [HttpGet("{code}/attachments/{id:guid}")]
    public async Task<IActionResult> DownloadAttachment(string key, string code, Guid id)
    {
        var (attachment, content) = await _service.OpenAttachmentAsync(User.GetUserId(), key, code, id);

        if (!ContentTypes.TryGetContentType(attachment.FileName, out var contentType))
            contentType = "application/octet-stream";

        return File(content, contentType, attachment.FileName);
    }
}
