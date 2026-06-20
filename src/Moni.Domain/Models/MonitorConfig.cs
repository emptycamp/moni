namespace Moni.Domain.Models;

public sealed class MonitorConfig
{
    /// <summary>Stable Windows monitor device path — the key used to match a physical monitor.</summary>
    public string DevicePath { get; init; } = "";
    public string FriendlyName { get; init; } = "";
    public uint EdidManufactureId { get; init; }
    public uint EdidProductCodeId { get; init; }
    public uint ConnectorInstance { get; init; }
    public uint OutputTechnology { get; init; }

    /// <summary>Top-left position on the virtual desktop; (0,0) marks the primary monitor.</summary>
    public int X { get; init; }
    public int Y { get; init; }
    public uint Width { get; init; }
    public uint Height { get; init; }
    public uint PixelFormat { get; init; }
    public bool Primary { get; init; }

    public uint RefreshNumerator { get; init; }
    public uint RefreshDenominator { get; init; }
    public uint Rotation { get; init; }
    public uint Scaling { get; init; }
    public uint ScanLineOrdering { get; init; }

    public TargetSignal? Signal { get; init; }
}
