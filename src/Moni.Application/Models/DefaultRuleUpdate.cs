using Moni.Domain.Models;

namespace Moni.Application.Models;

public sealed class DefaultRuleUpdate(DefaultRule rule, IReadOnlyList<string> missingProfiles)
{
    public DefaultRule Rule { get; } = rule;
    public IReadOnlyList<string> MissingProfiles { get; } = missingProfiles;
}
