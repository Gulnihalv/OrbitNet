using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;

namespace OrbitNet.Infrastructure.Data;

public static class OrbitNetDbContextOptions
{
    public static DbContextOptionsBuilder UseOrbitNetPostgres(this DbContextOptionsBuilder builder, string? connectionString) =>
        builder
            .UseNpgsql(connectionString, npgsql => npgsql.UseVector())
            .UseSnakeCaseNamingConvention();
}
