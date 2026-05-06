namespace MealPlanner.Api.Features.ShoppingLists;

public record ShoppingListItemDto(
    long Id,
    int IngredientId,
    string IngredientName,
    decimal? Quantity,
    string? Unit,
    bool IsPurchased);

public record ShoppingListDto(
    long Id,
    long PlanId,
    string Name,
    DateTime GeneratedAt,
    IReadOnlyList<ShoppingListItemDto> Items);

public record ShoppingListSummaryDto(
    long Id,
    long PlanId,
    string Name,
    DateTime GeneratedAt,
    int ItemCount);

public record CreateShoppingListRequest(long PlanId, string? Name);

public record UpdateItemPurchasedRequest(bool IsPurchased);
