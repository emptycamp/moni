using ConsoleAppFramework;
using Moni.Application.Exceptions;
using Moni.Application.Models;
using Moni.Application.Services;
using Moni.Domain;
using Moni.Domain.Models;

namespace Moni.Cli;

internal sealed class MoniCommands(
    ProfileService profiles,
    MonitorService monitors,
    DefaultRuleService defaultRules)
{
    // Names that would collide with a moni subcommand, making 'moni <name>' ambiguous.
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "snapshot", "list", "delete", "default", "toggle", "help", "version",
    };

    /// <summary>Apply a preset: enable its monitors with their saved layout, disable all others.</summary>
    /// <param name="name">Name of the preset to apply.</param>
    [Command("")]
    public void Apply([Argument] string name) => ShowApplied(name, profiles.Apply(name));

    /// <summary>Save the current display layout as a preset.</summary>
    /// <param name="name">Name to save the preset under.</param>
    [Command("snapshot")]
    public void Snapshot([Argument] string name)
    {
        if (ReservedNames.Contains(name))
        {
            throw new UsageException($"'{name}' is a reserved command name");
        }

        Profile profile = profiles.CreateSnapshot(name);

        Console.WriteLine($"Saved profile '{name}' ({profile.Monitors.Count} active monitor(s)):");
        foreach (MonitorConfig monitor in profile.Monitors)
        {
            Console.WriteLine("  " + MonitorFormatter.Describe(monitor));
        }
    }

    /// <summary>Show saved presets, the default rule, and connected monitors.</summary>
    [Command("list")]
    public void List()
    {
        SystemStatus status = profiles.GetStatus();

        if (status.ProfileNames.Count == 0)
        {
            Console.WriteLine("No profiles saved.");
        }
        else
        {
            Console.WriteLine("Profiles:");
            foreach (string profileName in status.ProfileNames)
            {
                Console.WriteLine("  " + profileName);
            }
        }

        if (status.DefaultRule is { } rule)
        {
            Console.WriteLine($"Default rule: {rule.Describe()}");
        }

        Console.WriteLine();

        if (!status.MonitorsAvailable)
        {
            Console.WriteLine($"Monitors: unavailable ({status.MonitorsUnavailableReason})");
            return;
        }

        Console.WriteLine($"Monitors ({status.Monitors.Count} connected):");
        for (int i = 0; i < status.Monitors.Count; i++)
        {
            // The 1-based position is the id 'moni toggle' expects (see MonitorService.Toggle).
            Console.WriteLine($"  {i + 1}. {MonitorFormatter.Describe(status.Monitors[i])}");
        }
    }

    /// <summary>Alias for 'list'.</summary>
    [Command("ls")]
    public void Ls() => List();

    /// <summary>Delete a saved preset.</summary>
    /// <param name="name">Name of the preset to delete.</param>
    [Command("delete")]
    public void Delete([Argument] string name)
    {
        profiles.Delete(name);
        Console.WriteLine($"Deleted '{name}'.");
    }

    /// <summary>Toggle monitors on/off by id (from 'moni list'), staying within the active-display limit.</summary>
    /// <param name="ids">Monitor ids to flip, e.g. 'moni toggle 1 3 4'.</param>
    [Command("toggle")]
    public void Toggle([Argument] params int[] ids)
    {
        ToggleResult result = monitors.Toggle(ids);

        Console.WriteLine($"{result.Active.Count} monitor(s) now active:");
        foreach (MonitorStatus monitor in result.Active)
        {
            Console.WriteLine("  " + MonitorFormatter.Describe(monitor));
        }

        foreach (MonitorStatus monitor in result.AutoDisabled)
        {
            string label = MonitorFormatter.Label(monitor.FriendlyName, monitor.DevicePath);
            Console.WriteLine($"  - switched off to stay within {DisplayLimits.MaxActiveMonitors}: {label}");
        }
    }

    /// <summary>
    /// With no arguments, evaluate the saved default rule and apply the chosen preset. With arguments,
    /// set the rule, e.g. 'moni default count:<6 work solo' (only the 'count' key is supported), which
    /// also installs a startup task so the rule is re-applied at every boot (prompts for elevation).
    /// </summary>
    /// <param name="rule">Condition as 'key:operator+number', e.g. 'count:<6'. Omit to evaluate.</param>
    /// <param name="trueProfile">Preset to apply when the condition holds.</param>
    /// <param name="falseProfile">Preset to apply otherwise.</param>
    [Command("default")]
    public void Default(
        [Argument] string rule = "", [Argument] string trueProfile = "", [Argument] string falseProfile = "")
    {
        if (rule.Length == 0)
        {
            DefaultEvaluation evaluation = defaultRules.EvaluateAndApply();
            DefaultRule evaluated = evaluation.Rule;

            Console.WriteLine(
                $"{evaluation.ConnectedCount} monitor(s) connected; " +
                $"{evaluated.Key}{evaluated.Operator}{evaluated.Value} is " +
                $"{evaluation.Holds} -> applying '{evaluation.TargetProfile}'.");

            ShowApplied(evaluation.TargetProfile, evaluation.Applied);
        }
        else
        {
            string executablePath = Environment.ProcessPath
                ?? throw new UsageException("could not determine the moni executable path");

            DefaultRuleUpdate update = defaultRules.Set(rule, trueProfile, falseProfile, executablePath);

            Console.WriteLine($"Default rule saved: {update.Rule.Describe()}");
            Console.WriteLine("Startup task installed: 'moni default' will run at every boot.");
            foreach (string profileName in update.MissingProfiles)
            {
                Console.WriteLine($"  note: profile '{profileName}' does not exist yet.");
            }
        }
    }

    /// <summary>Remove the saved default rule and its startup task (prompts for elevation if needed).</summary>
    [Command("default remove")]
    public void DefaultRemove()
    {
        DefaultRemoval removal = defaultRules.Remove();

        Console.WriteLine(removal.RuleRemoved ? "Removed the default rule." : "No default rule was set.");
        Console.WriteLine(
            removal.StartupTaskRemoved ? "Removed the startup task." : "No startup task was installed.");
    }

    private static void ShowApplied(string name, ApplyResult result)
    {
        Console.WriteLine($"Applied '{name}': {result.Applied.Count} monitor(s) enabled, rest disabled.");

        foreach (MonitorConfig monitor in result.Applied)
        {
            Console.WriteLine("  + " + MonitorFormatter.Describe(monitor));
        }

        foreach (MonitorConfig monitor in result.Missing)
        {
            string label = MonitorFormatter.Label(monitor.FriendlyName, monitor.DevicePath);
            Console.WriteLine($"  ! not connected, skipped: {label}");
        }
    }
}
