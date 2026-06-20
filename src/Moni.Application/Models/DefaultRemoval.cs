namespace Moni.Application.Models;

/// <summary>What 'moni default remove' actually removed, so the command can report it accurately.</summary>
public sealed class DefaultRemoval(bool ruleRemoved, bool startupTaskRemoved)
{
    public bool RuleRemoved { get; } = ruleRemoved;
    public bool StartupTaskRemoved { get; } = startupTaskRemoved;
}
