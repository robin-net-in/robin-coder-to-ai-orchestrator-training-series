namespace MealPlanner.Api.Domain.Constraints;

public sealed class DietaryTagConstraint : IConstraint
{
    public string Name => "dietary-tag-match";
    public ConstraintKind Kind => ConstraintKind.Hard;

    public ConstraintResult Evaluate(ConstraintContext ctx)
    {
        if (ctx.User.RequiredTagSlugs.Count == 0)
            return ConstraintResult.Pass(Name, reason: "no dietary requirements");

        var recipeTags = ctx.Recipe.RecipeTags
            .Select(rt => rt.Tag.Slug)
            .ToHashSet(StringComparer.Ordinal);

        var missing = ctx.User.RequiredTagSlugs
            .Where(slug => !recipeTags.Contains(slug))
            .ToArray();

        return missing.Length == 0
            ? ConstraintResult.Pass(Name, reason: $"matches {ctx.User.RequiredTagSlugs.Count} required tag(s)")
            : ConstraintResult.Reject(Name, $"missing required tag(s): {string.Join(", ", missing)}");
    }
}
