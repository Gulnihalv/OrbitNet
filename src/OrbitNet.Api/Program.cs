using OrbitNet.Api;
using OrbitNet.Api.Endpoints;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Rag;
using OrbitNet.Infrastructure.Llm;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOrbitNetLlm(builder.Configuration);
builder.Services.AddOrbitNetRag(builder.Configuration);
builder.Services.AddOrbitNetDatabase();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapHealthEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapDevEndpoints();
    await app.MigrateAndSeedDatabaseAsync(app.Lifetime.ApplicationStopping);
}

await app.RunAsync();

// WebApplicationFactory tabanlı testler için.
public partial class Program;
