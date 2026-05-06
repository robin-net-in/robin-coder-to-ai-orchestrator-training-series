-- 006_shopping_lists_plan_link.sql
-- Wires shopping_lists and shopping_list_items to match the C# DbContext.
-- Depends on: 001_initial.sql, 003_shopping_lists.sql, 004_seed_shopping_lists.sql, 005_plans.sql
--
-- WHY THIS MIGRATION EXISTS
-- --------------------------
-- After 003/004 created the shopping tables with provisional column names, the
-- C# DbContext (api/Persistence/PlannerDbContext.cs) requires:
--
--   shopping_lists      — add plan_id (FK → plans, nullable) and generated_at.
--   shopping_list_items — rename list_id → shopping_list_id and
--                         purchased → is_purchased; rebuild all indexes and FK
--                         constraints under the canonical DbContext names.
--
-- The 004 demo seed row has no associated plan, so plan_id is added as NULL.
-- generated_at is NOT NULL but must be backfilled before the constraint lands
-- (two-step ALTER: add nullable → UPDATE → tighten).
--
-- Forward-only. Run exactly once, in order after 004 and 005.

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;   -- suppress FK checks during structural rewiring

-- =============================================================================
-- 1. shopping_lists — add plan_id column (nullable; demo row has no plan)
-- =============================================================================
ALTER TABLE shopping_lists
    ADD COLUMN plan_id BIGINT UNSIGNED NULL AFTER id;

-- =============================================================================
-- 2. shopping_lists — add generated_at as nullable, backfill, then tighten
-- =============================================================================
-- Step 2a: add as nullable so the ALTER succeeds on a populated table
ALTER TABLE shopping_lists
    ADD COLUMN generated_at DATETIME(3) NULL;

-- Step 2b: backfill from created_at for any rows that have no value yet
UPDATE shopping_lists
SET    generated_at = created_at
WHERE  generated_at IS NULL;

-- Step 2c: tighten to NOT NULL with a server-side default for future inserts
ALTER TABLE shopping_lists
    MODIFY COLUMN generated_at DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3);

-- =============================================================================
-- 3. shopping_lists — index and FK for plan_id
--    Constraint name: fk_shopping_lists_plan   (matches DbContext HasConstraintName)
--    Index name:      ix_shopping_lists_plan    (matches DbContext HasDatabaseName)
-- =============================================================================
ALTER TABLE shopping_lists
    ADD INDEX ix_shopping_lists_plan (plan_id);

ALTER TABLE shopping_lists
    ADD CONSTRAINT fk_shopping_lists_plan
        FOREIGN KEY (plan_id) REFERENCES plans(id) ON DELETE CASCADE;

-- =============================================================================
-- 4. shopping_list_items — rename columns to match DbContext
--    list_id   → shopping_list_id
--    purchased → is_purchased
-- =============================================================================
ALTER TABLE shopping_list_items
    RENAME COLUMN list_id   TO shopping_list_id,
    RENAME COLUMN purchased TO is_purchased;

-- =============================================================================
-- 5. shopping_list_items — drop old FKs and indexes, rebuild under canonical names
--    Old names (from 003): fk_sli_list, fk_sli_ingredient, uq_sli_list_ing_unit, ix_sli_list
--    New names (DbContext): fk_shopping_list_items_list, fk_shopping_list_items_ingredient,
--                           uq_shopping_list_items_ingredient_unit, ix_shopping_list_items_list
-- =============================================================================

-- 5a: drop old FKs (must happen before their backing indexes can be dropped)
ALTER TABLE shopping_list_items
    DROP FOREIGN KEY fk_sli_list,
    DROP FOREIGN KEY fk_sli_ingredient;

-- 5b: drop old indexes (now unblocked)
ALTER TABLE shopping_list_items
    DROP INDEX uq_sli_list_ing_unit,
    DROP INDEX ix_sli_list;

-- 5c: re-create indexes under canonical DbContext names
ALTER TABLE shopping_list_items
    ADD UNIQUE KEY uq_shopping_list_items_ingredient_unit (shopping_list_id, ingredient_id, unit),
    ADD KEY        ix_shopping_list_items_list             (shopping_list_id);

-- 5d: re-create foreign keys under canonical DbContext names
ALTER TABLE shopping_list_items
    ADD CONSTRAINT fk_shopping_list_items_list
        FOREIGN KEY (shopping_list_id) REFERENCES shopping_lists(id) ON DELETE CASCADE,
    ADD CONSTRAINT fk_shopping_list_items_ingredient
        FOREIGN KEY (ingredient_id)    REFERENCES ingredients(id)    ON DELETE RESTRICT;

-- =============================================================================
-- Re-enable FK checks
-- =============================================================================
SET FOREIGN_KEY_CHECKS = 1;
