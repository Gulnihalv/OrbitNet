using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using OrbitNet.Api.Auth;

namespace OrbitNet.Api.Endpoints;

/// <summary>
/// GitHub girişi. <c>/auth/callback</c> OAuth ara katmanı tarafından karşılanır; bu dosyada yalnızca
/// girişi başlatan ve çıkışı yapan uçlar vardır.
/// </summary>
public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth").WithTags("Auth").ExcludeFromDescription();
        group.MapGet("/login", Login);
        group.MapPost("/logout", LogoutAsync);
        return app;
    }

    private static IResult Login(HttpContext http, IConfiguration configuration, string? returnUrl = null)
    {
        var target = SafeReturnUrl(returnUrl);

        // Development'ta herkes zaten test kullanıcısıdır.
        var environment = http.RequestServices.GetRequiredService<IHostEnvironment>();
        if (environment.IsDevelopment())
        {
            return TypedResults.LocalRedirect(target);
        }

        if (!AuthSetup.IsGitHubConfigured(configuration))
        {
            return TypedResults.Problem(
                title: "GitHub girişi ayarlanmamış.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        return TypedResults.Challenge(
            new AuthenticationProperties { RedirectUri = target }, [AuthSetup.GitHubScheme]);
    }

    private static async Task LogoutAsync(HttpContext http)
    {
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        http.Response.StatusCode = StatusCodes.Status204NoContent;
    }

    /// <summary>Açık yönlendirme olmasın diye yalnızca bu alan adındaki yollar kabul edilir.</summary>
    internal static string SafeReturnUrl(string? returnUrl) =>
        returnUrl is { Length: > 0 } url
        && url[0] == '/'
        && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))
            ? url
            : "/";
}
