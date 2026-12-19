using System.Text.Json.Serialization;
using OrbitNet.Api;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Chat;
using OrbitNet.Api.Endpoints;
using OrbitNet.Api.Limits;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Llm;
using OrbitNet.Infrastructure.Rag;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOrbitNetLlm(builder.Configuration);
builder.Services.AddOrbitNetRag(builder.Configuration);
builder.Services.AddOrbitNetDatabase();
builder.Services.AddScoped<ChatStream>();
builder.Services.AddOptions<QuizOptions>()
    .Bind(builder.Configuration.GetSection(QuizOptions.SectionName))
    .Validate(
        o => o.PassScore is >= 1 and <= QuizOptions.QuestionCount,
        $"Quiz:PassScore 1 ile {QuizOptions.QuestionCount} arasında olmalı.")
    .ValidateOnStart();
builder.Services.Configure<PointsOptions>(builder.Configuration.GetSection(PointsOptions.SectionName));
builder.Services.AddOrbitNetOpenApi();
// Sayılar OpenAPI'de "integer | string" yerine yalnızca sayı görünsün.
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);

// Development'ta sabit test kullanıcısı; diğer ortamlarda çerez + GitHub OAuth.
builder.Services.AddOrbitNetAuth(builder.Configuration, builder.Environment);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOptions<LimitsOptions>()
    .Bind(builder.Configuration.GetSection(LimitsOptions.SectionName))
    .PostConfigure(o =>
    {
        // Geliştirmede anahtar istenmez; yayında zorunludur (aşağıdaki doğrulama).
        if (builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(o.Secret))
        {
            o.Secret = "development-only-secret";
        }
    })
    .Validate(o => !string.IsNullOrWhiteSpace(o.Secret), "Limits:Secret ayarlanmalı (user-secrets ya da Limits__Secret).")
    .Validate(
        o => o.AnonymousQuestionsPerDay >= 0 && o.AnonymousQuizzesPerDay >= 0
            && o.UserQuestionsPerDay >= 0 && o.UserQuizzesPerDay >= 0,
        "Limits: günlük haklar negatif olamaz.")
    .Validate(o => TimeZoneInfo.TryFindSystemTimeZoneById(o.TimeZone, out _), "Limits:TimeZone geçerli bir saat dilimi olmalı.")
    .ValidateOnStart();
builder.Services.Configure<BudgetOptions>(builder.Configuration.GetSection(BudgetOptions.SectionName));
builder.Services.AddSingleton<DayWindow>();
builder.Services.AddScoped<UsageLimiter>();
builder.Services.AddScoped<BudgetGuard>();

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException bad
        ? bad.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();

// Web arayüzü API ile aynı alan adından sunulur; CORS açılmaz.
// Arayüz henüz derlenmemişse (wwwroot yok) API yalnız başına çalışır.
var hasWebApp = Directory.Exists(app.Environment.WebRootPath);
if (hasWebApp)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthEndpoints();
app.MapAuthEndpoints();
app.MapLimitsEndpoints();
app.MapChatEndpoints();
app.MapChaptersEndpoints();
app.MapTasksEndpoints();
app.MapQuizzesEndpoints();
app.MapMeEndpoints();
app.MapStatsEndpoints();
app.MapFeedbackEndpoints();
app.MapOpenApi();

if (app.Environment.IsDevelopment())
{
    app.MapDevEndpoints();
    app.MapScalarApiReference();
    await app.MigrateAndSeedDatabaseAsync(app.Lifetime.ApplicationStopping);
}

// Bilinmeyen API yolları arayüze düşmez.
app.MapFallback("/api/{**path}", () => Results.NotFound()).ExcludeFromDescription();
if (hasWebApp)
{
    app.MapFallbackToFile("index.html");
}

await app.RunAsync();

// WebApplicationFactory tabanlı testler için.
public partial class Program;
