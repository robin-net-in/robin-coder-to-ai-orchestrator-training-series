namespace MealPlanner.Api.Domain;

public class Recipe
{
    public ulong Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public byte Servings { get; set; } = 2;
    public ushort? PrepMinutes { get; set; }
    public ushort? CookMinutes { get; set; }
    public uint? CaloriesKcal { get; set; }
    public decimal? CostInr { get; set; }
    public string? SourceUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<RecipeIngredient> RecipeIngredients { get; set; } = new List<RecipeIngredient>();
    public ICollection<RecipeTag> RecipeTags { get; set; } = new List<RecipeTag>();
}
