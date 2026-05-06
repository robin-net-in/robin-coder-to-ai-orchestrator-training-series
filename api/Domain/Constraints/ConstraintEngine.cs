namespace MealPlanner.Api.Domain.Constraints;

public sealed class ConstraintEngine
{
    private readonly IReadOnlyList<IConstraint> _constraints;

    public ConstraintEngine(IEnumerable<IConstraint> constraints)
    {
        _constraints = constraints.ToList();
    }

    public EvaluationResult Evaluate(ConstraintContext ctx)
    {
        var details = new List<ConstraintResult>(_constraints.Count);
        var accepted = true;

        foreach (var c in _constraints.Where(c => c.Kind == ConstraintKind.Hard))
        {
            var r = c.Evaluate(ctx);
            details.Add(r);
            if (r.Outcome == ConstraintOutcome.Reject) accepted = false;
        }

        double weightedSum = 0, weightTotal = 0;
        foreach (var c in _constraints.Where(c => c.Kind == ConstraintKind.Soft))
        {
            var r = c.Evaluate(ctx);
            details.Add(r);
            weightedSum += r.Score * c.Weight;
            weightTotal += c.Weight;
        }

        var score = accepted && weightTotal > 0 ? weightedSum / weightTotal : 0d;
        return new EvaluationResult(accepted, score, details);
    }

    public IReadOnlyList<(Recipe Recipe, EvaluationResult Result)> RankCandidates(
        IEnumerable<Recipe> candidates, UserPreferences user)
    {
        return candidates
            .Select(r => (Recipe: r, Result: Evaluate(new ConstraintContext(r, user))))
            .Where(x => x.Result.Accepted)
            .OrderByDescending(x => x.Result.Score)
            .ToList();
    }
}
