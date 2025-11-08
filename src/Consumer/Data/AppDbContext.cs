using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ElectroPi.Consumer.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> opt) : base(opt) { }
    public DbSet<RawData> RawData => Set<RawData>();
    public DbSet<DailyStat> DailyStats => Set<DailyStat>();
}

public class RawData
{
    [Key]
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
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Date { get; set; }
    public int TotalUsers { get; set; }
    public int TotalSessions { get; set; }
    public int TotalViews { get; set; }
    public double AvgPerformance { get; set; }
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
}
