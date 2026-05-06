namespace MealPlanner.Api.Domain;

public class ShoppingListItem
{
    public ulong Id { get; set; }
    public ulong ShoppingListId { get; set; }
    public uint IngredientId { get; set; }
    public decimal? Quantity { get; set; }
    public string? Unit { get; set; }
    public bool IsPurchased { get; set; }
    public ushort SortOrder { get; set; }

    public ShoppingList ShoppingList { get; set; } = null!;
    public Ingredient Ingredient { get; set; } = null!;
}
