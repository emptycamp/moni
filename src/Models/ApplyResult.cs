namespace Moni.Models;

/// <summary>Outcome of applying a profile: which monitors were enabled and which were absent.</summary>
internal sealed record ApplyResult(
    IReadOnlyList<MonitorConfig> Applied,
    IReadOnlyList<MonitorConfig> Missing);
