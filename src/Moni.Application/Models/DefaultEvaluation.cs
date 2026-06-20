using Moni.Domain.Models;

namespace Moni.Application.Models;

public sealed class DefaultEvaluation(
    int connectedCount, DefaultRule rule, bool holds, string targetProfile, ApplyResult applied)
{
    public int ConnectedCount { get; } = connectedCount;
    public DefaultRule Rule { get; } = rule;
    public bool Holds { get; } = holds;
    public string TargetProfile { get; } = targetProfile;
    public ApplyResult Applied { get; } = applied;
}
