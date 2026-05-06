namespace MealPlanner.Api.Features.Plans;

public record PlanSummaryDto(
    long Id,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate);
