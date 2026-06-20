using Moni.Domain.Models;

namespace Moni.Application.Models;

public sealed class SystemStatus
{
    private SystemStatus(
        IReadOnlyList<string> profileNames,
        DefaultRule? defaultRule,
        IReadOnlyList<MonitorStatus> monitors,
        string? monitorsUnavailableReason)
    {
        ProfileNames = profileNames;
        DefaultRule = defaultRule;
        Monitors = monitors;
        MonitorsUnavailableReason = monitorsUnavailableReason;
    }

    public IReadOnlyList<string> ProfileNames { get; }

    public DefaultRule? DefaultRule { get; }

    public IReadOnlyList<MonitorStatus> Monitors { get; }

    public string? MonitorsUnavailableReason { get; }

    public bool MonitorsAvailable => MonitorsUnavailableReason is null;

    public static SystemStatus WithMonitors(
        IReadOnlyList<string> profileNames, DefaultRule? defaultRule, IReadOnlyList<MonitorStatus> monitors) =>
        new(profileNames, defaultRule, monitors, monitorsUnavailableReason: null);

    public static SystemStatus WithoutMonitors(
        IReadOnlyList<string> profileNames, DefaultRule? defaultRule, string reason) =>
        new(profileNames, defaultRule, monitors: [], reason);
}
