using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OrbitNet.Infrastructure.Data;

/// <summary>Yalnızca `dotnet ef` komutları için; migration üretmek veritabanı bağlantısı gerektirmez.</summary>
public sealed class OrbitNetDbContextFactory : IDesignTimeDbContextFactory<OrbitNetDbContext>
{
    public OrbitNetDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<OrbitNetDbContext>();
        builder.UseOrbitNetPostgres(Environment.GetEnvironmentVariable("ConnectionStrings__Postgres"));
        return new OrbitNetDbContext(builder.Options);
    }
}
