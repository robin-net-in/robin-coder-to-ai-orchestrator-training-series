namespace MealPlanner.Api.Domain.Constraints;

public enum ConstraintOutcome { Pass, Reject }

public sealed record ConstraintResult(
    string ConstraintName,
    ConstraintOutcome Outcome,
    double Score,
    string? Reason)
{
    public static ConstraintResult Reject(string name, string reason) =>
        new(name, ConstraintOutcome.Reject, 0d, reason);

    public static ConstraintResult Pass(string name, double score = 1d, string? reason = null) =>
        new(name, ConstraintOutcome.Pass, score, reason);
}

public sealed record EvaluationResult(
    bool Accepted,
    double Score,
    IReadOnlyList<ConstraintResult> Details)
{
    public IEnumerable<ConstraintResult> Rejections =>
        Details.Where(d => d.Outcome == ConstraintOutcome.Reject);
}
