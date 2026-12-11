using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SiteWatch.Infrastructure.Data;

/// <summary>Lets `dotnet ef` build migrations without a live database.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySql("Server=localhost;Database=sitewatch;User=root;Password=root;", DbConfig.ServerVersion)
            .Options;
        return new AppDbContext(options);
    }
}

public static class DbConfig
{
    // Fixed version so migrations never need to auto-detect against a running server.
    public static readonly MySqlServerVersion ServerVersion = new(new Version(8, 0, 36));
}
