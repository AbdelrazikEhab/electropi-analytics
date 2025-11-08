namespace ElectroPi.Shared.Models;

public record AnalyticsRecord
{
    public string Page { get; init; } = default!;
    public string Date { get; init; } = default!;
    public int Users { get; init; }
    public int Sessions { get; init; }
    public int Views { get; init; }
    public double PerformanceScore { get; init; }
    public int LCPms { get; init; }
}
