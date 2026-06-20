namespace Moni.Domain.Models;

public sealed record MonitorStatus(
    string DevicePath, string FriendlyName, bool Active,
    uint Width, uint Height, uint RefreshNum, uint RefreshDen, int X, int Y, bool Primary);
