using Microsoft.EntityFrameworkCore;
using SiteWatch.Core.Entities;

namespace SiteWatch.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Check> Checks => Set<Check>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Client>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
        });

        b.Entity<Site>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Url).HasMaxLength(500).IsRequired();
            e.Property(x => x.Tags).HasMaxLength(500);
            e.Property(x => x.WordPressVersion).HasMaxLength(20);
            e.Property(x => x.CurrentStatus).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.SeoReportJson).HasColumnType("longtext");
            e.Ignore(x => x.TagList);
            e.HasOne(x => x.Client).WithMany(c => c.Sites).HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            // Worker picks due sites with this index
            e.HasIndex(x => new { x.IsActive, x.NextCheckAt });
        });

        b.Entity<Check>(e =>
        {
            e.Property(x => x.Error).HasMaxLength(300);
            e.HasOne(x => x.Site).WithMany(s => s.Checks).HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Cascade);
            // Covers every uptime / response-time window query: WHERE SiteId = ? AND CheckedAt >= ?
            e.HasIndex(x => new { x.SiteId, x.CheckedAt });
            // Global (all sites) dashboard windows
            e.HasIndex(x => x.CheckedAt);
        });

        b.Entity<Incident>(e =>
        {
            e.Property(x => x.Cause).HasMaxLength(300);
            e.Ignore(x => x.IsOpen);
            e.HasOne(x => x.Site).WithMany(s => s.Incidents).HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Cascade);
            // Fast lookup of the open incident: WHERE SiteId = ? AND EndedAt IS NULL
            e.HasIndex(x => new { x.SiteId, x.EndedAt });
            e.HasIndex(x => x.StartedAt);
        });

        b.Entity<Report>(e =>
        {
            e.Property(x => x.Provider).HasMaxLength(30);
            e.Property(x => x.Content).HasColumnType("longtext");
            e.HasOne(x => x.Site).WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.SiteId, x.CreatedAt });
        });

        b.Entity<User>(e =>
        {
            e.Property(x => x.Username).HasMaxLength(50).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(100).IsRequired();
            e.Property(x => x.Role).HasMaxLength(20);
            e.HasIndex(x => x.Username).IsUnique();
        });
    }
}
