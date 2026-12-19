using System.Security.Claims;
using OrbitNet.Api.Contracts;
using OrbitNet.Api.Limits;

namespace OrbitNet.Api.Endpoints;

public static class LimitsEndpoints
{
    public static IEndpointRouteBuilder MapLimitsEndpoints(this IEndpointRouteBuilder app)
    {
        // Girişsiz ziyaretçi de kalan hakkını görebilsin diye /api/me'den ayrıdır.
        app.MapGet("/api/limits", GetAsync)
            .WithTags("Limits")
            .WithName("GetLimits")
            .Produces<LimitsResponse>();
        return app;
    }

    private static async Task<IResult> GetAsync(
        HttpContext http, ClaimsPrincipal user, UsageLimiter limiter, CancellationToken ct) =>
        TypedResults.Ok(await limiter.GetAsync(http, user, ct));
}
