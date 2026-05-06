namespace MealPlanner.Api.Features.ShoppingLists;

public static class ShoppingListEndpoints
{
    public static IEndpointRouteBuilder MapShoppingListEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/shopping-lists").WithTags("ShoppingLists");

        // POST / → 201 ShoppingListDto
        g.MapPost("", async (CreateShoppingListRequest req, ShoppingListService svc, CancellationToken ct) =>
        {
            var created = await svc.CreateAsync(req, ct);
            if (created is null)
                return Results.Problem(statusCode: 404, title: "Plan not found", detail: $"planId={req.PlanId}");
            return Results.Created($"/api/shopping-lists/{created.Id}", created);
        });

        // GET / → ShoppingListSummaryDto[]
        g.MapGet("", async (ShoppingListService svc, CancellationToken ct) =>
        {
            var list = await svc.ListAsync(ct);
            return Results.Ok(list);
        });

        // GET /{id} → ShoppingListDto or 404
        g.MapGet("{id:long}", async (long id, ShoppingListService svc, CancellationToken ct) =>
        {
            var found = await svc.GetByIdAsync(id, ct);
            return found is null
                ? Results.Problem(statusCode: 404, title: "Shopping list not found", detail: $"id={id}")
                : Results.Ok(found);
        });

        // PATCH /{id}/items/{itemId} → 204 or 404
        g.MapMethods("{id:long}/items/{itemId:long}", new[] { "PATCH" },
            async (long id, long itemId, UpdateItemPurchasedRequest req, ShoppingListService svc, CancellationToken ct) =>
            {
                var updated = await svc.UpdateItemPurchasedAsync(id, itemId, req.IsPurchased, ct);
                return updated
                    ? Results.NoContent()
                    : Results.Problem(statusCode: 404, title: "Item not found", detail: $"listId={id}, itemId={itemId}");
            });

        // DELETE /{id} → 204
        g.MapDelete("{id:long}", async (long id, ShoppingListService svc, CancellationToken ct) =>
        {
            var deleted = await svc.DeleteAsync(id, ct);
            return deleted
                ? Results.NoContent()
                : Results.Problem(statusCode: 404, title: "Shopping list not found", detail: $"id={id}");
        });

        // GET /{id}/export.csv → CSV stream
        g.MapGet("{id:long}/export.csv", async (long id, ShoppingListService svc, CancellationToken ct) =>
        {
            var found = await svc.GetByIdAsync(id, ct);
            if (found is null)
                return Results.Problem(statusCode: 404, title: "Shopping list not found", detail: $"id={id}");

            var bytes = CsvExporter.Export(found);
            var stream = new MemoryStream(bytes, writable: false);
            return Results.Stream(stream, "text/csv; charset=utf-8", $"shopping-{id}.csv");
        });

        return app;
    }
}
