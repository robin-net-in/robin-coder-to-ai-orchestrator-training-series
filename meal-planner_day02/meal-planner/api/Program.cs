using MealPlanner.Api.Domain.Constraints;
using MealPlanner.Api.Features.Recipes;
using MealPlanner.Api.Features.ShoppingLists;
using MealPlanner.Api.Persistence;
using MealPlanner.Api.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Planner");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Database connection string 'Planner' is not configured. " +
        "Set it via the ConnectionStrings:Planner environment variable or in appsettings.json.");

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
app.MapShoppingListEndpoints();

app.Run();
