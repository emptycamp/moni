namespace Moni.Domain.Models;

public sealed class ToggleResult(
    IReadOnlyList<MonitorStatus> active,
    IReadOnlyList<MonitorStatus> autoDisabled)
{
    public IReadOnlyList<MonitorStatus> Active { get; } = active;
    public IReadOnlyList<MonitorStatus> AutoDisabled { get; } = autoDisabled;
}
