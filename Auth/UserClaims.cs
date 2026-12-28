using System.Security.Claims;
using BugTracker.Domain.Entities;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace BugTracker.Auth;

public static class UserClaims
{
    public static ClaimsPrincipal ToPrincipal(this User user)
    {
        var identity = new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()) },
            CookieAuthenticationDefaults.AuthenticationScheme);

        return new ClaimsPrincipal(identity);
    }

    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (value is null || !Guid.TryParse(value, out var id))
            throw new InvalidOperationException("В cookie нет идентификатора пользователя.");

        return id;
    }
}
