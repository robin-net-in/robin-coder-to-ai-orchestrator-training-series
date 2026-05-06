namespace MealPlanner.Api.Domain.Constraints;

public enum ConstraintKind
{
    /// <summary>Boolean filter — failure rejects the candidate.</summary>
    Hard,
    /// <summary>Scoring rule — affects ranking only, never rejects.</summary>
    Soft
}

public interface IConstraint
{
    string Name { get; }
    ConstraintKind Kind { get; }

    double Weight => 1d;

    ConstraintResult Evaluate(ConstraintContext ctx);
}
