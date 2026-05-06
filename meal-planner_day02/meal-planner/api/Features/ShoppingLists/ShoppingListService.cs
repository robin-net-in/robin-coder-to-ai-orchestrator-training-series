using MealPlanner.Api.Domain;
using MealPlanner.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Api.Features.ShoppingLists;

public sealed class ShoppingListService
{
    private readonly IRepository<ShoppingList> _lists;
    private readonly IRepository<ShoppingListItem> _items;
    private readonly IRepository<RecipeIngredient> _recipeIngredients;

    public ShoppingListService(
        IRepository<ShoppingList> lists,
        IRepository<ShoppingListItem> items,
        IRepository<RecipeIngredient> recipeIngredients)
    {
        _lists = lists;
        _items = items;
        _recipeIngredients = recipeIngredients;
    }

    public async Task<IReadOnlyList<ShoppingListSummaryDto>> ListAllAsync(CancellationToken ct)
    {
        var lists = await _lists.Query()
            .Include(l => l.Items)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync(ct);

        return lists.Select(l => new ShoppingListSummaryDto(
            l.Id,
            l.Name,
            l.Items.Count,
            l.CreatedAt)).ToList();
    }

    public async Task<ShoppingListDto?> GetByIdAsync(ulong id, CancellationToken ct)
    {
        var list = await LoadFullAsync(id, ct);
        return list is null ? null : MapToDto(list);
    }

    public async Task<ShoppingListDto> CreateAsync(CreateShoppingListRequest req, CancellationToken ct)
    {
        // Aggregate recipe_ingredients for the given RecipeIds,
        // group by (ingredient_id, unit), sum quantity (treating NULL as 0).
        // TODO(FR-402): subtract pantry stock before saving items (deferred).
        var recipeIds = req.RecipeIds.ToArray();

        var rawIngredients = await _recipeIngredients.Query()
            .Include(ri => ri.Ingredient)
            .Where(ri => recipeIds.Contains(ri.RecipeId))
            .ToListAsync(ct);

        var aggregated = rawIngredients
            .GroupBy(ri => (ri.IngredientId, ri.Unit))
            .Select(g =>
            {
                // If any row in the group had a null quantity, treat the total as null
                // (means "some amount, unknown"); otherwise sum all non-null values.
                bool anyNull = g.Any(ri => ri.Quantity is null);
                decimal? totalQty = anyNull ? null : g.Sum(ri => ri.Quantity!.Value);
                return new
                {
                    g.Key.IngredientId,
                    g.First().Ingredient,
                    Quantity = totalQty,
                    g.Key.Unit
                };
            })
            .OrderBy(x => x.Ingredient.Name)
            .ToList();

        var list = new ShoppingList
        {
            Name = req.Name.Trim(),
            Notes = req.Notes
        };

        await _lists.AddAsync(list, ct);
        await _lists.SaveChangesAsync(ct);

        ushort sortOrder = 0;
        foreach (var agg in aggregated)
        {
            var item = new ShoppingListItem
            {
                ListId = list.Id,
                IngredientId = agg.IngredientId,
                Quantity = agg.Quantity,
                Unit = agg.Unit,
                Purchased = false,
                SortOrder = sortOrder++
            };
            await _items.AddAsync(item, ct);
        }

        if (aggregated.Count > 0)
            await _items.SaveChangesAsync(ct);

        var fresh = await LoadFullAsync(list.Id, ct);
        return MapToDto(fresh!);
    }

    public async Task<bool> UpdateItemPurchasedAsync(ulong listId, ulong itemId, bool purchased, CancellationToken ct)
    {
        var item = await _items.Query()
            .FirstOrDefaultAsync(i => i.Id == itemId && i.ListId == listId, ct);

        if (item is null) return false;

        item.Purchased = purchased;
        _items.Update(item);
        await _items.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(ulong id, CancellationToken ct)
    {
        var list = await _lists.GetAsync(id);
        if (list is null) return false;
        _lists.Remove(list);
        await _lists.SaveChangesAsync(ct);
        return true;
    }

    public async Task<ShoppingList?> LoadFullAsync(ulong id, CancellationToken ct) =>
        await _lists.Query()
            .Include(l => l.Items)
            .ThenInclude(i => i.Ingredient)
            .FirstOrDefaultAsync(l => l.Id == id, ct);

    private static ShoppingListDto MapToDto(ShoppingList list) =>
        new(
            list.Id,
            list.Name,
            list.Notes,
            list.CreatedAt,
            list.UpdatedAt,
            list.Items
                .OrderBy(i => i.SortOrder)
                .Select(i => new ShoppingListItemDto(
                    i.Id,
                    i.IngredientId,
                    i.Ingredient.Name,
                    i.Quantity,
                    i.Unit,
                    i.Purchased,
                    i.SortOrder))
                .ToList());
}
