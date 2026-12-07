using BugTracker.Auth;
using BugTracker.Dtos.Account;
using BugTracker.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Controllers;

[ApiController]
[Route("api/account")]
public class AccountController : ControllerBase
{
    private readonly BugTrackerService _service;

    public AccountController(BugTrackerService service)
    {
        _service = service;
    }

    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        var user = await _service.RegisterUserAsync(request.Name, request.Surname, request.Email, request.Password);
        await HttpContext.SignInAsync(user.ToPrincipal());
        return Ok(UserResponse.From(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserResponse>> Login(LoginRequest request)
    {
        var user = await _service.AuthenticateAsync(request.Email, request.Password);
        await HttpContext.SignInAsync(user.ToPrincipal());
        return Ok(UserResponse.From(user));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me()
    {
        var user = await _service.FindUserAsync(User.GetUserId());

        if (user is null)
            return Unauthorized();

        return Ok(UserResponse.From(user));
    }
}
