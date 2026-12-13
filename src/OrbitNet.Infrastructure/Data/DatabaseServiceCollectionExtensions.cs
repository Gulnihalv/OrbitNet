using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace OrbitNet.Infrastructure.Data;

public static class DatabaseServiceCollectionExtensions
{
    public static IServiceCollection AddOrbitNetDatabase(this IServiceCollection services) =>
        services.AddDbContext<OrbitNetDbContext>((provider, options) =>
            options.UseOrbitNetPostgres(
                provider.GetRequiredService<IConfiguration>().GetConnectionString("Postgres")));
}
