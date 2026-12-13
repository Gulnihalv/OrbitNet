using System.Security.Claims;

namespace OrbitNet.Api.Auth;

internal static class CurrentUser
{
    /// <summary>Giriş yapılmamışsa null.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
