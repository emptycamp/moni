using Moni.Application.Exceptions;
using Moni.Domain.Abstractions;
using Moni.Domain.Models;

namespace Moni.Application.Services;

public sealed class MonitorService(IDisplayService display)
{
    public ToggleResult Toggle(IReadOnlyList<int> monitorIds)
    {
        if (monitorIds.Count == 0)
        {
            throw new UsageException("specify at least one monitor id");
        }

        IReadOnlyList<MonitorStatus> monitors = display.Status();
        List<string> devicePaths = ResolveDevicePaths(monitorIds, monitors);

        return display.Toggle(devicePaths);
    }

    private static List<string> ResolveDevicePaths(
        IReadOnlyList<int> monitorIds, IReadOnlyList<MonitorStatus> monitors)
    {
        var devicePaths = new List<string>(monitorIds.Count);

        foreach (int id in monitorIds)
        {
            bool idIsKnown = id >= 1 && id <= monitors.Count;
            if (!idIsKnown)
            {
                throw new UsageException($"no monitor with id {id}");
            }

            devicePaths.Add(monitors[id - 1].DevicePath);
        }

        return devicePaths;
    }
}
