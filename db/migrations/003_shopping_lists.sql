-- 003_shopping_lists.sql
-- Adds meal Plans, plan_recipes slots, shopping_lists, and shopping_list_items.
-- MySQL 8, InnoDB, utf8mb4_unicode_ci. Schema-first: this file is the source of truth.
-- Depends on: 001_initial.sql (recipes, ingredients), 002_seed_demo.sql (demo recipes).

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 1;

-- -----------------------------------------------------------------------------
-- plans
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
-- plan_recipes  (one slot per plan × date × meal)
-- -----------------------------------------------------------------------------
CREATE TABLE plan_recipes (
    plan_id     BIGINT UNSIGNED                      NOT NULL,
    slot_date   DATE                                 NOT NULL,
    meal        ENUM('breakfast','lunch','dinner')   NOT NULL,
    recipe_id   BIGINT UNSIGNED                      NOT NULL,
    servings    TINYINT UNSIGNED                     NOT NULL DEFAULT 2,
    PRIMARY KEY (plan_id, slot_date, meal),
    KEY ix_plan_recipes_recipe (recipe_id),
    CONSTRAINT fk_plan_recipes_plan
        FOREIGN KEY (plan_id)   REFERENCES plans(id)   ON DELETE CASCADE,
    CONSTRAINT fk_plan_recipes_recipe
        FOREIGN KEY (recipe_id) REFERENCES recipes(id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- shopping_lists  (one list per plan, generated on demand)
-- -----------------------------------------------------------------------------
CREATE TABLE shopping_lists (
    id              BIGINT UNSIGNED  NOT NULL AUTO_INCREMENT,
    plan_id         BIGINT UNSIGNED  NOT NULL,
    name            VARCHAR(120)     NOT NULL,
    generated_at    DATETIME(3)      NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    created_at      DATETIME(3)      NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    PRIMARY KEY (id),
    KEY ix_shopping_lists_plan (plan_id),
    CONSTRAINT fk_shopping_lists_plan
        FOREIGN KEY (plan_id) REFERENCES plans(id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- shopping_list_items  (one row per ingredient+unit combination on a list)
-- -----------------------------------------------------------------------------
CREATE TABLE shopping_list_items (
    id                  BIGINT UNSIGNED   NOT NULL AUTO_INCREMENT,
    shopping_list_id    BIGINT UNSIGNED   NOT NULL,
    ingredient_id       INT UNSIGNED      NOT NULL,
    quantity            DECIMAL(10,3)     NULL,
    unit                VARCHAR(20)       NULL,
    is_purchased        TINYINT(1)        NOT NULL DEFAULT 0,
    sort_order          SMALLINT UNSIGNED NOT NULL DEFAULT 0,
    PRIMARY KEY (id),
    -- NULL unit values are excluded from uniqueness by MySQL's UNIQUE KEY semantics;
    -- that is acceptable for v1 (multiple unit-less rows can coexist per ingredient).
    UNIQUE KEY uq_shopping_list_items_ingredient_unit (shopping_list_id, ingredient_id, unit),
    KEY ix_shopping_list_items_list (shopping_list_id),
    CONSTRAINT fk_shopping_list_items_list
        FOREIGN KEY (shopping_list_id) REFERENCES shopping_lists(id) ON DELETE CASCADE,
    CONSTRAINT fk_shopping_list_items_ingredient
        FOREIGN KEY (ingredient_id)    REFERENCES ingredients(id)    ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- Seed: one demo plan, 3 days × 3 meals (idempotent via INSERT IGNORE)
-- Recipe IDs are resolved by slug so seed order is not load-bearing.
-- Plan id = 1, name = "Demo week", covering 2026-05-06 → 2026-05-08.
-- Slots:
--   Day 1 (2026-05-06): breakfast=overnight-oats, lunch=chana-masala,      dinner=palak-paneer
--   Day 2 (2026-05-07): breakfast=overnight-oats, lunch=cauliflower-rice-pulao, dinner=grilled-chicken-bowl
--   Day 3 (2026-05-08): breakfast=overnight-oats, lunch=palak-paneer,       dinner=chana-masala
-- -----------------------------------------------------------------------------
INSERT IGNORE INTO plans (id, name, start_date, end_date) VALUES
    (1, 'Demo week', '2026-05-06', '2026-05-08');

INSERT IGNORE INTO plan_recipes (plan_id, slot_date, meal, recipe_id, servings)
SELECT 1, slots.slot_date, slots.meal, r.id, 2
FROM recipes r
JOIN (
    SELECT '2026-05-06' AS slot_date, 'breakfast' AS meal, 'overnight-oats'           AS slug UNION ALL
    SELECT '2026-05-06',              'lunch',               'chana-masala'                    UNION ALL
    SELECT '2026-05-06',              'dinner',              'palak-paneer'                    UNION ALL
    SELECT '2026-05-07',              'breakfast',           'overnight-oats'                  UNION ALL
    SELECT '2026-05-07',              'lunch',               'cauliflower-rice-pulao'          UNION ALL
    SELECT '2026-05-07',              'dinner',              'grilled-chicken-bowl'            UNION ALL
    SELECT '2026-05-08',              'breakfast',           'overnight-oats'                  UNION ALL
    SELECT '2026-05-08',              'lunch',               'palak-paneer'                    UNION ALL
    SELECT '2026-05-08',              'dinner',              'chana-masala'
) slots ON r.slug = slots.slug;
