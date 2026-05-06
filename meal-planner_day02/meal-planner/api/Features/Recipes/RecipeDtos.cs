namespace MealPlanner.Api.Features.Recipes;

public record RecipeIngredientInput(
    string IngredientSlug,
    decimal? Quantity,
    string? Unit,
    string? Notes,
    ushort SortOrder);

public record CreateRecipeRequest(
    string Title,
    string? Slug,
    string? Description,
    byte Servings,
    ushort? PrepMinutes,
    ushort? CookMinutes,
    uint? CaloriesKcal,
    decimal? CostInr,
    string? SourceUrl,
    IReadOnlyList<RecipeIngredientInput> Ingredients,
    IReadOnlyList<string> TagSlugs);

public record UpdateRecipeRequest(
    string Title,
    string? Description,
    byte Servings,
    ushort? PrepMinutes,
    ushort? CookMinutes,
    uint? CaloriesKcal,
    decimal? CostInr,
    string? SourceUrl,
    IReadOnlyList<RecipeIngredientInput> Ingredients,
    IReadOnlyList<string> TagSlugs);

public record RecipeIngredientResponse(
    string IngredientSlug, string Name,
    decimal? Quantity, string? Unit, string? Notes, ushort SortOrder);

public record DietaryTagResponse(string Slug, string Label);

public record RecipeResponse(
    ulong Id, string Slug, string Title, string? Description,
    byte Servings, ushort? PrepMinutes, ushort? CookMinutes,
    uint? CaloriesKcal, decimal? CostInr, string? SourceUrl,
    DateTime CreatedAt, DateTime UpdatedAt,
    IReadOnlyList<RecipeIngredientResponse> Ingredients,
    IReadOnlyList<DietaryTagResponse> Tags);

public record RecipeListItem(
    ulong Id, string Slug, string Title, uint? CaloriesKcal, decimal? CostInr,
    IReadOnlyList<string> TagSlugs);

public record RecipeListResponse(
    IReadOnlyList<RecipeListItem> Items, int Page, int PageSize, int TotalCount);
