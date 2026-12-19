using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using OrbitNet.Infrastructure.Data;

namespace OrbitNet.Api.Auth;

internal static class AuthSetup
{
    public const string GitHubScheme = "GitHub";
    public const string CallbackPath = "/auth/callback";
    private const string ClientIdKey = "Auth:GitHub:ClientId";
    private const string ClientSecretKey = "Auth:GitHub:ClientSecret";

    /// <summary>Development'ta sabit test kullanıcısı; diğer ortamlarda çerez + GitHub OAuth.</summary>
    public static IServiceCollection AddOrbitNetAuth(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton<AnonymousIdentity>();

        if (environment.IsDevelopment())
        {
            services.AddAuthentication(DevAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, DevAuthenticationHandler>(
                    DevAuthenticationHandler.SchemeName, null);
            return services;
        }

        var authentication = services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "orbitnet_auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromDays(30);
                options.SlidingExpiration = true;

                // API'de yönlendirme yerine 401/403 dönülür.
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

        if (IsGitHubConfigured(configuration))
        {
            authentication.AddOAuth(GitHubScheme, options =>
            {
                options.ClientId = configuration[ClientIdKey]!;
                options.ClientSecret = configuration[ClientSecretKey]!;
                options.CallbackPath = CallbackPath;
                options.AuthorizationEndpoint = "https://github.com/login/oauth/authorize";
                options.TokenEndpoint = "https://github.com/login/oauth/access_token";
                options.UserInformationEndpoint = "https://api.github.com/user";
                options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                // Kapsam istenmez: yalnızca herkese açık profil (kimlik, kullanıcı adı, avatar) okunur.
                options.Events.OnCreatingTicket = SignInAsync;
            });
        }

        return services;
    }

    public static bool IsGitHubConfigured(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration[ClientIdKey])
        && !string.IsNullOrWhiteSpace(configuration[ClientSecretKey]);

    private static async Task SignInAsync(OAuthCreatingTicketContext context)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.AccessToken);
        // GitHub API'si User-Agent olmayan istekleri reddeder.
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("OrbitNet", "1.0"));

        using var response = await context.Backchannel.SendAsync(request, context.HttpContext.RequestAborted);
        response.EnsureSuccessStatusCode();
        using var profile = JsonDocument.Parse(await response.Content.ReadAsStringAsync(context.HttpContext.RequestAborted));

        var root = profile.RootElement;
        var login = root.GetProperty("login").GetString()
            ?? throw new InvalidOperationException("GitHub kullanıcı adı boş döndü.");
        var avatar = root.TryGetProperty("avatar_url", out var avatarElement) ? avatarElement.GetString() : null;

        var services = context.HttpContext.RequestServices;
        var userId = await UserSignIn.CompleteAsync(
            services.GetRequiredService<OrbitNetDbContext>(),
            root.GetProperty("id").GetInt64(),
            login,
            avatar,
            services.GetRequiredService<AnonymousIdentity>().Read(context.HttpContext),
            context.HttpContext.RequestAborted);

        context.Identity!.AddClaim(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));
        context.Identity.AddClaim(new Claim(ClaimTypes.Name, login));
    }
}
