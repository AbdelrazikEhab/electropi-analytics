using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ElectroPi.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> opt) : base(opt) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<RawData> RawData => Set<RawData>();
    public DbSet<DailyStat> DailyStats => Set<DailyStat>();
}

public class User
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public string? Name { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class RawData
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Date { get; set; }
    public string Page { get; set; } = default!;
    public int Users { get; set; }
    public int Sessions { get; set; }
    public int Views { get; set; }
    public double PerformanceScore { get; set; }
    public int LCPms { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
}

public class DailyStat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Date { get; set; }
    public int TotalUsers { get; set; }
    public int TotalSessions { get; set; }
    public int TotalViews { get; set; }
    public double AvgPerformance { get; set; }
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
}
