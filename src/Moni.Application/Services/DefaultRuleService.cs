using Moni.Application.Exceptions;
using Moni.Application.Models;
using Moni.Domain.Abstractions;
using Moni.Domain.Models;

namespace Moni.Application.Services;

public sealed class DefaultRuleService(IDisplayService display, IProfileStore store, ProfileService profiles)
{
    public DefaultEvaluation EvaluateAndApply()
    {
        DefaultRule rule = store.LoadDefault()
            ?? throw new UsageException("no default rule is set");

        int connectedCount = display.ConnectedMonitorCount();
        bool holds = rule.Evaluate(connectedCount);
        string targetProfile = holds ? rule.TrueProfile : rule.FalseProfile;

        ApplyResult applied = profiles.Apply(targetProfile);

        return new DefaultEvaluation(connectedCount, rule, holds, targetProfile, applied);
    }

    public DefaultRuleUpdate Set(string spec, string trueProfile, string falseProfile)
    {
        if (string.IsNullOrWhiteSpace(trueProfile) || string.IsNullOrWhiteSpace(falseProfile))
        {
            throw new UsageException("a default rule needs both a true profile and a false profile");
        }

        if (!DefaultRule.TryCreate(spec, trueProfile, falseProfile, out DefaultRule rule, out string error))
        {
            throw new UsageException(error);
        }

        store.SaveDefault(rule);

        List<string> missingProfiles = FindMissingProfiles(trueProfile, falseProfile);

        return new DefaultRuleUpdate(rule, missingProfiles);
    }

    private List<string> FindMissingProfiles(string trueProfile, string falseProfile)
    {
        var missingProfiles = new List<string>();

        foreach (string profileName in new[] { trueProfile, falseProfile })
        {
            bool profileExists = store.LoadProfile(profileName) is not null;
            if (!profileExists)
            {
                missingProfiles.Add(profileName);
            }
        }

        return missingProfiles;
    }
}
