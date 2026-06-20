namespace Moni.Domain.Models;

public sealed record DefaultRule
{
    // Longest operators first so a leading "<=" is not mistaken for "<".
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

    public static bool TryCreate(
        string spec, string trueProfile, string falseProfile, out DefaultRule rule, out string error)
    {
        rule = null!;

        int colonIndex = spec.IndexOf(':');
        if (colonIndex <= 0)
        {
            error = "rule must look like '<key>:<condition>', e.g. 'count:<6'";
            return false;
        }

        string key = spec[..colonIndex];
        if (!key.Equals("count", StringComparison.OrdinalIgnoreCase))
        {
            error = $"unknown rule key '{key}'; only 'count' is supported";
            return false;
        }

        string condition = spec[(colonIndex + 1)..];
        string? @operator = Array.Find(Operators, condition.StartsWith);
        if (@operator is null || !int.TryParse(condition.AsSpan(@operator.Length), out int value))
        {
            error = "condition must be an operator (<, <=, >, >=, =, !=) followed by a number, e.g. '<6'";
            return false;
        }

        rule = new DefaultRule
        {
            Key = "count",
            Operator = @operator,
            Value = value,
            TrueProfile = trueProfile,
            FalseProfile = falseProfile,
        };
        error = "";
        return true;
    }
}
