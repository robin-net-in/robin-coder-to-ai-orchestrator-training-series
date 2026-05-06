using MealPlanner.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Api.Persistence;

public class PlannerDbContext : DbContext
{
    public PlannerDbContext(DbContextOptions<PlannerDbContext> options) : base(options) { }

    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<DietaryTag> DietaryTags => Set<DietaryTag>();
    public DbSet<RecipeTag> RecipeTags => Set<RecipeTag>();
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<PlanRecipe> PlanRecipes => Set<PlanRecipe>();
    public DbSet<ShoppingList> ShoppingLists => Set<ShoppingList>();
    public DbSet<ShoppingListItem> ShoppingListItems => Set<ShoppingListItem>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // recipes
        b.Entity<Recipe>(e =>
        {
            e.ToTable("recipes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            e.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(220).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasColumnType("text");
            e.Property(x => x.Servings).HasColumnName("servings").HasDefaultValue((byte)2);
            e.Property(x => x.PrepMinutes).HasColumnName("prep_minutes");
            e.Property(x => x.CookMinutes).HasColumnName("cook_minutes");
            e.Property(x => x.CaloriesKcal).HasColumnName("calories_kcal");
            e.Property(x => x.CostInr).HasColumnName("cost_inr").HasColumnType("decimal(8,2)");
            e.Property(x => x.SourceUrl).HasColumnName("source_url").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)")
                .HasDefaultValueSql("CURRENT_TIMESTAMP(3)").ValueGeneratedOnAdd();
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(3)")
                .HasDefaultValueSql("CURRENT_TIMESTAMP(3)").ValueGeneratedOnAddOrUpdate();
            e.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("uq_recipes_slug");
            e.HasIndex(x => x.Title).HasDatabaseName("ix_recipes_title");
        });

        // ingredients
        b.Entity<Ingredient>(e =>
        {
            e.ToTable("ingredients");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
            e.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(140).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)")
                .HasDefaultValueSql("CURRENT_TIMESTAMP(3)").ValueGeneratedOnAdd();
            e.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("uq_ingredients_slug");
        });

        // recipe_ingredients (composite PK)
        b.Entity<RecipeIngredient>(e =>
        {
            e.ToTable("recipe_ingredients");
            e.HasKey(x => new { x.RecipeId, x.IngredientId });
            e.Property(x => x.RecipeId).HasColumnName("recipe_id");
            e.Property(x => x.IngredientId).HasColumnName("ingredient_id");
            e.Property(x => x.Quantity).HasColumnName("quantity").HasColumnType("decimal(10,3)");
            e.Property(x => x.Unit).HasColumnName("unit").HasMaxLength(20);
            e.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(200);
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue((ushort)0);

            e.HasOne(x => x.Recipe)
             .WithMany(r => r.RecipeIngredients)
             .HasForeignKey(x => x.RecipeId)
             .OnDelete(DeleteBehavior.Cascade)
             .HasConstraintName("fk_recipe_ingredients_recipe");

            e.HasOne(x => x.Ingredient)
             .WithMany(i => i.RecipeIngredients)
             .HasForeignKey(x => x.IngredientId)
             .OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_recipe_ingredients_ingredient");

            e.HasIndex(x => x.IngredientId).HasDatabaseName("ix_recipe_ingredients_ingredient");
        });

        // dietary_tags
        b.Entity<DietaryTag>(e =>
        {
            e.ToTable("dietary_tags");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(40).IsRequired();
            e.Property(x => x.Label).HasColumnName("label").HasMaxLength(80).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(240);
            e.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("uq_dietary_tags_slug");
        });

        // recipe_tags (composite PK)
        b.Entity<RecipeTag>(e =>
        {
            e.ToTable("recipe_tags");
            e.HasKey(x => new { x.RecipeId, x.TagId });
            e.Property(x => x.RecipeId).HasColumnName("recipe_id");
            e.Property(x => x.TagId).HasColumnName("tag_id");

            e.HasOne(x => x.Recipe)
             .WithMany(r => r.RecipeTags)
             .HasForeignKey(x => x.RecipeId)
             .OnDelete(DeleteBehavior.Cascade)
             .HasConstraintName("fk_recipe_tags_recipe");

            e.HasOne(x => x.Tag)
             .WithMany(t => t.RecipeTags)
             .HasForeignKey(x => x.TagId)
             .OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_recipe_tags_tag");

            e.HasIndex(x => x.TagId).HasDatabaseName("ix_recipe_tags_tag");
        });

        // plans
        b.Entity<Plan>(e =>
        {
            e.ToTable("plans");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
            e.Property(x => x.StartDate).HasColumnName("start_date").HasColumnType("date");
            e.Property(x => x.EndDate).HasColumnName("end_date").HasColumnType("date");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)")
                .HasDefaultValueSql("CURRENT_TIMESTAMP(3)").ValueGeneratedOnAdd();
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(3)")
                .HasDefaultValueSql("CURRENT_TIMESTAMP(3)").ValueGeneratedOnAddOrUpdate();
        });

        // plan_recipes (composite PK)
        b.Entity<PlanRecipe>(e =>
        {
            e.ToTable("plan_recipes");
            e.HasKey(x => new { x.PlanId, x.SlotDate, x.Meal });
            e.Property(x => x.PlanId).HasColumnName("plan_id");
            e.Property(x => x.SlotDate).HasColumnName("slot_date").HasColumnType("date");
            e.Property(x => x.Meal).HasColumnName("meal")
                .HasConversion(
                    v => v.ToString().ToLowerInvariant(),
                    v => Enum.Parse<Domain.Meal>(v, true))
                .HasColumnType("enum('breakfast','lunch','dinner')");
            e.Property(x => x.RecipeId).HasColumnName("recipe_id");
            e.Property(x => x.Servings).HasColumnName("servings").HasDefaultValue((byte)2);

            e.HasOne(x => x.Plan)
             .WithMany(p => p.PlanRecipes)
             .HasForeignKey(x => x.PlanId)
             .OnDelete(DeleteBehavior.Cascade)
             .HasConstraintName("fk_plan_recipes_plan");

            e.HasOne(x => x.Recipe)
             .WithMany()
             .HasForeignKey(x => x.RecipeId)
             .OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_plan_recipes_recipe");

            e.HasIndex(x => x.RecipeId).HasDatabaseName("ix_plan_recipes_recipe");
        });

        // shopping_lists
        b.Entity<ShoppingList>(e =>
        {
            e.ToTable("shopping_lists");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.PlanId).HasColumnName("plan_id").IsRequired(false);
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
            e.Property(x => x.GeneratedAt).HasColumnName("generated_at").HasColumnType("datetime(3)")
                .HasDefaultValueSql("CURRENT_TIMESTAMP(3)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)")
                .HasDefaultValueSql("CURRENT_TIMESTAMP(3)").ValueGeneratedOnAdd();

            e.HasOne(x => x.Plan)
             .WithMany(p => p.ShoppingLists)
             .HasForeignKey(x => x.PlanId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Cascade)
             .HasConstraintName("fk_shopping_lists_plan");

            e.HasIndex(x => x.PlanId).HasDatabaseName("ix_shopping_lists_plan");
        });

        // shopping_list_items
        b.Entity<ShoppingListItem>(e =>
        {
            e.ToTable("shopping_list_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.ShoppingListId).HasColumnName("shopping_list_id");
            e.Property(x => x.IngredientId).HasColumnName("ingredient_id");
            e.Property(x => x.Quantity).HasColumnName("quantity").HasColumnType("decimal(10,3)");
            e.Property(x => x.Unit).HasColumnName("unit").HasMaxLength(20);
            e.Property(x => x.IsPurchased).HasColumnName("is_purchased").HasDefaultValue(false);
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue((ushort)0);

            e.HasOne(x => x.ShoppingList)
             .WithMany(sl => sl.Items)
             .HasForeignKey(x => x.ShoppingListId)
             .OnDelete(DeleteBehavior.Cascade)
             .HasConstraintName("fk_shopping_list_items_list");

            e.HasOne(x => x.Ingredient)
             .WithMany()
             .HasForeignKey(x => x.IngredientId)
             .OnDelete(DeleteBehavior.Restrict)
             .HasConstraintName("fk_shopping_list_items_ingredient");

            e.HasIndex(x => x.ShoppingListId).HasDatabaseName("ix_shopping_list_items_list");
            e.HasIndex(x => new { x.ShoppingListId, x.IngredientId, x.Unit })
             .IsUnique()
             .HasDatabaseName("uq_shopping_list_items_ingredient_unit");
        });
    }
}
