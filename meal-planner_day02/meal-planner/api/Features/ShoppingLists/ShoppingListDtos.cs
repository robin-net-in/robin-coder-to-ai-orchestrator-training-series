namespace MealPlanner.Api.Features.ShoppingLists;

public record ShoppingListSummaryDto(
    ulong Id,
    string Name,
    int ItemCount,
    DateTime CreatedAt);

public record ShoppingListItemDto(
    ulong Id,
    uint IngredientId,
    string IngredientName,
    decimal? Quantity,
    string? Unit,
    bool Purchased,
    ushort SortOrder);

public record ShoppingListDto(
    ulong Id,
    string Name,
    string? Notes,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<ShoppingListItemDto> Items);

public record CreateShoppingListRequest(
    string Name,
    IReadOnlyList<ulong> RecipeIds,
    string? Notes);

public record UpdateItemPurchasedRequest(bool Purchased);
