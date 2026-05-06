-- 005_shopping_lists_plan_link.sql
-- Depends on: 001_initial.sql, 002_seed_demo.sql, 003_shopping_lists.sql, 004_seed_shopping_lists.sql
--
-- WHY THIS MIGRATION EXISTS
-- --------------------------
-- The C# DbContext (api/Persistence/PlannerDbContext.cs) was written against a
-- target schema that differs from what 003/004 created:
--
--   shopping_lists      — needs plan_id (FK → plans) and generated_at columns.
--   shopping_list_items — column names list_id/purchased must become
--                         shopping_list_id/is_purchased; indexes and FK
--                         constraints must be renamed to match DbContext names.
--
-- The plans / plan_recipes tables are also referenced by the DbContext but did
-- not exist yet; they are created here (stub only — full seeding deferred) so
-- that the fk_shopping_lists_plan foreign key can be applied.
--
-- The 004 demo seed row has no associated plan, so plan_id is added as NULL.
-- generated_at is NOT NULL but must be backfilled from created_at before the
-- NOT NULL constraint lands (two-step ALTER: add nullable, UPDATE, then tighten).
--
-- Forward-only migration: run exactly once, in order after 004.
-- CREATE TABLE statements use IF NOT EXISTS for safety on a fresh DB; ALTER
-- TABLE statements are not guarded and must not be re-run on an already-migrated
-- database.

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;   -- suppress FK checks during structural rewiring

-- =============================================================================
-- 1. plans (stub table required before shopping_lists can reference it)
-- =============================================================================
CREATE TABLE IF NOT EXISTS plans (
    id          BIGINT UNSIGNED  NOT NULL AUTO_INCREMENT,
    name        VARCHAR(120)     NOT NULL,
    start_date  DATE             NULL,
    end_date    DATE             NULL,
    created_at  DATETIME(3)      NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    updated_at  DATETIME(3)      NOT NULL DEFAULT CURRENT_TIMESTAMP(3)
                                 ON UPDATE CURRENT_TIMESTAMP(3),
    PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- =============================================================================
-- 2. plan_recipes (stub; referenced by DbContext PlanRecipe entity)
-- =============================================================================
CREATE TABLE IF NOT EXISTS plan_recipes (
    plan_id     BIGINT UNSIGNED                          NOT NULL,
    slot_date   DATE                                     NOT NULL,
    meal        ENUM('breakfast','lunch','dinner')       NOT NULL,
    recipe_id   BIGINT UNSIGNED                          NOT NULL,
    servings    TINYINT UNSIGNED                         NOT NULL DEFAULT 2,
    PRIMARY KEY (plan_id, slot_date, meal),
    KEY ix_plan_recipes_recipe (recipe_id),
    CONSTRAINT fk_plan_recipes_plan
        FOREIGN KEY (plan_id)   REFERENCES plans(id)   ON DELETE CASCADE,
    CONSTRAINT fk_plan_recipes_recipe
        FOREIGN KEY (recipe_id) REFERENCES recipes(id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- =============================================================================
-- 3. shopping_lists — add plan_id column (NULL-able; demo row has no plan)
-- =============================================================================
ALTER TABLE shopping_lists
    ADD COLUMN plan_id BIGINT UNSIGNED NULL AFTER id;

-- =============================================================================
-- 4. shopping_lists — add generated_at as NULL first, backfill, then tighten
-- =============================================================================
-- Step 4a: add as nullable so the ALTER succeeds on a populated table
ALTER TABLE shopping_lists
    ADD COLUMN generated_at DATETIME(3) NULL;

-- Step 4b: backfill from created_at for any rows that have no value yet
UPDATE shopping_lists
SET    generated_at = created_at
WHERE  generated_at IS NULL;

-- Step 4c: tighten to NOT NULL with a server-side default for future inserts
ALTER TABLE shopping_lists
    MODIFY COLUMN generated_at DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3);

-- =============================================================================
-- 5. shopping_lists — index and FK for plan_id
-- =============================================================================
-- Add index
ALTER TABLE shopping_lists
    ADD INDEX ix_shopping_lists_plan (plan_id);

-- Drop old FK if it somehow already exists (re-run safety), then add canonical one
ALTER TABLE shopping_lists
    ADD CONSTRAINT fk_shopping_lists_plan
        FOREIGN KEY (plan_id) REFERENCES plans(id) ON DELETE CASCADE;

-- =============================================================================
-- 6. shopping_list_items — rename columns to match DbContext
-- =============================================================================
-- MySQL 8 RENAME COLUMN is clean and preserves all data.
ALTER TABLE shopping_list_items
    RENAME COLUMN list_id   TO shopping_list_id,
    RENAME COLUMN purchased TO is_purchased;

-- =============================================================================
-- 7. shopping_list_items — drop old foreign keys first (required before the
--    indexes they back can be dropped), then drop old indexes, then add new
--    indexes and constraints under canonical DbContext names.
-- =============================================================================

-- 7a: drop old FKs
ALTER TABLE shopping_list_items
    DROP FOREIGN KEY fk_sli_list,
    DROP FOREIGN KEY fk_sli_ingredient;

-- 7b: drop old indexes (now unblocked)
ALTER TABLE shopping_list_items
    DROP INDEX uq_sli_list_ing_unit,
    DROP INDEX ix_sli_list;

-- 7c: re-create indexes under canonical names
ALTER TABLE shopping_list_items
    ADD UNIQUE KEY uq_shopping_list_items_ingredient_unit (shopping_list_id, ingredient_id, unit),
    ADD KEY        ix_shopping_list_items_list             (shopping_list_id);

-- 7d: re-create foreign keys under canonical names
ALTER TABLE shopping_list_items
    ADD CONSTRAINT fk_shopping_list_items_list
        FOREIGN KEY (shopping_list_id) REFERENCES shopping_lists(id) ON DELETE CASCADE,
    ADD CONSTRAINT fk_shopping_list_items_ingredient
        FOREIGN KEY (ingredient_id)    REFERENCES ingredients(id)    ON DELETE RESTRICT;

-- =============================================================================
-- Re-enable FK checks
-- =============================================================================
SET FOREIGN_KEY_CHECKS = 1;
