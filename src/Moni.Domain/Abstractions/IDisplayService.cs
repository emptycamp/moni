using Moni.Domain.Models;

namespace Moni.Domain.Abstractions;

public interface IDisplayService
{
    Profile Snapshot();

    /// <summary>
    /// Enables the profile's monitors with their saved layout and disables every other connected
    /// monitor. Returns which monitors were applied and which were absent.
    /// </summary>
    ApplyResult Apply(Profile profile);

    /// <summary>
    /// Flips the on/off state of the given monitors (by device path), switching others off as needed
    /// to keep at most <see cref="DisplayLimits.MaxActiveMonitors"/> active. Monitors turned on
    /// explicitly take priority over ones already active.
    /// </summary>
    ToggleResult Toggle(IReadOnlyList<string> devicePaths);

    /// <summary>Counts every connected monitor, including ones that are currently disabled.</summary>
    int ConnectedMonitorCount();

    IReadOnlyList<MonitorStatus> Status();
}
