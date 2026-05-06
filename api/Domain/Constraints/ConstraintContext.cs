namespace MealPlanner.Api.Domain.Constraints;

public sealed record ConstraintContext(
    Recipe Recipe,
    UserPreferences User);

public sealed record UserPreferences(
    IReadOnlySet<string> RequiredTagSlugs,
    uint? MaxCaloriesPerServing,
    decimal? MaxCostInr);
