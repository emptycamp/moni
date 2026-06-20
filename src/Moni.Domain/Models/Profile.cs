namespace Moni.Domain.Models;

public sealed class Profile
{
    public int Version { get; init; } = 1;

    /// <summary>The monitors in this layout, primary first by convention.</summary>
    public IReadOnlyList<MonitorConfig> Monitors { get; init; } = [];
}
