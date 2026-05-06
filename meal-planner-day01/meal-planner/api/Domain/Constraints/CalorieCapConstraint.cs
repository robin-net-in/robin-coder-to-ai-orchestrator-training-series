namespace MealPlanner.Api.Domain.Constraints;

public sealed class CalorieCapConstraint : IConstraint
{
    public string Name => "calorie-cap";
    public ConstraintKind Kind => ConstraintKind.Soft;
    public double Weight => 1d;

    public ConstraintResult Evaluate(ConstraintContext ctx)
    {
        var cap = ctx.User.MaxCaloriesPerServing;
        var actual = ctx.Recipe.CaloriesKcal;

        if (cap is null || actual is null)
            return ConstraintResult.Pass(Name, score: 1d, reason: "no cap or unknown calories");

        if (actual <= cap)
            return ConstraintResult.Pass(Name, score: 1d, reason: $"{actual} kcal <= {cap} cap");

        var ceiling = cap.Value * 1.5;
        if (actual >= ceiling)
            return ConstraintResult.Pass(Name, score: 0d, reason: $"{actual} kcal >= 150% of cap");

        var over = actual.Value - cap.Value;
        var slack = ceiling - cap.Value;
        var score = 1d - (over / slack);
        return ConstraintResult.Pass(Name, score: score, reason: $"{actual} kcal over {cap} cap");
    }
}
