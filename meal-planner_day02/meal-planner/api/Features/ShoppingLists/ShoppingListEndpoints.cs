using System.Text;
using MealPlanner.Api.Domain;

namespace MealPlanner.Api.Features.ShoppingLists;

public static class ShoppingListEndpoints
{
    public static IEndpointRouteBuilder MapShoppingListEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/shopping-lists").WithTags("ShoppingLists");

        // GET /api/shopping-lists
        g.MapGet("", async (ShoppingListService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListAllAsync(ct)));

        // POST /api/shopping-lists  (FR-401)
        g.MapPost("", async (CreateShoppingListRequest req, ShoppingListService svc, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.Name))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    { "name", new[] { "Name is required." } }
                });

            var created = await svc.CreateAsync(req, ct);
            return Results.Created($"/api/shopping-lists/{created.Id}", created);
        });

        // GET /api/shopping-lists/{id}
        g.MapGet("{id:long}", async (long id, ShoppingListService svc, CancellationToken ct) =>
        {
            var list = await svc.GetByIdAsync((ulong)id, ct);
            return list is null
                ? Results.Problem(statusCode: 404, title: "Shopping list not found", detail: $"id={id}")
                : Results.Ok(list);
        });

        // PATCH /api/shopping-lists/{id}/items/{itemId}  (FR-404)
        g.MapMethods("{id:long}/items/{itemId:long}", new[] { "PATCH" },
            async (long id, long itemId, UpdateItemPurchasedRequest req, ShoppingListService svc, CancellationToken ct) =>
            {
                var updated = await svc.UpdateItemPurchasedAsync((ulong)id, (ulong)itemId, req.Purchased, ct);
                return updated
                    ? Results.NoContent()
                    : Results.Problem(statusCode: 404, title: "Shopping list item not found",
                        detail: $"listId={id}, itemId={itemId}");
            });

        // DELETE /api/shopping-lists/{id}
        g.MapDelete("{id:long}", async (long id, ShoppingListService svc, CancellationToken ct) =>
        {
            var deleted = await svc.DeleteAsync((ulong)id, ct);
            return deleted
                ? Results.NoContent()
                : Results.Problem(statusCode: 404, title: "Shopping list not found", detail: $"id={id}");
        });

        // GET /api/shopping-lists/{id}/export.csv  (FR-403)
        g.MapGet("{id:long}/export.csv", async (long id, ShoppingListService svc, CancellationToken ct) =>
        {
            var list = await svc.LoadFullAsync((ulong)id, ct);
            if (list is null)
                return Results.Problem(statusCode: 404, title: "Shopping list not found", detail: $"id={id}");

            var items = list.Items.OrderBy(i => i.SortOrder).ToList();
            var fileName = $"shopping-list-{id}.csv";

            return Results.Stream(async stream =>
            {
                // Prepend UTF-8 BOM
                await stream.WriteAsync(new byte[] { 0xEF, 0xBB, 0xBF }, ct);

                var sb = new StringBuilder();
                sb.Append("Ingredient,Quantity,Unit,Purchased\r\n");

                foreach (var item in items)
                {
                    sb.Append(CsvWriter.Escape(item.Ingredient.Name));
                    sb.Append(',');
                    sb.Append(CsvWriter.Escape(item.Quantity?.ToString("G")));
                    sb.Append(',');
                    sb.Append(CsvWriter.Escape(item.Unit));
                    sb.Append(',');
                    sb.Append(item.Purchased ? "yes" : "no");
                    sb.Append("\r\n");
                }

                var bytes = Encoding.UTF8.GetBytes(sb.ToString());
                await stream.WriteAsync(bytes, ct);
            },
            contentType: "text/csv; charset=utf-8",
            fileDownloadName: fileName);
        });

        return app;
    }

    private static class CsvWriter
    {
        private static readonly char[] InjectionPrefixes = { '=', '+', '-', '@', '\t', '\r' };

        public static string Escape(string? value)
        {
            if (value is null) return string.Empty;

            // CSV-injection guard: prefix with single quote if first char is dangerous
            if (value.Length > 0 && InjectionPrefixes.Contains(value[0]))
                value = "'" + value;

            // Wrap in quotes if value contains comma, double-quote, CR, or LF
            if (value.Contains(',') || value.Contains('"') || value.Contains('\r') || value.Contains('\n'))
                return "\"" + value.Replace("\"", "\"\"") + "\"";

            return value;
        }
    }
}
