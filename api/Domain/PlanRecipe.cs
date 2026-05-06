namespace MealPlanner.Api.Domain;

public class PlanRecipe
{
    public ulong PlanId { get; set; }
    public DateOnly SlotDate { get; set; }
    public Meal Meal { get; set; }
    public ulong RecipeId { get; set; }
    public byte Servings { get; set; } = 2;

    public Plan Plan { get; set; } = null!;
    public Recipe Recipe { get; set; } = null!;
}
