namespace Moni.Models;

/// <summary>
/// One monitor in a <see cref="Profile"/>: a stable identity used to match the physical monitor
/// at apply-time, plus its desktop placement and signal mode.
/// </summary>
internal sealed record MonitorConfig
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

    /// <summary>Exact signal timing captured at snapshot time, for a faithful restore.</summary>
    public TargetSignal? Signal { get; init; }
}

/// <summary>Verbatim <c>DISPLAYCONFIG_VIDEO_SIGNAL_INFO</c>; stored so an exact mode can be re-applied.</summary>
internal sealed record TargetSignal
{
    public ulong PixelRate { get; init; }
    public uint HSyncNum { get; init; }
    public uint HSyncDen { get; init; }
    public uint VSyncNum { get; init; }
    public uint VSyncDen { get; init; }
    public uint ActiveCx { get; init; }
    public uint ActiveCy { get; init; }
    public uint TotalCx { get; init; }
    public uint TotalCy { get; init; }
    public uint VideoStandard { get; init; }
    public uint ScanLineOrdering { get; init; }
}
