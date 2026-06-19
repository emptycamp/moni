using ConsoleAppFramework;
using Moni.Display;
using Moni.Models;
using Moni.Profiles;

namespace Moni.Cli;

/// <summary>
/// The moni commands. Each public method is a CLI command; ConsoleAppFramework generates the
/// dispatcher and <c>--help</c> from these signatures and their XML doc comments.
/// </summary>
internal sealed class MoniCommands(IDisplayService display, IProfileStore store)
{
    private static readonly HashSet<string> ReservedNames =
        new(StringComparer.OrdinalIgnoreCase) { "snapshot", "list", "delete", "default", "toggle", "help", "version" };

    /// <summary>Apply a preset: enable its monitors with their saved layout, disable all others.</summary>
    /// <param name="name">Name of the preset to apply.</param>
    [Command("")]
    public int Apply([Argument] string name) => Guarded(() => ApplyNamed(name));

    /// <summary>Save the current display layout as a preset.</summary>
    /// <param name="name">Name to save the preset under.</param>
    [Command("snapshot")]
    public int Snapshot([Argument] string name) => Guarded(() =>
    {
        if (!IsValidName(name, out var why)) return Fail(why);

        var profile = display.Snapshot();
        store.SaveProfile(name, profile);

        Console.WriteLine($"Saved profile '{name}' ({profile.Monitors.Count} active monitor(s)):");
        foreach (var m in profile.Monitors) Console.WriteLine("  " + OutputFormat.Monitor(m));
        return ExitCode.Success;
    });

    /// <summary>Show saved presets, the default rule, and connected monitors.</summary>
    [Command("list")]
    public int List() => Guarded(() =>
    {
        var profiles = store.ListProfiles();
        if (profiles.Count == 0) Console.WriteLine("No profiles saved.");
        else
        {
            Console.WriteLine("Profiles:");
            foreach (var p in profiles) Console.WriteLine("  " + p);
        }

        if (store.LoadDefault() is { } rule)
            Console.WriteLine($"Default rule: {rule.Describe()}");

        Console.WriteLine();
        try
        {
            var monitors = display.Status();
            Console.WriteLine($"Monitors ({monitors.Count} connected):");
            foreach (var m in monitors) Console.WriteLine("  " + OutputFormat.Monitor(m));
        }
        catch (DisplayException ex)
        {
            Console.WriteLine($"Monitors: unavailable ({ex.Message})");
        }
        return ExitCode.Success;
    });

    /// <summary>Delete a saved preset.</summary>
    /// <param name="name">Name of the preset to delete.</param>
    [Command("delete")]
    public int Delete([Argument] string name) => Guarded(() =>
    {
        if (!store.DeleteProfile(name)) return Fail($"no profile named '{name}'");
        Console.WriteLine($"Deleted '{name}'.");
        return ExitCode.Success;
    });

    /// <summary>Toggle monitors on/off by id (from 'moni list'), staying within the active-display limit.</summary>
    /// <param name="ids">Monitor ids to flip, e.g. 'moni toggle 1 3 4'.</param>
    [Command("toggle")]
    public int Toggle([Argument] params int[] ids) => Guarded(() =>
    {
        if (ids.Length == 0) return Fail("specify at least one monitor id (see 'moni list')");

        var monitors = display.Status();
        var paths = new List<string>();
        foreach (var id in ids)
        {
            if (id < 1 || id > monitors.Count) return Fail($"no monitor with id {id} (see 'moni list')");
            paths.Add(monitors[id - 1].DevicePath);
        }

        var result = display.Toggle(paths);
        Console.WriteLine($"{result.Active.Count} monitor(s) now active:");
        foreach (var m in result.Active) Console.WriteLine("  " + OutputFormat.Monitor(m));
        foreach (var m in result.AutoDisabled)
            Console.WriteLine(
                $"  - switched off to stay within {DisplayLimits.MaxActiveMonitors}: {OutputFormat.Label(m.FriendlyName, m.DevicePath)}");
        return ExitCode.Success;
    });

    /// <summary>
    /// With no arguments, evaluate the saved default rule and apply the chosen preset. With arguments,
    /// set the rule, e.g. 'moni default count:<6 work solo' (only the 'count' key is supported).
    /// </summary>
    /// <param name="rule">Condition as 'key:operator+number', e.g. 'count:<6'. Omit to evaluate.</param>
    /// <param name="trueProfile">Preset to apply when the condition holds.</param>
    /// <param name="falseProfile">Preset to apply otherwise.</param>
    [Command("default")]
    public int Default([Argument] string rule = "", [Argument] string trueProfile = "", [Argument] string falseProfile = "")
        => Guarded(() => rule.Length == 0
            ? EvaluateDefault()
            : SetDefault(rule, trueProfile, falseProfile));

    private int EvaluateDefault()
    {
        var rule = store.LoadDefault();
        if (rule is null) return Fail("no default rule set  (try 'moni default count:<6 work solo')");

        int count = display.ConnectedMonitorCount();
        bool holds = rule.Evaluate(count);
        var target = holds ? rule.TrueProfile : rule.FalseProfile;
        Console.WriteLine($"{count} monitor(s) connected; {rule.Key}{rule.Operator}{rule.Value} is {holds} -> applying '{target}'.");
        return ApplyNamed(target);
    }

    private int SetDefault(string spec, string trueProfile, string falseProfile)
    {
        if (string.IsNullOrWhiteSpace(trueProfile) || string.IsNullOrWhiteSpace(falseProfile))
            return Fail("usage: moni default <key>:<condition> <true_profile> <false_profile>");
        if (!DefaultRule.TryCreate(spec, trueProfile, falseProfile, out var rule, out var why))
            return Fail(why);

        store.SaveDefault(rule);
        Console.WriteLine($"Default rule saved: {rule.Describe()}");
        foreach (var pn in new[] { trueProfile, falseProfile })
            if (store.LoadProfile(pn) is null) Console.WriteLine($"  note: profile '{pn}' does not exist yet.");
        return ExitCode.Success;
    }

    private int ApplyNamed(string name)
    {
        var profile = store.LoadProfile(name);
        if (profile is null)
            return Fail($"no profile named '{name}'  (try 'moni list' or 'moni snapshot {name}')");

        var result = display.Apply(profile);
        Console.WriteLine($"Applied '{name}': {result.Applied.Count} monitor(s) enabled, rest disabled.");
        foreach (var m in result.Applied) Console.WriteLine("  + " + OutputFormat.Monitor(m));
        foreach (var m in result.Missing)
            Console.WriteLine($"  ! not connected, skipped: {OutputFormat.Label(m.FriendlyName, m.DevicePath)}");
        return ExitCode.Success;
    }

    private static int Guarded(Func<int> action)
    {
        try { return action(); }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"moni: {ex.Message}");
            return ExitCode.Error;
        }
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine($"moni: {message}");
        return ExitCode.Usage;
    }

    private static bool IsValidName(string name, out string error)
    {
        if (string.IsNullOrWhiteSpace(name)) { error = "profile name must not be empty"; return false; }
        if (ReservedNames.Contains(name)) { error = $"'{name}' is a reserved command name"; return false; }
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            error = "profile name contains invalid characters";
            return false;
        }
        error = "";
        return true;
    }
}
