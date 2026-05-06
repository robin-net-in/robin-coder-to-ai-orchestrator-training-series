namespace MealPlanner.Api.Domain;

public class ShoppingList
{
    public ulong Id { get; set; }
    public ulong PlanId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Plan Plan { get; set; } = null!;
    public ICollection<ShoppingListItem> Items { get; set; } = new List<ShoppingListItem>();
}
