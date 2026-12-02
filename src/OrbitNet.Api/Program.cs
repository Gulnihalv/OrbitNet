using OrbitNet.Api.Endpoints;
using OrbitNet.Infrastructure.Fakes;
using OrbitNet.Infrastructure.Llm;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOrbitNetLlm(builder.Configuration);
builder.Services.AddOrbitNetRag(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapHealthEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapDevEndpoints();
}

app.Run();

// WebApplicationFactory tabanlı testler için.
public partial class Program;
