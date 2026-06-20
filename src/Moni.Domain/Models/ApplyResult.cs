namespace Moni.Domain.Models;

public sealed class ApplyResult(
    IReadOnlyList<MonitorConfig> applied,
    IReadOnlyList<MonitorConfig> missing)
{
    public IReadOnlyList<MonitorConfig> Applied { get; } = applied;
    public IReadOnlyList<MonitorConfig> Missing { get; } = missing;
}
