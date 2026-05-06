namespace MealPlanner.Api.Domain;

public class DietaryTag
{
    public ushort Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<RecipeTag> RecipeTags { get; set; } = new List<RecipeTag>();
}
