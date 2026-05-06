using MealPlanner.Api.Domain;
using MealPlanner.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Api.Features.Plans;

public static class PlanEndpoints
{
    public static IEndpointRouteBuilder MapPlanEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/plans").WithTags("Plans");

        g.MapGet("", async (IRepository<Plan> repo, CancellationToken ct) =>
        {
            var plans = await repo.Query()
                .OrderBy(p => p.StartDate)
                .ToListAsync(ct);

            var dtos = plans.Select(p => new PlanSummaryDto(
                (long)p.Id,
                p.Name,
                p.StartDate,
                p.EndDate)).ToArray();

            return Results.Ok(dtos);
        });

        return app;
    }
}
