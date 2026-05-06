namespace MealPlanner.Api.Domain;

public class RecipeIngredient
{
    public ulong RecipeId { get; set; }
    public uint IngredientId { get; set; }
    public decimal? Quantity { get; set; }
    public string? Unit { get; set; }
    public string? Notes { get; set; }
    public ushort SortOrder { get; set; }

    public Recipe Recipe { get; set; } = null!;
    public Ingredient Ingredient { get; set; } = null!;
}
