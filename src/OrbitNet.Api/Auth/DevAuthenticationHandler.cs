using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace OrbitNet.Api.Auth;

/// <summary>Her isteği sabit test kullanıcısıyla giriş yapmış sayar. Yalnızca Development'ta kaydedilir.</summary>
internal sealed class DevAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Dev";
    public const string Login = "test-astronot";

    /// <summary>GitHub kimlikleri pozitif olduğu için gerçek bir kullanıcıyla çakışmaz.</summary>
    public const long GithubId = -1;

    public static readonly Guid UserId = new("00000000-0000-4000-8000-000000000001");

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, UserId.ToString()), new Claim(ClaimTypes.Name, Login)],
            SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
