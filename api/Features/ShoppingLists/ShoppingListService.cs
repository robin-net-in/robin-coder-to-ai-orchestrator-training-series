using MealPlanner.Api.Domain;
using MealPlanner.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Api.Features.ShoppingLists;

public sealed class ShoppingListService
{
    private readonly IRepository<Plan> _plans;
    private readonly IRepository<ShoppingList> _shoppingLists;
    private readonly IRepository<ShoppingListItem> _shoppingListItems;

    public ShoppingListService(
        IRepository<Plan> plans,
        IRepository<ShoppingList> shoppingLists,
        IRepository<ShoppingListItem> shoppingListItems)
    {
        _plans = plans;
        _shoppingLists = shoppingLists;
        _shoppingListItems = shoppingListItems;
    }

    public async Task<ShoppingListDto?> CreateAsync(CreateShoppingListRequest req, CancellationToken ct)
    {
        var plan = await _plans.Query()
            .Include(p => p.PlanRecipes)
                .ThenInclude(pr => pr.Recipe)
                    .ThenInclude(r => r.RecipeIngredients)
                        .ThenInclude(ri => ri.Ingredient)
            .FirstOrDefaultAsync(p => p.Id == (ulong)req.PlanId, ct);

        if (plan is null) return null;

        var generatedAt = DateTime.UtcNow;
        var name = string.IsNullOrWhiteSpace(req.Name)
            ? $"Plan {req.PlanId} — {generatedAt:yyyy-MM-dd}"
            : req.Name;

        // Aggregate: SUM(ri.quantity * pr.servings / recipe.servings) grouped by (ingredient_id, unit)
        var aggregated = plan.PlanRecipes
            .SelectMany(pr => pr.Recipe.RecipeIngredients.Select(ri => new
            {
                ri.IngredientId,
                ri.Ingredient.Name,
                ri.Unit,
                AggQuantity = ri.Quantity.HasValue && pr.Recipe.Servings > 0
                    ? ri.Quantity.Value * pr.Servings / pr.Recipe.Servings
                    : (decimal?)null
            }))
            .GroupBy(x => new { x.IngredientId, x.Unit })
            .Select(g => new
            {
                g.Key.IngredientId,
                Name = g.First().Name,
                g.Key.Unit,
                Quantity = g.All(x => x.AggQuantity.HasValue)
                    ? g.Sum(x => x.AggQuantity!.Value)
                    : (decimal?)null
            })
            .OrderBy(x => x.Name)
            .ToList();

        var shoppingList = new ShoppingList
        {
            PlanId = (ulong)req.PlanId,
            Name = name,
            GeneratedAt = generatedAt,
            CreatedAt = generatedAt
        };

        await _shoppingLists.AddAsync(shoppingList, ct);
        await _shoppingLists.SaveChangesAsync(ct);

        ushort order = 0;
        foreach (var agg in aggregated)
        {
            var item = new ShoppingListItem
            {
                ShoppingListId = shoppingList.Id,
                IngredientId = agg.IngredientId,
                Quantity = agg.Quantity,
                Unit = agg.Unit,
                IsPurchased = false,
                SortOrder = order++
            };
            await _shoppingListItems.AddAsync(item, ct);
        }

        await _shoppingListItems.SaveChangesAsync(ct);

        // Reload with ingredients
        return await GetByIdAsync((long)shoppingList.Id, ct);
    }

    public async Task<IReadOnlyList<ShoppingListSummaryDto>> ListAsync(CancellationToken ct)
    {
        var lists = await _shoppingLists.Query()
            .Include(sl => sl.Items)
            .OrderByDescending(sl => sl.GeneratedAt)
            .ToListAsync(ct);

        return lists.Select(sl => new ShoppingListSummaryDto(
            (long)sl.Id,
            (long)(sl.PlanId ?? 0),
            sl.Name,
            sl.GeneratedAt,
            sl.Items.Count)).ToList();
    }

    public async Task<ShoppingListDto?> GetByIdAsync(long id, CancellationToken ct)
    {
        var sl = await _shoppingLists.Query()
            .Include(x => x.Items)
                .ThenInclude(i => i.Ingredient)
            .FirstOrDefaultAsync(x => x.Id == (ulong)id, ct);

        if (sl is null) return null;

        var items = sl.Items
            .OrderBy(i => i.SortOrder)
            .Select(i => new ShoppingListItemDto(
                (long)i.Id,
                (int)i.IngredientId,
                i.Ingredient.Name,
                i.Quantity,
                i.Unit,
                i.IsPurchased))
            .ToList();

        return new ShoppingListDto((long)sl.Id, (long)(sl.PlanId ?? 0), sl.Name, sl.GeneratedAt, items);
    }

    public async Task<bool> UpdateItemPurchasedAsync(long listId, long itemId, bool isPurchased, CancellationToken ct)
    {
        var item = await _shoppingListItems.Query()
            .FirstOrDefaultAsync(i => i.ShoppingListId == (ulong)listId && i.Id == (ulong)itemId, ct);

        if (item is null) return false;

        item.IsPurchased = isPurchased;
        _shoppingListItems.Update(item);
        await _shoppingListItems.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken ct)
    {
        var sl = await _shoppingLists.Query()
            .FirstOrDefaultAsync(x => x.Id == (ulong)id, ct);

        if (sl is null) return false;

        _shoppingLists.Remove(sl);
        await _shoppingLists.SaveChangesAsync(ct);
        return true;
    }
}
