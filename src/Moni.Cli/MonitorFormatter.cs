using System.Globalization;
using Moni.Domain.Models;

namespace Moni.Cli;

internal static class MonitorFormatter
{
    public static string Describe(MonitorConfig monitor)
    {
        string label = Label(monitor.FriendlyName, monitor.DevicePath);
        string mode = Mode(monitor.Width, monitor.Height, monitor.RefreshNumerator, monitor.RefreshDenominator);
        string position = Position(monitor.X, monitor.Y);
        string primaryMarker = monitor.Primary ? "  *primary" : "";

        return $"{label}  {mode}  {position}{primaryMarker}";
    }

    public static string Describe(MonitorStatus monitor)
    {
        string label = Label(monitor.FriendlyName, monitor.DevicePath);

        if (!monitor.Active)
        {
            return $"[off] {label}";
        }

        string mode = Mode(monitor.Width, monitor.Height, monitor.RefreshNum, monitor.RefreshDen);
        string position = Position(monitor.X, monitor.Y);
        string primaryMarker = monitor.Primary ? "  *primary" : "";

        return $"[on]  {label}  {mode}  {position}{primaryMarker}";
    }

    public static string Label(string friendlyName, string devicePath) =>
        string.IsNullOrWhiteSpace(friendlyName) ? devicePath : friendlyName;

    private static string Mode(uint width, uint height, uint refreshNumerator, uint refreshDenominator) =>
        $"{width}x{height}@{Hz(refreshNumerator, refreshDenominator)}Hz";

    private static string Position(int x, int y) => $"({x},{y})";

    private static string Hz(uint numerator, uint denominator) =>
        denominator == 0 ? "?" : Math.Round((double)numerator / denominator).ToString(CultureInfo.InvariantCulture);
}
