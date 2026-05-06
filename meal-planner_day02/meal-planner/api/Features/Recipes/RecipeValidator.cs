using MealPlanner.Api.Common;

namespace MealPlanner.Api.Features.Recipes;

internal static class RecipeValidator
{
    private const int TitleMax = 200;
    private const int DescriptionMax = 4000;
    private const int SourceUrlMax = 500;
    private const int UnitMax = 20;
    private const int NotesMax = 200;
    private const byte ServingsMin = 1;
    private const byte ServingsMax = 50;

    public static Dictionary<string, string[]> Validate(
        string title, string? slug, string? description, byte servings,
        string? sourceUrl,
        IReadOnlyList<RecipeIngredientInput> ingredients,
        IReadOnlyList<string> tagSlugs,
        bool slugFromCaller)
    {
        var errors = new Dictionary<string, List<string>>();
        void Add(string key, string msg)
        {
            if (!errors.TryGetValue(key, out var list)) errors[key] = list = new();
            list.Add(msg);
        }

        if (string.IsNullOrWhiteSpace(title)) Add("title", "Title is required.");
        else if (title.Length > TitleMax) Add("title", $"Max length {TitleMax}.");
        else if (ContainsControlOrHtml(title)) Add("title", "Contains disallowed characters.");

        if (slugFromCaller && slug is not null)
        {
            if (!SlugGenerator.IsValidSlug(slug)) Add("slug", "Slug must be lowercase alphanumeric with single hyphens.");
            else if (slug.Length > 220) Add("slug", "Max length 220.");
        }

        if (description is not null)
        {
            if (description.Length > DescriptionMax) Add("description", $"Max length {DescriptionMax}.");
            if (ContainsControlOrHtml(description)) Add("description", "Contains disallowed characters.");
        }

        if (servings < ServingsMin || servings > ServingsMax)
            Add("servings", $"Must be between {ServingsMin} and {ServingsMax}.");

        if (!string.IsNullOrWhiteSpace(sourceUrl))
        {
            if (sourceUrl.Length > SourceUrlMax) Add("sourceUrl", $"Max length {SourceUrlMax}.");
            if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out var u) ||
                (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps))
                Add("sourceUrl", "Must be an absolute http(s) URL.");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < ingredients.Count; i++)
        {
            var ing = ingredients[i];
            var k = $"ingredients[{i}]";
            if (string.IsNullOrWhiteSpace(ing.IngredientSlug) || !SlugGenerator.IsValidSlug(ing.IngredientSlug))
                Add($"{k}.ingredientSlug", "Invalid ingredient slug.");
            else if (!seen.Add(ing.IngredientSlug))
                Add($"{k}.ingredientSlug", "Duplicate ingredient.");
            if (ing.Quantity is < 0) Add($"{k}.quantity", "Must be non-negative.");
            if (ing.Unit is { Length: > UnitMax }) Add($"{k}.unit", $"Max length {UnitMax}.");
            if (ing.Notes is { Length: > NotesMax }) Add($"{k}.notes", $"Max length {NotesMax}.");
            if (ing.Notes is not null && ContainsControlOrHtml(ing.Notes)) Add($"{k}.notes", "Contains disallowed characters.");
        }

        var seenTags = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < tagSlugs.Count; i++)
        {
            var t = tagSlugs[i];
            if (string.IsNullOrWhiteSpace(t) || !SlugGenerator.IsValidSlug(t))
                Add($"tagSlugs[{i}]", "Invalid tag slug.");
            else if (!seenTags.Add(t))
                Add($"tagSlugs[{i}]", "Duplicate tag.");
        }

        return errors.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray());
    }

    private static bool ContainsControlOrHtml(string s)
    {
        foreach (var c in s)
        {
            if (char.IsControl(c) && c != '\n' && c != '\r' && c != '\t') return true;
            if (c is '<' or '>') return true;
        }
        return false;
    }
}
