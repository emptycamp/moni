using System.Globalization;
using Moni.Models;

namespace Moni.Cli;

/// <summary>Formats monitors for console output.</summary>
internal static class OutputFormat
{
    public static string Monitor(MonitorConfig m) =>
        $"{Label(m.FriendlyName, m.DevicePath)}  {m.Width}x{m.Height}@{Hz(m.RefreshNumerator, m.RefreshDenominator)}Hz" +
        $"  ({m.X},{m.Y}){(m.Primary ? "  *primary" : "")}";

    public static string Monitor(MonitorStatus m) => m.Active
        ? $"[on]  {Label(m.FriendlyName, m.DevicePath)}  {m.Width}x{m.Height}@{Hz(m.RefreshNum, m.RefreshDen)}Hz" +
          $"  ({m.X},{m.Y}){(m.Primary ? "  *primary" : "")}"
        : $"[off] {Label(m.FriendlyName, m.DevicePath)}";

    public static string Label(string friendly, string devicePath) =>
        string.IsNullOrWhiteSpace(friendly) ? devicePath : friendly;

    private static string Hz(uint num, uint den) =>
        den == 0 ? "?" : Math.Round((double)num / den).ToString(CultureInfo.InvariantCulture);
}
