namespace Moni.Models;

/// <summary>Current state of one connected monitor, as reported by <c>moni list</c>.</summary>
internal sealed record MonitorStatus(
    string DevicePath, string FriendlyName, bool Active,
    uint Width, uint Height, uint RefreshNum, uint RefreshDen, int X, int Y, bool Primary);
