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

    // Получает сервис через DI, чтобы методы контроллера могли работать с данными.
    public AccountController(BugTrackerService service)
    {
        _service = service;
    }

    // POST /api/account/register: регистрирует пользователя и сразу входит в систему; нужен для формы регистрации.
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        var user = await _service.RegisterUserAsync(request.Name, request.Surname, request.Email, request.Password);
        await HttpContext.SignInAsync(user.ToPrincipal());
        return Ok(UserResponse.From(user));
    }

    // POST /api/account/login: проверяет email и пароль и выдаёт cookie; нужен для формы входа.
    [HttpPost("login")]
    public async Task<ActionResult<UserResponse>> Login(LoginRequest request)
    {
        var user = await _service.AuthenticateAsync(request.Email, request.Password);
        await HttpContext.SignInAsync(user.ToPrincipal());
        return Ok(UserResponse.From(user));
    }

    // POST /api/account/logout: удаляет cookie аутентификации; нужен для кнопки выхода.
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    // GET /api/account/me: отдаёт текущего пользователя по cookie; нужен фронтенду, чтобы понять, выполнен ли вход.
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
