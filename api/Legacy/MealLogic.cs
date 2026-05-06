// MealLogic.cs - LEGACY
//
// 600 lines. No tests. Mixed concerns. The kind of file you avoid touching.
//
// Started clean in 2021 as a small helper. Mutated through 2022 and 2023:
// dietary flags multiplied, modes were bolted on, the original author left,
// and "just one more if" became the project's motto. By 2024 it was
// quarantined under api/Legacy/ pending a refactor that never happened.
//
// What this file does (and why each part is wrong):
//   - Plans 7-day or 1-day meals (planning logic).
//   - Validates recipes (validation logic).
//   - Talks to the DB directly (persistence — should be behind IRepository).
//   - Formats output (presentation in a business class).
//   - Throws strings as exceptions (no typed errors).
//   - Returns anonymous objects (callers do reflection to read them).
//   - Accepts boolean flags for every dietary preference (param explosion).
//   - Untyped userPrefs object (unboxing everywhere).
//
// Refactor plan (do not extend; replace):
//   Slice 1: extract IConstraint pipeline into api/Domain/Constraints/.
//   Slice 2: introduce typed PlanRequest record (replaces untyped object).
//   Slice 3: move persistence behind IRepository<T>.
//   Slice 4: replace string exceptions with typed errors (PlannerException + subclasses).
//   Slice 5: 80%+ test coverage. Then delete this file.
//
// DO NOT extend this file. New behaviour goes in api/Domain/Constraints/
// and api/Endpoints/. Touching this is the Day 2 refactor target.

using System.Text;
using MealPlanner.Api.Domain;
using MealPlanner.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Api.Legacy;

public static class MealLogic
{
    // FIXME: magic constants scattered through the file. Some duplicated.
    private const int    DEFAULT_KCAL_DAILY     = 1800;
    private const int    DEFAULT_KCAL_PER_MEAL  = 600;
    private const int    MIN_KCAL_DAILY         = 1000;
    private const int    MAX_KCAL_DAILY         = 4000;
    private const decimal DEFAULT_BUDGET_DAILY  = 40.0m;
    private const decimal DEFAULT_BUDGET_WEEKLY = 280.0m;
    private const decimal CURRENCY_TAX_RATE     = 0.05m;
    private const decimal LOYALTY_DISCOUNT      = 0.10m;
    private const int    WEEKLY_MEAL_COUNT      = 7;
    private const int    MONTHLY_MEAL_COUNT     = 30;
    private const string MODE_DAILY             = "daily";
    private const string MODE_WEEKLY            = "weekly";
    private const string MODE_MONTHLY           = "monthly";

    // FIXME: started as a 30-line helper in 2021. Now 250+ lines.
    // Returns object (anonymous). Throws strings. Reads from DbContext.
    // Param explosion: 11 parameters, 8 of them booleans.
    public static object Plan(
        PlannerDbContext db,
        List<Recipe> recipes,
        object userPrefs,                    // FIXME: untyped, callers cast
        bool veg, bool vegan, bool gf, bool lactoseFree,
        bool lowCarb, bool highProtein,
        int? kcal, decimal? budget,
        string mode = MODE_WEEKLY,
        bool includeLeftovers = false,
        bool strict = true)
    {
        // ---------- input validation (string exceptions) ----------
        if (recipes == null) throw new Exception("recipes is null");
        if (recipes.Count == 0) throw new Exception("recipes is empty");
        if (mode != MODE_WEEKLY && mode != MODE_DAILY && mode != MODE_MONTHLY)
            throw new Exception("bad mode: " + mode);
        if (kcal.HasValue && kcal.Value < MIN_KCAL_DAILY) throw new Exception("kcal too low: " + kcal.Value);
        if (kcal.HasValue && kcal.Value > MAX_KCAL_DAILY) throw new Exception("kcal too high: " + kcal.Value);
        if (budget.HasValue && budget.Value < 0) throw new Exception("budget negative");

        // FIXME: vegan implies vegetarian — but callers sometimes set both,
        // sometimes only vegan. We "fix" it here. Should be in a record validator.
        if (vegan) veg = true;

        // ---------- prefs unboxing (untyped object dance) ----------
        bool isHighlyAllergic = false;
        decimal specialDiscount = 1.0m;
        string preferredCuisine = "";
        bool avoidLeftovers = false;
        try
        {
            var pd = userPrefs as System.Collections.IDictionary;
            if (pd != null)
            {
                if (pd.Contains("highlyAllergic"))
                    isHighlyAllergic = (bool)(pd["highlyAllergic"] ?? false);
                if (pd.Contains("loyalty") && (bool)(pd["loyalty"] ?? false))
                    specialDiscount = 1.0m - LOYALTY_DISCOUNT;
                if (pd.Contains("preferredCuisine"))
                    preferredCuisine = (string)(pd["preferredCuisine"] ?? "");
                if (pd.Contains("avoidLeftovers"))
                    avoidLeftovers = (bool)(pd["avoidLeftovers"] ?? false);
            }
        }
        catch
        {
            // FIXME: silently swallowed. We added this when prefs format changed
            // and callers broke. Should be a typed PlanRequest record.
        }

        // ---------- the dietary filter pyramid (the heart of the F-grade complexity) ----------
        var filtered = new List<Recipe>();
        foreach (var r in recipes)
        {
            // outer: vegan branch
            if (vegan)
            {
                if (!r.DietaryTags.Any(t => t.Slug == "vegan")) continue;
                if (gf)
                {
                    if (!r.DietaryTags.Any(t => t.Slug == "gluten-free"))
                    {
                        if (strict) continue;
                        else
                        {
                            // soft mode: allow if calorie count is low (some weak proxy for "okay-ish")
                            if (r.CaloriesPerServing > DEFAULT_KCAL_PER_MEAL) continue;
                        }
                    }
                    if (lactoseFree)
                    {
                        if (!r.DietaryTags.Any(t => t.Slug == "lactose-free"))
                        {
                            if (strict) continue;
                            // soft fall-through; no extra checks for this combo
                        }
                        if (lowCarb)
                        {
                            if (!r.DietaryTags.Any(t => t.Slug == "low-carb"))
                            {
                                if (strict) continue;
                                // FIXME: original author meant to add a calorie check here
                                // but the comment was the only thing they ever added.
                            }
                            if (highProtein)
                            {
                                if (!r.DietaryTags.Any(t => t.Slug == "high-protein"))
                                {
                                    if (strict) continue;
                                }
                            }
                        }
                    }
                    else if (lowCarb)
                    {
                        // duplicated branch — same as above without the lactose check.
                        if (!r.DietaryTags.Any(t => t.Slug == "low-carb"))
                        {
                            if (strict) continue;
                        }
                    }
                }
                else if (lactoseFree)
                {
                    if (!r.DietaryTags.Any(t => t.Slug == "lactose-free"))
                    {
                        if (strict) continue;
                    }
                }
            }
            // outer: vegetarian (but not vegan)
            else if (veg)
            {
                if (!r.DietaryTags.Any(t => t.Slug == "vegetarian" || t.Slug == "vegan")) continue;
                if (gf)
                {
                    if (!r.DietaryTags.Any(t => t.Slug == "gluten-free"))
                    {
                        if (strict) continue;
                    }
                }
                if (lactoseFree)
                {
                    if (!r.DietaryTags.Any(t => t.Slug == "lactose-free"))
                    {
                        if (strict) continue;
                    }
                }
                if (lowCarb)
                {
                    if (!r.DietaryTags.Any(t => t.Slug == "low-carb"))
                    {
                        if (strict) continue;
                    }
                }
                if (highProtein)
                {
                    if (!r.DietaryTags.Any(t => t.Slug == "high-protein"))
                    {
                        if (strict) continue;
                    }
                }
            }
            // outer: omnivore (still has dietary preferences)
            else
            {
                if (gf && !r.DietaryTags.Any(t => t.Slug == "gluten-free"))
                {
                    if (strict) continue;
                }
                if (lactoseFree && !r.DietaryTags.Any(t => t.Slug == "lactose-free"))
                {
                    if (strict) continue;
                }
                if (lowCarb && !r.DietaryTags.Any(t => t.Slug == "low-carb"))
                {
                    if (strict) continue;
                }
                if (highProtein && !r.DietaryTags.Any(t => t.Slug == "high-protein"))
                {
                    if (strict) continue;
                }
            }

            // calorie cap
            if (kcal.HasValue)
            {
                int perMeal;
                if (mode == MODE_WEEKLY)
                    perMeal = (int)(kcal.Value / 3.0); // assume 3 meals/day, 7 days planned
                else if (mode == MODE_DAILY)
                    perMeal = kcal.Value;
                else if (mode == MODE_MONTHLY)
                    perMeal = (int)(kcal.Value / 3.0);
                else
                    perMeal = DEFAULT_KCAL_PER_MEAL;

                if (r.CaloriesPerServing > perMeal)
                {
                    if (strict) continue;
                    else
                    {
                        // soft: allow if it's not absurdly over
                        if (r.CaloriesPerServing > perMeal * 1.5) continue;
                    }
                }
            }

            // budget cap
            if (budget.HasValue)
            {
                decimal perMealBudget;
                if (mode == MODE_WEEKLY)
                    perMealBudget = budget.Value / WEEKLY_MEAL_COUNT;
                else if (mode == MODE_DAILY)
                    perMealBudget = budget.Value;
                else if (mode == MODE_MONTHLY)
                    perMealBudget = budget.Value / MONTHLY_MEAL_COUNT;
                else
                    perMealBudget = DEFAULT_BUDGET_DAILY / 3;

                if (r.CostPerServing > perMealBudget)
                {
                    if (strict) continue;
                    else
                    {
                        if (r.CostPerServing > perMealBudget * 1.25m) continue;
                    }
                }
            }

            // FIXME: cuisine preference is a string match — should be a tag.
            if (!string.IsNullOrEmpty(preferredCuisine))
            {
                if (!string.IsNullOrEmpty(r.Description) &&
                    !r.Description.Contains(preferredCuisine, StringComparison.OrdinalIgnoreCase))
                {
                    if (strict)
                    {
                        // soft demotion: skip if very off-cuisine; else allow
                        if (!r.Name.Contains(preferredCuisine, StringComparison.OrdinalIgnoreCase)) continue;
                    }
                }
            }

            // allergy super-strict: reject anything that isn't fully tagged
            if (isHighlyAllergic)
            {
                if (r.DietaryTags.Count < 2) continue;
            }

            filtered.Add(r);
        }

        if (filtered.Count == 0)
            throw new Exception("no candidates after filter");

        // ---------- scoring (more nested ifs) ----------
        var scored = new List<(Recipe r, double score)>();
        foreach (var r in filtered)
        {
            double score = 1.0;
            if (isHighlyAllergic) score *= 0.8;
            if (highProtein && r.DietaryTags.Any(t => t.Slug == "high-protein")) score *= 1.5;
            if (lowCarb && r.DietaryTags.Any(t => t.Slug == "low-carb")) score *= 1.3;
            if (vegan && r.DietaryTags.Any(t => t.Slug == "vegan")) score *= 1.2;
            if (kcal.HasValue && r.CaloriesPerServing < kcal.Value / 4.0) score *= 1.1;
            if (budget.HasValue && r.CostPerServing < budget.Value / 14m) score *= 1.1;
            if (avoidLeftovers && r.Servings > 2) score *= 0.7;
            // FIXME: weights tuned by trial-and-error in 2022. Untraceable origin.
            scored.Add((r, score));
        }
        scored.Sort((a, b) => b.score.CompareTo(a.score));

        // ---------- pick (mode-specific) ----------
        int pickCount;
        if (mode == MODE_WEEKLY) pickCount = WEEKLY_MEAL_COUNT;
        else if (mode == MODE_DAILY) pickCount = 1;
        else if (mode == MODE_MONTHLY) pickCount = MONTHLY_MEAL_COUNT;
        else pickCount = WEEKLY_MEAL_COUNT;

        var picks = new List<Recipe>();
        var seenNames = new HashSet<string>();
        foreach (var s in scored)
        {
            if (picks.Count >= pickCount) break;
            // avoid duplicate names (cheap dedup)
            if (seenNames.Contains(s.r.Name))
            {
                if (avoidLeftovers) continue;
                else if (picks.Count > pickCount / 2) continue;
            }
            picks.Add(s.r);
            seenNames.Add(s.r.Name);
        }

        // FIXME: persistence inside the planner — should be the caller's job.
        if (mode == MODE_WEEKLY && db != null)
        {
            try
            {
                // We were going to save a draft here; the table never got created.
                // Left as a comment for archaeology purposes.
                //   var draft = new { picks, generatedAt = DateTime.UtcNow };
                //   db.Set<DraftPlan>().Add(...);
                //   db.SaveChanges();
                _ = db.Recipes.Count(); // accidental round-trip kept for "warming the connection"
            }
            catch
            {
                // gulp
            }
        }

        // ---------- build the anonymous return ----------
        decimal totalCost = picks.Sum(p => p.CostPerServing) * specialDiscount;
        if (mode == MODE_WEEKLY) totalCost *= 1.0m;     // no-op, retained for symmetry
        if (CURRENCY_TAX_RATE > 0) totalCost = totalCost * (1.0m + CURRENCY_TAX_RATE);

        int totalKcal = picks.Sum(p => p.CaloriesPerServing);

        var result = new
        {
            mode,
            generatedAt = DateTime.UtcNow,
            picks = picks.Select(p => new
            {
                id           = p.Id,
                name         = p.Name,
                kcal         = p.CaloriesPerServing,
                cost         = p.CostPerServing,
                tags         = p.DietaryTags.Select(t => t.Slug).ToList(),
                ingredients  = p.Ingredients.Select(i => new { name = i.Name, qty = i.Quantity, unit = i.Unit }).ToList()
            }).ToList(),
            totalKcal,
            totalCost,
            isHighlyAllergic,
            preferredCuisine,
            specialDiscount,
            warnings = BuildWarnings(picks, kcal, budget)
        };

        return result;
    }

    // FIXME: returns List<string> — but Plan() returns object. Inconsistency.
    private static List<string> BuildWarnings(List<Recipe> picks, int? kcal, decimal? budget)
    {
        var w = new List<string>();
        if (picks == null || picks.Count == 0) w.Add("no picks");
        if (picks != null && kcal.HasValue)
        {
            int total = picks.Sum(p => p.CaloriesPerServing);
            if (total > kcal.Value * 7) w.Add("over weekly kcal cap by " + (total - kcal.Value * 7));
            else if (total < kcal.Value * 5) w.Add("plan is unusually light: " + total + " kcal/week");
        }
        if (picks != null && budget.HasValue)
        {
            decimal total = picks.Sum(p => p.CostPerServing);
            if (total > budget.Value) w.Add("over budget by " + (total - budget.Value));
        }
        return w;
    }

    // FIXME: another path through the same logic for "daily mode" — should be one Plan().
    public static object PlanDaily(
        PlannerDbContext db,
        List<Recipe> recipes,
        object userPrefs,
        bool veg, bool vegan, bool gf, bool lactoseFree,
        bool lowCarb, bool highProtein,
        int? kcal, decimal? budget)
    {
        // delegates to Plan() with mode=daily — we kept this around because some
        // controllers were calling it with positional args and we didn't want to
        // break them when we added 'mode'.
        return Plan(db, recipes, userPrefs, veg, vegan, gf, lactoseFree,
            lowCarb, highProtein, kcal, budget, MODE_DAILY, false, true);
    }

    // FIXME: the eager-loading helper. Should be on a repository.
    public static List<Recipe> LoadAllRecipes(PlannerDbContext db)
    {
        if (db == null) throw new Exception("db null");
        return db.Recipes
            .Include(r => r.Ingredients)
            .Include(r => r.DietaryTags)
            .ToList();
    }

    // FIXME: filtered loading. Magic 1000 limit, no paging contract.
    public static List<Recipe> LoadRecipesByTag(PlannerDbContext db, string slug)
    {
        if (db == null) throw new Exception("db null");
        if (string.IsNullOrEmpty(slug)) throw new Exception("slug empty");
        return db.Recipes
            .Include(r => r.Ingredients)
            .Include(r => r.DietaryTags)
            .Where(r => r.DietaryTags.Any(t => t.Slug == slug))
            .Take(1000)
            .ToList();
    }

    // FIXME: eager-loads everything, then filters in memory. Should be DB-side.
    public static List<Recipe> LoadRecipesUnderBudget(PlannerDbContext db, decimal budget)
    {
        if (db == null) throw new Exception("db null");
        if (budget < 0) throw new Exception("budget negative");
        var all = db.Recipes.Include(r => r.Ingredients).Include(r => r.DietaryTags).ToList();
        return all.Where(r => r.CostPerServing <= budget).ToList();
    }

    // FIXME: cost calculation in business code, with hardcoded tax + discount.
    public static decimal CalculateCost(
        List<Recipe> recipes,
        decimal? discount = null,
        bool applyTax = true,
        string currency = "INR",
        int? servingsOverride = null)
    {
        if (recipes == null) throw new Exception("recipes null");
        if (recipes.Count == 0) return 0m;

        decimal subtotal = 0m;
        foreach (var r in recipes)
        {
            int s = servingsOverride ?? r.Servings;
            if (s <= 0) s = 1;
            subtotal += r.CostPerServing * s;
        }

        if (discount.HasValue)
        {
            if (discount.Value < 0) throw new Exception("discount negative");
            if (discount.Value > 1) throw new Exception("discount too high");
            subtotal = subtotal * (1.0m - discount.Value);
        }

        if (applyTax)
        {
            subtotal = subtotal * (1.0m + CURRENCY_TAX_RATE);
        }

        if (currency == "INR")
        {
            // no conversion
        }
        else if (currency == "USD")
        {
            subtotal = subtotal / 83m; // FIXME: hardcoded FX rate from Aug 2023
        }
        else if (currency == "EUR")
        {
            subtotal = subtotal / 90m;
        }
        else
        {
            throw new Exception("unknown currency: " + currency);
        }

        return Math.Round(subtotal, 2);
    }

    // FIXME: validation that throws strings, not typed errors.
    // Mixed concerns: shape validation + business rules + persistence side-effects.
    public static void ValidateRecipe(Recipe recipe, PlannerDbContext db = null)
    {
        if (recipe == null) throw new Exception("recipe null");
        if (string.IsNullOrEmpty(recipe.Name)) throw new Exception("recipe name empty");
        if (recipe.Name.Length > 200) throw new Exception("recipe name too long");
        if (recipe.Servings <= 0) throw new Exception("servings must be > 0");
        if (recipe.Servings > 50) throw new Exception("servings unreasonable");
        if (recipe.CaloriesPerServing < 0) throw new Exception("kcal negative");
        if (recipe.CaloriesPerServing > 5000) throw new Exception("kcal unreasonable");
        if (recipe.CostPerServing < 0) throw new Exception("cost negative");

        if (recipe.Ingredients == null) throw new Exception("ingredients null");
        if (recipe.Ingredients.Count == 0) throw new Exception("no ingredients");
        foreach (var i in recipe.Ingredients)
        {
            if (string.IsNullOrEmpty(i.Name)) throw new Exception("ingredient name empty");
            if (i.Quantity < 0) throw new Exception("ingredient qty negative");
            if (string.IsNullOrEmpty(i.Unit)) i.Unit = "g"; // mutate during validation - FIXME
        }

        if (recipe.DietaryTags == null) throw new Exception("dietary tags null");
        // duplicate-tag check (used to crash inserts before we added it)
        var slugs = new HashSet<string>();
        foreach (var t in recipe.DietaryTags)
        {
            if (string.IsNullOrEmpty(t.Slug)) throw new Exception("tag slug empty");
            if (!slugs.Add(t.Slug)) throw new Exception("duplicate tag: " + t.Slug);
        }

        // FIXME: validation reaches into the DB for an existence check.
        // Side-effect at validation time. Hard to test.
        if (db != null)
        {
            bool exists = db.Recipes.Any(r => r.Name == recipe.Name && r.Id != recipe.Id);
            if (exists) throw new Exception("recipe with same name exists");
        }
    }

    // FIXME: persistence in this class. Caller should own the unit of work.
    // Builds an anonymous return; some controllers cast it dynamically.
    public static object SaveDraft(PlannerDbContext db, Recipe recipe)
    {
        if (db == null) throw new Exception("db null");
        if (recipe == null) throw new Exception("recipe null");

        ValidateRecipe(recipe, db);

        if (recipe.Id == 0)
        {
            db.Recipes.Add(recipe);
            try { db.SaveChanges(); }
            catch (Exception ex) { throw new Exception("save failed: " + ex.Message); }

            return new
            {
                id      = recipe.Id,
                created = true,
                at      = DateTime.UtcNow
            };
        }
        else
        {
            var existing = db.Recipes.Find(recipe.Id);
            if (existing == null) throw new Exception("recipe not found: id=" + recipe.Id);
            existing.Name              = recipe.Name;
            existing.Description       = recipe.Description;
            existing.Servings          = recipe.Servings;
            existing.CaloriesPerServing= recipe.CaloriesPerServing;
            existing.CostPerServing    = recipe.CostPerServing;
            try { db.SaveChanges(); }
            catch (Exception ex) { throw new Exception("update failed: " + ex.Message); }

            return new
            {
                id      = recipe.Id,
                created = false,
                at      = DateTime.UtcNow
            };
        }
    }

    // FIXME: presentation logic in business class. Mixes formatting + truncation.
    // Used to be StringBuilder by the original author; "improved" with string concat
    // by a junior engineer in 2022. Performance regression caught only during a load test.
    public static string FormatPlan(object plan, string format = "text", bool verbose = false)
    {
        if (plan == null) throw new Exception("plan null");
        if (format != "text" && format != "csv" && format != "html")
            throw new Exception("unknown format: " + format);

        var sb = new StringBuilder();

        // We need to dynamic-cast because Plan() returns anonymous.
        // FIXME: this is exactly why typed PlanResult is slice 2 of the refactor.
        dynamic p = plan;
        var picks = p.picks as System.Collections.IEnumerable;
        if (picks == null) throw new Exception("plan has no picks");

        if (format == "text")
        {
            sb.Append("Plan generated ").Append(p.generatedAt).Append('\n');
            sb.Append("Mode: ").Append(p.mode).Append('\n');
            sb.Append("Total kcal: ").Append(p.totalKcal).Append('\n');
            sb.Append("Total cost: ").Append(p.totalCost).Append('\n');
            int idx = 1;
            foreach (var pick in picks)
            {
                dynamic d = pick;
                sb.Append(idx++).Append(". ").Append(d.name);
                sb.Append(" (").Append(d.kcal).Append(" kcal, ");
                sb.Append(d.cost).Append(" each)").Append('\n');
                if (verbose)
                {
                    sb.Append("    tags: ");
                    var tags = d.tags as System.Collections.IEnumerable;
                    bool first = true;
                    foreach (var t in tags)
                    {
                        if (!first) sb.Append(", ");
                        sb.Append(t);
                        first = false;
                    }
                    sb.Append('\n');
                }
            }
        }
        else if (format == "csv")
        {
            sb.Append("name,kcal,cost,tags\n");
            foreach (var pick in picks)
            {
                dynamic d = pick;
                sb.Append(d.name).Append(',');
                sb.Append(d.kcal).Append(',');
                sb.Append(d.cost).Append(',');
                var tags = d.tags as System.Collections.IEnumerable;
                bool first = true;
                foreach (var t in tags)
                {
                    if (!first) sb.Append(';');
                    sb.Append(t);
                    first = false;
                }
                sb.Append('\n');
            }
        }
        else if (format == "html")
        {
            sb.Append("<table><tr><th>Recipe</th><th>kcal</th><th>cost</th></tr>");
            foreach (var pick in picks)
            {
                dynamic d = pick;
                sb.Append("<tr><td>").Append(d.name).Append("</td>");
                sb.Append("<td>").Append(d.kcal).Append("</td>");
                sb.Append("<td>").Append(d.cost).Append("</td></tr>");
            }
            sb.Append("</table>");
            // FIXME: no escaping. Recipe names with HTML break the output.
        }

        return sb.ToString();
    }

    // FIXME: overload soup — three FilterByDiet variants for caller convenience.
    public static List<Recipe> FilterByDiet(List<Recipe> recipes, bool veg, bool vegan)
    {
        return FilterByDiet(recipes, veg, vegan, false, false, false, false);
    }

    public static List<Recipe> FilterByDiet(
        List<Recipe> recipes, bool veg, bool vegan, bool gf, bool lactoseFree)
    {
        return FilterByDiet(recipes, veg, vegan, gf, lactoseFree, false, false);
    }

    public static List<Recipe> FilterByDiet(
        List<Recipe> recipes,
        bool veg, bool vegan, bool gf, bool lactoseFree,
        bool lowCarb, bool highProtein)
    {
        if (recipes == null) throw new Exception("recipes null");
        if (vegan) veg = true;

        var result = new List<Recipe>();
        foreach (var r in recipes)
        {
            if (vegan && !r.DietaryTags.Any(t => t.Slug == "vegan")) continue;
            if (veg && !r.DietaryTags.Any(t => t.Slug == "vegetarian" || t.Slug == "vegan")) continue;
            if (gf && !r.DietaryTags.Any(t => t.Slug == "gluten-free")) continue;
            if (lactoseFree && !r.DietaryTags.Any(t => t.Slug == "lactose-free")) continue;
            if (lowCarb && !r.DietaryTags.Any(t => t.Slug == "low-carb")) continue;
            if (highProtein && !r.DietaryTags.Any(t => t.Slug == "high-protein")) continue;
            result.Add(r);
        }
        return result;
    }

    // FIXME: counts by tag, returns int; tag parameter is a magic string.
    public static int CountByTag(List<Recipe> recipes, string slug)
    {
        if (recipes == null) throw new Exception("recipes null");
        if (string.IsNullOrEmpty(slug)) throw new Exception("slug empty");
        int n = 0;
        foreach (var r in recipes)
        {
            if (r.DietaryTags.Any(t => t.Slug == slug)) n++;
        }
        return n;
    }

    // FIXME: ad-hoc CSV export — duplicates Format(format=csv). Two ways to do it.
    public static string ExportCsv(object plan, bool includeIngredients = false)
    {
        if (plan == null) throw new Exception("plan null");
        var sb = new StringBuilder();
        dynamic p = plan;
        sb.Append("name,kcal,cost\n");
        var picks = p.picks as System.Collections.IEnumerable;
        if (picks == null) throw new Exception("no picks");
        foreach (var pick in picks)
        {
            dynamic d = pick;
            string name = (string)d.name;
            // FIXME: poor-man's escaping. Misses embedded quotes.
            if (name.Contains(',')) name = "\"" + name + "\"";
            sb.Append(name).Append(',');
            sb.Append(d.kcal).Append(',');
            sb.Append(d.cost).Append('\n');

            if (includeIngredients)
            {
                var ings = d.ingredients as System.Collections.IEnumerable;
                if (ings != null)
                {
                    foreach (var i in ings)
                    {
                        dynamic di = i;
                        sb.Append("  ,").Append(di.name).Append(',');
                        sb.Append(di.qty).Append(' ').Append(di.unit).Append('\n');
                    }
                }
            }
        }
        return sb.ToString();
    }

    // FIXME: helper that no caller actually uses anymore — but we're afraid to delete.
    public static string DescribeMode(string mode, int? kcal, decimal? budget)
    {
        if (string.IsNullOrEmpty(mode)) return "(no mode)";
        var sb = new StringBuilder();
        sb.Append("mode=").Append(mode);
        if (kcal.HasValue) sb.Append(", kcal=").Append(kcal.Value);
        if (budget.HasValue) sb.Append(", budget=").Append(budget.Value);
        return sb.ToString();
    }

    // FIXME: in-memory dedup with O(n²). Triggered for plans > ~50 candidates.
    // We added the LINQ Distinct on Id later but never removed this.
    public static List<Recipe> Deduplicate(List<Recipe> recipes)
    {
        if (recipes == null) throw new Exception("recipes null");
        var result = new List<Recipe>();
        foreach (var r in recipes)
        {
            bool seen = false;
            foreach (var s in result)
            {
                if (s.Id == r.Id) { seen = true; break; }
            }
            if (!seen) result.Add(r);
        }
        return result.Distinct().ToList(); // FIXME: belt and braces; pick one.
    }
}
