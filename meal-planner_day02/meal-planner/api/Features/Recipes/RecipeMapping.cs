using MealPlanner.Api.Domain;

namespace MealPlanner.Api.Features.Recipes;

internal static class RecipeMapping
{
    public static RecipeResponse ToResponse(this Recipe r) => new(
        r.Id, r.Slug, r.Title, r.Description,
        r.Servings, r.PrepMinutes, r.CookMinutes,
        r.CaloriesKcal, r.CostInr, r.SourceUrl,
        r.CreatedAt, r.UpdatedAt,
        r.RecipeIngredients
            .OrderBy(ri => ri.SortOrder)
            .Select(ri => new RecipeIngredientResponse(
                ri.Ingredient.Slug, ri.Ingredient.Name,
                ri.Quantity, ri.Unit, ri.Notes, ri.SortOrder))
            .ToList(),
        r.RecipeTags
            .Select(rt => new DietaryTagResponse(rt.Tag.Slug, rt.Tag.Label))
            .ToList());

    public static RecipeListItem ToListItem(this Recipe r) => new(
        r.Id, r.Slug, r.Title, r.CaloriesKcal, r.CostInr,
        r.RecipeTags.Select(rt => rt.Tag.Slug).ToList());
}
