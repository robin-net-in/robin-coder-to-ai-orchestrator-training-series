-- 005_plans.sql
-- Creates the plans and plan_recipes tables.
-- MySQL 8, InnoDB, utf8mb4_unicode_ci. Schema-first: this file is the source of truth.
-- Depends on: 001_initial.sql (recipes table must exist).
--
-- Entity spec:
--   Plan      — api/Domain/Plan.cs        (StartDate/EndDate are non-nullable DateOnly → DATE NOT NULL)
--   PlanRecipe — api/Domain/PlanRecipe.cs  (composite PK: plan_id, slot_date, meal)
--   Meal enum — api/Domain/Meal.cs         (Breakfast, Lunch, Dinner → stored lowercase)
--
-- Index / constraint names match PlannerDbContext.cs exactly:
--   fk_plan_recipes_plan, fk_plan_recipes_recipe, ix_plan_recipes_recipe

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 1;

-- -----------------------------------------------------------------------------
-- plans
-- One row per meal plan (a named date-range owned by the user).
-- start_date and end_date are DATE NOT NULL because the C# entity exposes
-- non-nullable DateOnly properties — there is no valid plan without a range.
-- -----------------------------------------------------------------------------
CREATE TABLE plans (
    id          BIGINT UNSIGNED  NOT NULL AUTO_INCREMENT,
    name        VARCHAR(120)     NOT NULL,
    start_date  DATE             NOT NULL,
    end_date    DATE             NOT NULL,
    created_at  DATETIME(3)      NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    updated_at  DATETIME(3)      NOT NULL DEFAULT CURRENT_TIMESTAMP(3)
                                 ON UPDATE CURRENT_TIMESTAMP(3),
    PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- plan_recipes
-- One row per (plan, date, meal) slot.  The composite PK enforces that each
-- meal slot within a plan can hold exactly one recipe.
--
-- meal is stored as a lowercase enum to match the C# HasConversion:
--   v => v.ToString().ToLowerInvariant()
--
-- FKs:
--   plan_id  → plans(id)   ON DELETE CASCADE  (slot disappears with its plan)
--   recipe_id → recipes(id) ON DELETE RESTRICT (don't silently delete a used recipe)
-- -----------------------------------------------------------------------------
CREATE TABLE plan_recipes (
    plan_id     BIGINT UNSIGNED                    NOT NULL,
    slot_date   DATE                               NOT NULL,
    meal        ENUM('breakfast','lunch','dinner') NOT NULL,
    recipe_id   BIGINT UNSIGNED                    NOT NULL,
    servings    TINYINT UNSIGNED                   NOT NULL DEFAULT 2,
    PRIMARY KEY (plan_id, slot_date, meal),
    KEY ix_plan_recipes_recipe (recipe_id),
    CONSTRAINT fk_plan_recipes_plan
        FOREIGN KEY (plan_id)   REFERENCES plans(id)   ON DELETE CASCADE,
    CONSTRAINT fk_plan_recipes_recipe
        FOREIGN KEY (recipe_id) REFERENCES recipes(id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
