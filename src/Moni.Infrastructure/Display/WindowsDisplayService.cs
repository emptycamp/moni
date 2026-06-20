using Moni.Domain;
using Moni.Domain.Abstractions;
using Moni.Domain.Exceptions;
using Moni.Domain.Models;
using Moni.Infrastructure.Display.Interop;
using static Moni.Infrastructure.Display.Interop.NativeMethods;

namespace Moni.Infrastructure.Display;

public sealed unsafe class WindowsDisplayService : IDisplayService
{
    public Profile Snapshot()
    {
        var (paths, modes) = Query(QDC_ONLY_ACTIVE_PATHS);
        var monitors = new List<MonitorConfig>();

        foreach (var p in paths)
        {
            if ((p.flags & DISPLAYCONFIG_PATH_ACTIVE) == 0) continue;
            if (!TryFindMode(modes, MODE_INFO_TYPE_SOURCE, p.sourceInfo.adapterId, p.sourceInfo.id, out var srcMode))
                continue;
            if (!TryGetTargetName(p.targetInfo.adapterId, p.targetInfo.id, out var name))
                continue;

            var s = srcMode.u.sourceMode;
            var signal = TryFindMode(modes, MODE_INFO_TYPE_TARGET, p.targetInfo.adapterId, p.targetInfo.id, out var tgt)
                ? ToSignal(tgt.u.targetMode.targetVideoSignalInfo)
                : null;

            monitors.Add(new MonitorConfig
            {
                DevicePath = name.DevicePath,
                FriendlyName = name.FriendlyName,
                EdidManufactureId = name.Mfg,
                EdidProductCodeId = name.Product,
                ConnectorInstance = name.ConnectorInstance,
                OutputTechnology = p.targetInfo.outputTechnology,
                X = s.position.x,
                Y = s.position.y,
                Width = s.width,
                Height = s.height,
                PixelFormat = s.pixelFormat,
                Primary = s.position is { x: 0, y: 0 },
                RefreshNumerator = p.targetInfo.refreshRate.Numerator,
                RefreshDenominator = p.targetInfo.refreshRate.Denominator,
                Rotation = p.targetInfo.rotation,
                Scaling = p.targetInfo.scaling,
                ScanLineOrdering = p.targetInfo.scanLineOrdering,
                Signal = signal,
            });
        }

        if (monitors.Count == 0)
            throw new InvalidOperationException("No active displays were found to snapshot.");

        monitors.Sort((a, b) => b.Primary.CompareTo(a.Primary));
        return new Profile { Monitors = monitors };
    }

    public ApplyResult Apply(Profile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var (paths, _) = Query(QDC_ALL_PATHS);
        int n = paths.Length;

        // Each path's monitor device path is the key we match a wanted monitor against. QDC_ALL_PATHS
        // lists many paths per target, so resolve the name once per target and skip unavailable ones.
        var keys = new string?[n];
        var nameByTarget = new Dictionary<(uint, int, uint), string?>();
        for (int i = 0; i < n; i++)
        {
            if (paths[i].targetInfo.targetAvailable == 0) continue;

            var target = Key(paths[i].targetInfo.adapterId, paths[i].targetInfo.id);
            if (!nameByTarget.TryGetValue(target, out string? name))
            {
                name = TryGetTargetName(paths[i].targetInfo.adapterId, paths[i].targetInfo.id, out var nm)
                    ? nm.DevicePath : null;
                nameByTarget[target] = name;
            }

            keys[i] = name;
        }

        DumpPaths("query QDC_ALL_PATHS", paths, keys);

        // Assign each wanted monitor to one path entry, each on a distinct GPU source so the
        // monitors extend rather than clone.
        var chosen = new MonitorConfig?[n];
        var usedSources = new HashSet<(uint, int, uint)>();
        var applied = new List<MonitorConfig>();
        var missing = new List<MonitorConfig>();

        foreach (var m in profile.Monitors)
        {
            int pick = -1;
            for (int i = 0; i < n; i++)
            {
                if (chosen[i] is not null) continue;
                if (!string.Equals(keys[i], m.DevicePath, StringComparison.OrdinalIgnoreCase)) continue;
                var src = paths[i].sourceInfo;
                if (!usedSources.Add(Key(src.adapterId, src.id))) continue;
                pick = i;
                break;
            }

            if (pick < 0) missing.Add(m);
            else { chosen[pick] = m; applied.Add(m); }
        }

        if (DebugEnabled)
        {
            for (int i = 0; i < n; i++)
                if (chosen[i] is not null)
                    Trace($"assigned {keys[i]} -> path[{i}] (source {paths[i].sourceInfo.id})");
            foreach (var miss in missing)
                Trace($"unplaced {miss.DevicePath} (no free source)");
        }

        CompleteEnabledMonitors(paths, chosen);

        if (applied.Count == 0)
            throw new InvalidOperationException(
                "None of this profile's monitors are currently connected — refusing to disable every display.");

        const uint flags = SDC_APPLY | SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_SAVE_TO_DATABASE | SDC_ALLOW_CHANGES;

        var modes = BuildModes(paths, chosen, includeTargetModes: true);
        DumpPaths("submit (faithful)", paths, keys);
        DumpModes(modes);
        int err = SetConfig(paths, modes, flags);
        Trace($"SetDisplayConfig(faithful) -> err={err}");

        if (err != ERROR_SUCCESS)
        {
            modes = BuildModes(paths, chosen, includeTargetModes: false);
            DumpPaths("submit (source-only + force re-enum)", paths, keys);
            DumpModes(modes);
            err = SetConfig(paths, modes, flags | SDC_FORCE_MODE_ENUMERATION);
            Trace($"SetDisplayConfig(source-only + force) -> err={err}");
        }

        if (err != ERROR_SUCCESS)
            throw new DisplayException(Win32Error.Describe("SetDisplayConfig", err));

        return new ApplyResult(applied, missing);
    }

    public ToggleResult Toggle(IReadOnlyList<string> devicePaths)
    {
        ArgumentNullException.ThrowIfNull(devicePaths);

        var before = Status();
        var connected = before.ToDictionary(m => m.DevicePath, StringComparer.OrdinalIgnoreCase);
        var toggle = new HashSet<string>(devicePaths, StringComparer.OrdinalIgnoreCase);

        foreach (var p in toggle)
            if (!connected.ContainsKey(p))
                throw new InvalidOperationException("A selected monitor is no longer connected.");

        var activeNow = new HashSet<string>(
            before.Where(m => m.Active).Select(m => m.DevicePath), StringComparer.OrdinalIgnoreCase);
        var currentConfig = Snapshot().Monitors.ToDictionary(m => m.DevicePath, StringComparer.OrdinalIgnoreCase);

        // Monitors the user is turning on win the available slots; they carry no saved mode, so Apply
        // fills in each one's preferred resolution before handing the config to Windows.
        var enabling = toggle.Where(p => !activeNow.Contains(p))
            .Select(p => new MonitorConfig { DevicePath = p, FriendlyName = connected[p].FriendlyName })
            .ToList();

        if (enabling.Count > DisplayLimits.MaxActiveMonitors)
            throw new InvalidOperationException(
                $"Cannot enable {enabling.Count} monitors; at most {DisplayLimits.MaxActiveMonitors} can be active at once.");

        // Monitors that stay on fill the remaining slots; the rest are switched off to make room.
        var staying = before
            .Where(m => m.Active && !toggle.Contains(m.DevicePath) && currentConfig.ContainsKey(m.DevicePath))
            .Select(m => currentConfig[m.DevicePath])
            .OrderByDescending(m => m.Primary).ThenBy(m => m.X)
            .ToList();

        int room = DisplayLimits.MaxActiveMonitors - enabling.Count;
        var autoOffPaths = staying.Skip(room).Select(m => m.DevicePath).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Staying monitors first so the assignment keeps them on their current GPU source; the
        // enabled ones then take the free sources, instead of bumping a working monitor aside.
        var target = new List<MonitorConfig>(staying.Take(room));
        target.AddRange(enabling);
        if (target.Count == 0)
            throw new InvalidOperationException("Refusing to turn off every monitor.");

        if (DebugEnabled)
            Trace($"toggle: turning on [{string.Join(", ", enabling.Select(e => e.FriendlyName))}], " +
                $"keeping [{string.Join(", ", staying.Take(room).Select(s => s.FriendlyName))}]");

        Apply(new Profile { Monitors = target });

        var after = Status();
        return new ToggleResult(
            [.. after.Where(m => m.Active)],
            [.. before.Where(m => autoOffPaths.Contains(m.DevicePath))]);
    }

    public int ConnectedMonitorCount()
    {
        var (paths, _) = Query(QDC_ALL_PATHS);
        var targets = new HashSet<(uint, int, uint)>();
        foreach (var p in paths)
            if (p.targetInfo.targetAvailable != 0)
                targets.Add(Key(p.targetInfo.adapterId, p.targetInfo.id));
        return targets.Count;
    }

    public IReadOnlyList<MonitorStatus> Status()
    {
        var (paths, modes) = Query(QDC_ALL_PATHS);
        var byTarget = new Dictionary<(uint, int, uint), MonitorStatus>();

        foreach (var p in paths)
        {
            if (p.targetInfo.targetAvailable == 0) continue;
            var key = Key(p.targetInfo.adapterId, p.targetInfo.id);
            bool active = (p.flags & DISPLAYCONFIG_PATH_ACTIVE) != 0;

            // Keep the active path entry for a target; never overwrite it with an inactive one.
            if (byTarget.TryGetValue(key, out var existing) && existing.Active && !active) continue;
            if (!TryGetTargetName(p.targetInfo.adapterId, p.targetInfo.id, out var nm)) continue;

            if (active && TryFindMode(modes, MODE_INFO_TYPE_SOURCE, p.sourceInfo.adapterId, p.sourceInfo.id, out var sm))
            {
                var s = sm.u.sourceMode;
                byTarget[key] = new MonitorStatus(nm.DevicePath, nm.FriendlyName, true,
                    s.width, s.height, p.targetInfo.refreshRate.Numerator, p.targetInfo.refreshRate.Denominator,
                    s.position.x, s.position.y, s.position is { x: 0, y: 0 });
            }
            else if (!byTarget.ContainsKey(key))
            {
                byTarget[key] = new MonitorStatus(nm.DevicePath, nm.FriendlyName, false, 0, 0, 0, 0, 0, 0, false);
            }
        }

        return [.. byTarget.Values
            .OrderByDescending(m => m.Active)
            .ThenBy(m => m.X)
            .ThenBy(m => m.FriendlyName, StringComparer.OrdinalIgnoreCase)];
    }

    private static TargetSignal ToSignal(in DISPLAYCONFIG_VIDEO_SIGNAL_INFO v) => new()
    {
        PixelRate = v.pixelRate,
        HSyncNum = v.hSyncFreq.Numerator,
        HSyncDen = v.hSyncFreq.Denominator,
        VSyncNum = v.vSyncFreq.Numerator,
        VSyncDen = v.vSyncFreq.Denominator,
        ActiveCx = v.activeSize.cx,
        ActiveCy = v.activeSize.cy,
        TotalCx = v.totalSize.cx,
        TotalCy = v.totalSize.cy,
        VideoStandard = v.videoStandard,
        ScanLineOrdering = v.scanLineOrdering,
    };

    // A value-comparable identity for one adapter endpoint (source or target): its LUID plus id.
    private static (uint, int, uint) Key(LUID adapter, uint id) => (adapter.LowPart, adapter.HighPart, id);

    private static readonly bool DebugEnabled =
        Environment.GetEnvironmentVariable("MONI_DEBUG") is { } flag
        && (flag == "1" || flag.Equals("true", StringComparison.OrdinalIgnoreCase));

    // Diagnostic trace for the native display calls, enabled by setting MONI_DEBUG=1. Writes to stderr
    // next to the normal error output so a failing call can be inspected.
    private static void Trace(string message)
    {
        if (DebugEnabled) Console.Error.WriteLine($"moni[debug] {message}");
    }

    private static void DumpPaths(string label, DISPLAYCONFIG_PATH_INFO[] paths, string?[] keys)
    {
        if (!DebugEnabled) return;

        Trace($"{label}: {paths.Length} path(s)");
        for (int i = 0; i < paths.Length; i++)
        {
            var p = paths[i];
            bool active = (p.flags & DISPLAYCONFIG_PATH_ACTIVE) != 0;
            Trace($"  [{i}] {(active ? "ON " : "off")} " +
                $"src {p.sourceInfo.adapterId.LowPart}:{p.sourceInfo.adapterId.HighPart}/{p.sourceInfo.id} mode={ModeIdx(p.sourceInfo.modeInfoIdx)} | " +
                $"tgt {p.targetInfo.adapterId.LowPart}:{p.targetInfo.adapterId.HighPart}/{p.targetInfo.id} mode={ModeIdx(p.targetInfo.modeInfoIdx)} " +
                $"avail={p.targetInfo.targetAvailable} tech={p.targetInfo.outputTechnology} | {keys[i] ?? "?"}");
        }
    }

    private static void DumpModes(DISPLAYCONFIG_MODE_INFO[] modes)
    {
        if (!DebugEnabled) return;

        Trace($"  modes: {modes.Length}");
        for (int i = 0; i < modes.Length; i++)
        {
            var m = modes[i];
            if (m.infoType == MODE_INFO_TYPE_SOURCE)
            {
                var s = m.u.sourceMode;
                Trace($"    [{i}] source id={m.id} {s.width}x{s.height} pos=({s.position.x},{s.position.y}) fmt={s.pixelFormat}");
            }
            else
            {
                Trace($"    [{i}] target id={m.id} pixelRate={m.u.targetMode.targetVideoSignalInfo.pixelRate}");
            }
        }
    }

    private static string ModeIdx(uint idx) => idx == MODE_IDX_INVALID ? "INVALID" : $"{idx}";

    // A monitor toggled on carries no saved mode, but CCD cannot activate a path that has no source
    // mode (the 87 from a "bare" entry). Give each one its preferred resolution and signal, laid out
    // to the right of the already-placed monitors so the desktop does not overlap.
    private static void CompleteEnabledMonitors(DISPLAYCONFIG_PATH_INFO[] paths, MonitorConfig?[] chosen)
    {
        int rightEdge = 0;
        foreach (var c in chosen)
            if (c is { Width: > 0 } placed)
                rightEdge = Math.Max(rightEdge, placed.X + (int)placed.Width);

        for (int i = 0; i < chosen.Length; i++)
        {
            if (chosen[i] is not { Width: 0 } bare) continue;
            if (!TryGetPreferredMode(paths[i].targetInfo.adapterId, paths[i].targetInfo.id, out var pref) || pref.Width == 0)
                continue;

            chosen[i] = new MonitorConfig
            {
                DevicePath = bare.DevicePath,
                FriendlyName = bare.FriendlyName,
                Width = pref.Width,
                Height = pref.Height,
                X = rightEdge,
                Y = 0,
                PixelFormat = 4,
                RefreshNumerator = pref.Signal.VSyncNum,
                RefreshDenominator = pref.Signal.VSyncDen,
                Signal = pref.Signal,
            };
            Trace($"completed {bare.DevicePath} -> {pref.Width}x{pref.Height} at ({rightEdge},0)");
            rightEdge += (int)pref.Width;
        }
    }

    // Enables the chosen monitors and disables the rest. Mutates paths in place; returns the modes.
    private static DISPLAYCONFIG_MODE_INFO[] BuildModes(
        DISPLAYCONFIG_PATH_INFO[] paths, MonitorConfig?[] chosen, bool includeTargetModes)
    {
        var modes = new List<DISPLAYCONFIG_MODE_INFO>(chosen.Length * 2);

        for (int i = 0; i < paths.Length; i++)
        {
            var m = chosen[i];
            if (m is null)
            {
                paths[i].flags &= ~DISPLAYCONFIG_PATH_ACTIVE;
                paths[i].sourceInfo.modeInfoIdx = MODE_IDX_INVALID;
                paths[i].targetInfo.modeInfoIdx = MODE_IDX_INVALID;
                continue;
            }

            // Last resort: a monitor whose preferred mode could not be read still has no source mode.
            // Activate the path and let the driver try; if it can't, SetDisplayConfig surfaces the error.
            if (m.Width == 0)
            {
                paths[i].flags |= DISPLAYCONFIG_PATH_ACTIVE;
                paths[i].sourceInfo.modeInfoIdx = MODE_IDX_INVALID;
                paths[i].targetInfo.modeInfoIdx = MODE_IDX_INVALID;
                paths[i].targetInfo.rotation = 1;            // identity
                paths[i].targetInfo.scaling = 1;
                paths[i].targetInfo.scanLineOrdering = 1;
                continue;
            }

            var sourceMode = new DISPLAYCONFIG_MODE_INFO
            {
                infoType = MODE_INFO_TYPE_SOURCE,
                id = paths[i].sourceInfo.id,
                adapterId = paths[i].sourceInfo.adapterId,
            };
            sourceMode.u.sourceMode = new DISPLAYCONFIG_SOURCE_MODE
            {
                width = m.Width,
                height = m.Height,
                pixelFormat = m.PixelFormat == 0 ? 4u : m.PixelFormat, // default 32bpp
                position = new POINTL { x = m.X, y = m.Y },
            };
            uint srcIdx = (uint)modes.Count;
            modes.Add(sourceMode);

            uint tgtIdx = MODE_IDX_INVALID;
            if (includeTargetModes && m.Signal is { } sig)
            {
                var targetMode = new DISPLAYCONFIG_MODE_INFO
                {
                    infoType = MODE_INFO_TYPE_TARGET,
                    id = paths[i].targetInfo.id,
                    adapterId = paths[i].targetInfo.adapterId,
                };
                targetMode.u.targetMode = new DISPLAYCONFIG_TARGET_MODE
                {
                    targetVideoSignalInfo = new DISPLAYCONFIG_VIDEO_SIGNAL_INFO
                    {
                        pixelRate = sig.PixelRate,
                        hSyncFreq = new DISPLAYCONFIG_RATIONAL { Numerator = sig.HSyncNum, Denominator = sig.HSyncDen },
                        vSyncFreq = new DISPLAYCONFIG_RATIONAL { Numerator = sig.VSyncNum, Denominator = sig.VSyncDen },
                        activeSize = new DISPLAYCONFIG_2DREGION { cx = sig.ActiveCx, cy = sig.ActiveCy },
                        totalSize = new DISPLAYCONFIG_2DREGION { cx = sig.TotalCx, cy = sig.TotalCy },
                        videoStandard = sig.VideoStandard,
                        scanLineOrdering = sig.ScanLineOrdering,
                    },
                };
                tgtIdx = (uint)modes.Count;
                modes.Add(targetMode);
            }

            paths[i].flags |= DISPLAYCONFIG_PATH_ACTIVE;
            paths[i].sourceInfo.modeInfoIdx = srcIdx;
            paths[i].targetInfo.modeInfoIdx = tgtIdx;
            paths[i].targetInfo.refreshRate =
                new DISPLAYCONFIG_RATIONAL { Numerator = m.RefreshNumerator, Denominator = m.RefreshDenominator };
            paths[i].targetInfo.rotation = m.Rotation == 0 ? 1u : m.Rotation;
            paths[i].targetInfo.scaling = m.Scaling == 0 ? 1u : m.Scaling;
            paths[i].targetInfo.scanLineOrdering = m.ScanLineOrdering == 0 ? 1u : m.ScanLineOrdering;
        }

        return [.. modes];
    }

    private static int SetConfig(DISPLAYCONFIG_PATH_INFO[] paths, DISPLAYCONFIG_MODE_INFO[] modes, uint flags)
    {
        fixed (DISPLAYCONFIG_PATH_INFO* pp = paths)
        fixed (DISPLAYCONFIG_MODE_INFO* mp = modes)
            return SetDisplayConfig((uint)paths.Length, pp, (uint)modes.Length, mp, flags);
    }

    private static (DISPLAYCONFIG_PATH_INFO[] Paths, DISPLAYCONFIG_MODE_INFO[] Modes) Query(uint flags)
    {
        for (int attempt = 0; ; attempt++)
        {
            int e = GetDisplayConfigBufferSizes(flags, out uint pathCount, out uint modeCount);
            if (e != ERROR_SUCCESS) throw new DisplayException(Win32Error.Describe("GetDisplayConfigBufferSizes", e));

            var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
            var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];

            int q;
            fixed (DISPLAYCONFIG_PATH_INFO* pp = paths)
            fixed (DISPLAYCONFIG_MODE_INFO* mp = modes)
                q = QueryDisplayConfig(flags, ref pathCount, pp, ref modeCount, mp, 0);

            if (q == ERROR_SUCCESS)
            {
                if (pathCount != paths.Length) Array.Resize(ref paths, (int)pathCount);
                if (modeCount != modes.Length) Array.Resize(ref modes, (int)modeCount);
                return (paths, modes);
            }

            // The display set can change between the two calls; retry a few times.
            if (q == ERROR_INSUFFICIENT_BUFFER && attempt < 5) continue;
            throw new DisplayException(Win32Error.Describe("QueryDisplayConfig", q));
        }
    }

    private static bool TryFindMode(
        DISPLAYCONFIG_MODE_INFO[] modes, uint infoType, LUID adapter, uint id, out DISPLAYCONFIG_MODE_INFO found)
    {
        foreach (var m in modes)
            if (m.infoType == infoType && m.id == id && m.adapterId.Equals(adapter))
            {
                found = m;
                return true;
            }
        found = default;
        return false;
    }

    private readonly record struct TargetName(
        string DevicePath, string FriendlyName, uint Mfg, uint Product, uint ConnectorInstance);

    private static bool TryGetTargetName(LUID adapter, uint targetId, out TargetName name)
    {
        var pkt = default(DISPLAYCONFIG_TARGET_DEVICE_NAME);
        pkt.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
        pkt.header.size = (uint)sizeof(DISPLAYCONFIG_TARGET_DEVICE_NAME);
        pkt.header.adapterId = adapter;
        pkt.header.id = targetId;

        if (DisplayConfigGetDeviceInfo(&pkt) != ERROR_SUCCESS)
        {
            name = default;
            return false;
        }

        name = new TargetName(
            ReadFixed(pkt.monitorDevicePath, 128),
            ReadFixed(pkt.monitorFriendlyDeviceName, 64),
            pkt.edidManufactureId,
            pkt.edidProductCodeId,
            pkt.connectorInstance);
        return true;
    }

    private readonly record struct PreferredMode(uint Width, uint Height, TargetSignal Signal);

    private static bool TryGetPreferredMode(LUID adapter, uint targetId, out PreferredMode mode)
    {
        var pkt = default(DISPLAYCONFIG_TARGET_PREFERRED_MODE);
        pkt.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_PREFERRED_MODE;
        pkt.header.size = (uint)sizeof(DISPLAYCONFIG_TARGET_PREFERRED_MODE);
        pkt.header.adapterId = adapter;
        pkt.header.id = targetId;

        int e = DisplayConfigGetDeviceInfo(&pkt);
        if (e != ERROR_SUCCESS)
        {
            Trace($"preferred-mode query failed for target {targetId}: err={e}");
            mode = default;
            return false;
        }

        mode = new PreferredMode(pkt.width, pkt.height, ToSignal(pkt.targetMode.targetVideoSignalInfo));
        return true;
    }

    private static string ReadFixed(ushort* p, int max)
    {
        int len = 0;
        while (len < max && p[len] != 0) len++;
        return new string((char*)p, 0, len);
    }
}
