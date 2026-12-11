using System.Security.Claims;
using BugTracker.Domain.Entities;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace BugTracker.Auth;

public static class UserClaims
{
    // Строит ClaimsPrincipal с идентификатором пользователя; нужен, чтобы записать пользователя в cookie при входе.
    public static ClaimsPrincipal ToPrincipal(this User user)
    {
        var identity = new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()) },
            CookieAuthenticationDefaults.AuthenticationScheme);

        return new ClaimsPrincipal(identity);
    }

    // Достаёт Guid пользователя из claims текущего запроса; нужен контроллерам, чтобы знать, кто делает запрос.
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (value is null || !Guid.TryParse(value, out var id))
            throw new InvalidOperationException("В cookie нет идентификатора пользователя.");

        return id;
    }
}
