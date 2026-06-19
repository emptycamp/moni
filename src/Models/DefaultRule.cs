namespace Moni.Models;

/// <summary>
/// A condition on a display metric that selects one of two profiles for <c>moni default</c>.
/// Currently the only supported key is <c>count</c> (connected-monitor count, disabled included).
/// </summary>
internal sealed record DefaultRule
{
    private static readonly string[] Operators = ["<=", ">=", "==", "!=", "<", ">", "="];

    public string Key { get; init; } = "count";
    public string Operator { get; init; } = "";
    public int Value { get; init; }
    public string TrueProfile { get; init; } = "";
    public string FalseProfile { get; init; } = "";

    public bool Evaluate(int actual) => Operator switch
    {
        "<" => actual < Value,
        "<=" => actual <= Value,
        ">" => actual > Value,
        ">=" => actual >= Value,
        "=" or "==" => actual == Value,
        "!=" => actual != Value,
        _ => false,
    };

    public string Describe() => $"{Key}{Operator}{Value} ? '{TrueProfile}' : '{FalseProfile}'";

    /// <summary>Parses a <c>key:condition</c> spec (e.g. <c>count:&lt;6</c>) into a rule.</summary>
    public static bool TryCreate(
        string spec, string trueProfile, string falseProfile, out DefaultRule rule, out string error)
    {
        rule = new DefaultRule();

        int colon = spec.IndexOf(':');
        if (colon <= 0)
        {
            error = "rule must look like '<key>:<condition>', e.g. 'count:<6'";
            return false;
        }

        var key = spec[..colon];
        if (!key.Equals("count", StringComparison.OrdinalIgnoreCase))
        {
            error = $"unknown rule key '{key}'; only 'count' is supported";
            return false;
        }

        var condition = spec[(colon + 1)..];
        var op = Array.Find(Operators, condition.StartsWith);
        if (op is null || !int.TryParse(condition.AsSpan(op.Length), out int value))
        {
            error = "condition must be an operator (<, <=, >, >=, =, !=) followed by a number, e.g. '<6'";
            return false;
        }

        rule = new DefaultRule
        {
            Key = "count",
            Operator = op,
            Value = value,
            TrueProfile = trueProfile,
            FalseProfile = falseProfile,
        };
        error = "";
        return true;
    }
}
