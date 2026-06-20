namespace Moni.Domain.Models;

/// <summary>Verbatim <c>DISPLAYCONFIG_VIDEO_SIGNAL_INFO</c>, stored so an exact mode can be re-applied.</summary>
public sealed record TargetSignal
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
