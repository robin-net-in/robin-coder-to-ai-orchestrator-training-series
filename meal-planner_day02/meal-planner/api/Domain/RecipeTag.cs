namespace MealPlanner.Api.Domain;

public class RecipeTag
{
    public ulong RecipeId { get; set; }
    public ushort TagId { get; set; }

    public Recipe Recipe { get; set; } = null!;
    public DietaryTag Tag { get; set; } = null!;
}
