namespace Moni.Models;

/// <summary>A saved display layout: which monitors are enabled and how each is configured.</summary>
internal sealed record Profile
{
    public int Version { get; init; } = 1;

    /// <summary>The monitors in this layout, primary first by convention.</summary>
    public IReadOnlyList<MonitorConfig> Monitors { get; init; } = [];
}
