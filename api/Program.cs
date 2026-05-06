using MealPlanner.Api.Domain.Constraints;
using MealPlanner.Api.Features.Plans;
using MealPlanner.Api.Features.Recipes;
using MealPlanner.Api.Features.ShoppingLists;
using MealPlanner.Api.Persistence;
using MealPlanner.Api.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Planner")
    ?? throw new InvalidOperationException("ConnectionStrings:Planner is not configured. Set it in api/appsettings.Development.json or via 'dotnet user-secrets'.");

builder.Services.AddDbContext<PlannerDbContext>(opt =>
    opt.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<RecipeService>();
builder.Services.AddScoped<ShoppingListService>();

builder.Services.AddScoped<IConstraint, DietaryTagConstraint>();
builder.Services.AddScoped<IConstraint, CalorieCapConstraint>();
builder.Services.AddScoped<ConstraintEngine>();

builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapRecipeEndpoints();
app.MapPlanEndpoints();
app.MapShoppingListEndpoints();

app.Run();
