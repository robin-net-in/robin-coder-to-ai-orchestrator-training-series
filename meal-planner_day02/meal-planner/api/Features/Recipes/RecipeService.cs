using MealPlanner.Api.Common;
using MealPlanner.Api.Domain;
using MealPlanner.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Api.Features.Recipes;

public sealed class RecipeService
{
    private readonly IRepository<Recipe> _recipes;
    private readonly IRepository<Ingredient> _ingredients;
    private readonly IRepository<DietaryTag> _tags;

    public RecipeService(
        IRepository<Recipe> recipes,
        IRepository<Ingredient> ingredients,
        IRepository<DietaryTag> tags)
    {
        _recipes = recipes;
        _ingredients = ingredients;
        _tags = tags;
    }

    public async Task<RecipeListResponse> ListAsync(
        IReadOnlyList<string> tagFilter, string? q, int page, int pageSize, CancellationToken ct)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = _recipes.Query()
            .Include(r => r.RecipeTags).ThenInclude(rt => rt.Tag)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(r => r.Title.Contains(q));

        foreach (var slug in tagFilter)
            query = query.Where(r => r.RecipeTags.Any(rt => rt.Tag.Slug == slug));

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(r => r.Title)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new RecipeListResponse(
            items.Select(r => r.ToListItem()).ToList(),
            page, pageSize, total);
    }

    public async Task<RecipeResponse?> GetBySlugAsync(string slug, CancellationToken ct)
    {
        var recipe = await LoadFullBySlugAsync(slug, ct);
        return recipe?.ToResponse();
    }

    public async Task<(RecipeResponse? Created, Dictionary<string, string[]>? Errors, bool Conflict)>
        CreateAsync(CreateRecipeRequest req, CancellationToken ct)
    {
        var slugFromCaller = !string.IsNullOrWhiteSpace(req.Slug);
        var errors = RecipeValidator.Validate(
            req.Title, req.Slug, req.Description, req.Servings, req.SourceUrl,
            req.Ingredients, req.TagSlugs, slugFromCaller);

        var slug = slugFromCaller ? req.Slug! : SlugGenerator.FromTitle(req.Title);
        if (!slugFromCaller && string.IsNullOrEmpty(slug))
            errors["title"] = new[] { "Cannot derive slug from title." };

        var (ingredients, tagEntities, lookupErrors) =
            await ResolveLookupsAsync(req.Ingredients, req.TagSlugs, ct);
        foreach (var (k, v) in lookupErrors) errors[k] = v;

        if (errors.Count > 0) return (null, errors, false);

        if (await _recipes.Query().AnyAsync(r => r.Slug == slug, ct))
            return (null, null, true);

        var recipe = new Recipe
        {
            Title = req.Title.Trim(),
            Slug = slug,
            Description = req.Description,
            Servings = req.Servings,
            PrepMinutes = req.PrepMinutes,
            CookMinutes = req.CookMinutes,
            CaloriesKcal = req.CaloriesKcal,
            CostInr = req.CostInr,
            SourceUrl = req.SourceUrl,
            RecipeIngredients = req.Ingredients.Select(ri => new RecipeIngredient
            {
                IngredientId = ingredients[ri.IngredientSlug].Id,
                Ingredient = ingredients[ri.IngredientSlug],
                Quantity = ri.Quantity,
                Unit = ri.Unit,
                Notes = ri.Notes,
                SortOrder = ri.SortOrder
            }).ToList(),
            RecipeTags = tagEntities.Select(t => new RecipeTag { TagId = t.Id, Tag = t }).ToList()
        };

        await _recipes.AddAsync(recipe, ct);
        await _recipes.SaveChangesAsync(ct);

        var fresh = await LoadFullBySlugAsync(slug, ct);
        return (fresh!.ToResponse(), null, false);
    }

    public async Task<(RecipeResponse? Updated, Dictionary<string, string[]>? Errors, bool NotFound)>
        UpdateAsync(string slug, UpdateRecipeRequest req, CancellationToken ct)
    {
        var errors = RecipeValidator.Validate(
            req.Title, slug, req.Description, req.Servings, req.SourceUrl,
            req.Ingredients, req.TagSlugs, slugFromCaller: false);

        var (ingredients, tagEntities, lookupErrors) =
            await ResolveLookupsAsync(req.Ingredients, req.TagSlugs, ct);
        foreach (var (k, v) in lookupErrors) errors[k] = v;

        if (errors.Count > 0) return (null, errors, false);

        var recipe = await LoadFullBySlugAsync(slug, ct);
        if (recipe is null) return (null, null, true);

        recipe.Title = req.Title.Trim();
        recipe.Description = req.Description;
        recipe.Servings = req.Servings;
        recipe.PrepMinutes = req.PrepMinutes;
        recipe.CookMinutes = req.CookMinutes;
        recipe.CaloriesKcal = req.CaloriesKcal;
        recipe.CostInr = req.CostInr;
        recipe.SourceUrl = req.SourceUrl;

        recipe.RecipeIngredients.Clear();
        foreach (var ri in req.Ingredients)
        {
            recipe.RecipeIngredients.Add(new RecipeIngredient
            {
                RecipeId = recipe.Id,
                IngredientId = ingredients[ri.IngredientSlug].Id,
                Ingredient = ingredients[ri.IngredientSlug],
                Quantity = ri.Quantity,
                Unit = ri.Unit,
                Notes = ri.Notes,
                SortOrder = ri.SortOrder
            });
        }

        recipe.RecipeTags.Clear();
        foreach (var t in tagEntities)
            recipe.RecipeTags.Add(new RecipeTag { RecipeId = recipe.Id, TagId = t.Id, Tag = t });

        _recipes.Update(recipe);
        await _recipes.SaveChangesAsync(ct);

        var fresh = await LoadFullBySlugAsync(slug, ct);
        return (fresh!.ToResponse(), null, false);
    }

    public async Task<bool> DeleteAsync(string slug, CancellationToken ct)
    {
        var recipe = await _recipes.Query().FirstOrDefaultAsync(r => r.Slug == slug, ct);
        if (recipe is null) return false;
        _recipes.Remove(recipe);
        await _recipes.SaveChangesAsync(ct);
        return true;
    }

    private Task<Recipe?> LoadFullBySlugAsync(string slug, CancellationToken ct) =>
        _recipes.Query()
            .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
            .Include(r => r.RecipeTags).ThenInclude(rt => rt.Tag)
            .FirstOrDefaultAsync(r => r.Slug == slug, ct);

    private async Task<(Dictionary<string, Ingredient>, List<DietaryTag>, Dictionary<string, string[]>)>
        ResolveLookupsAsync(IReadOnlyList<RecipeIngredientInput> ingredients, IReadOnlyList<string> tagSlugs, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        var ingSlugs = ingredients.Select(i => i.IngredientSlug).Distinct().ToArray();
        var ingFound = await _ingredients.Query()
            .Where(i => ingSlugs.Contains(i.Slug))
            .ToDictionaryAsync(i => i.Slug, ct);

        for (var i = 0; i < ingredients.Count; i++)
        {
            var s = ingredients[i].IngredientSlug;
            if (!string.IsNullOrEmpty(s) && SlugGenerator.IsValidSlug(s) && !ingFound.ContainsKey(s))
                errors[$"ingredients[{i}].ingredientSlug"] = new[] { $"Unknown ingredient slug '{s}'." };
        }

        var tagSet = tagSlugs.Distinct().ToArray();
        var tagFound = await _tags.Query().Where(t => tagSet.Contains(t.Slug)).ToListAsync(ct);
        var tagBySlug = tagFound.ToDictionary(t => t.Slug);

        for (var i = 0; i < tagSlugs.Count; i++)
        {
            var s = tagSlugs[i];
            if (!string.IsNullOrEmpty(s) && SlugGenerator.IsValidSlug(s) && !tagBySlug.ContainsKey(s))
                errors[$"tagSlugs[{i}]"] = new[] { $"Unknown tag slug '{s}'." };
        }

        return (ingFound, tagFound, errors);
    }
}
