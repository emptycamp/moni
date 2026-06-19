namespace Moni.Models;

/// <summary>
/// Outcome of <c>moni toggle</c>: the monitors that ended up active and any that were switched off
/// automatically to stay within the simultaneous-display limit.
/// </summary>
internal sealed record ToggleResult(
    IReadOnlyList<MonitorStatus> Active,
    IReadOnlyList<MonitorStatus> AutoDisabled);
