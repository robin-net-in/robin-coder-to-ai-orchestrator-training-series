namespace MealPlanner.Api.Features.Recipes;

public static class RecipeEndpoints
{
    public static IEndpointRouteBuilder MapRecipeEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/recipes").WithTags("Recipes");

        g.MapGet("", async (
            HttpContext http, RecipeService svc, CancellationToken ct,
            string? q, int page, int pageSize) =>
        {
            var tags = http.Request.Query["tag"]
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Cast<string>()
                .ToList();
            return Results.Ok(await svc.ListAsync(tags, q,
                page <= 0 ? 1 : page,
                pageSize <= 0 ? 20 : pageSize, ct));
        });

        g.MapGet("{slug}", async (string slug, RecipeService svc, CancellationToken ct) =>
        {
            var found = await svc.GetBySlugAsync(slug, ct);
            return found is null
                ? Results.Problem(statusCode: 404, title: "Recipe not found", detail: $"slug={slug}")
                : Results.Ok(found);
        });

        g.MapPost("", async (CreateRecipeRequest req, RecipeService svc, CancellationToken ct) =>
        {
            var (created, errors, conflict) = await svc.CreateAsync(req, ct);
            if (errors is not null) return Results.ValidationProblem(errors);
            if (conflict) return Results.Problem(statusCode: 409, title: "Slug already exists");
            return Results.Created($"/api/recipes/{created!.Slug}", created);
        });

        g.MapPut("{slug}", async (string slug, UpdateRecipeRequest req, RecipeService svc, CancellationToken ct) =>
        {
            var (updated, errors, notFound) = await svc.UpdateAsync(slug, req, ct);
            if (errors is not null) return Results.ValidationProblem(errors);
            if (notFound) return Results.Problem(statusCode: 404, title: "Recipe not found", detail: $"slug={slug}");
            return Results.Ok(updated);
        });

        g.MapDelete("{slug}", async (string slug, RecipeService svc, CancellationToken ct) =>
        {
            var deleted = await svc.DeleteAsync(slug, ct);
            return deleted
                ? Results.NoContent()
                : Results.Problem(statusCode: 404, title: "Recipe not found", detail: $"slug={slug}");
        });

        return app;
    }
}
