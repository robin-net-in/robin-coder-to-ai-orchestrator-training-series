-- 004_seed_shopping_lists.sql
-- Demo shopping list seeded from the recipes in 002_seed_demo.sql.
-- Idempotent:
--   * shopping_lists has no natural-key UNIQUE, so we guard with WHERE NOT EXISTS on `name`.
--   * shopping_list_items has UNIQUE (list_id, ingredient_id, unit), so INSERT IGNORE handles repeats.
-- Depends on: 001_initial.sql, 002_seed_demo.sql, 003_shopping_lists.sql.

SET NAMES utf8mb4;

-- -----------------------------------------------------------------------------
-- shopping_lists
-- One demo list aggregating ingredients from three recipes:
--   Chana Masala, Grilled Chicken Bowl, Overnight Oats.
-- -----------------------------------------------------------------------------
INSERT INTO shopping_lists (name, notes)
SELECT 'Demo — Week of May 4', 'Seeded by 004_seed_shopping_lists.sql'
WHERE NOT EXISTS (
    SELECT 1 FROM shopping_lists WHERE name = 'Demo — Week of May 4'
);

-- -----------------------------------------------------------------------------
-- shopping_list_items
-- Aggregated by (ingredient, unit), summing quantities across the three
-- recipes. NULL-quantity rows ("salt to taste") propagate as NULL — matches
-- ShoppingListService aggregation rule.
--
-- The list_id is resolved by name; the ingredient_id is resolved by slug
-- so the seed survives id renumbering. sort_order is assigned via the
-- ROW_NUMBER pattern (MySQL 8 supports window functions).
-- -----------------------------------------------------------------------------
INSERT IGNORE INTO shopping_list_items
    (list_id, ingredient_id, quantity, unit, purchased, sort_order)
SELECT
    sl.id                                                  AS list_id,
    i.id                                                   AS ingredient_id,
    src.quantity                                           AS quantity,
    src.unit                                               AS unit,
    0                                                      AS purchased,
    ROW_NUMBER() OVER (ORDER BY src.ing_slug, src.unit)    AS sort_order
FROM shopping_lists sl
JOIN (
    -- (slug, quantity, unit) — pre-aggregated across the three recipes.
    -- Where the same ingredient appears in multiple recipes with the same
    -- unit, quantities are summed. NULL units / NULL quantities preserved.
    SELECT 'chickpeas'        AS ing_slug, 250  AS quantity, 'g'     AS unit UNION ALL
    SELECT 'onion',                          2,                'piece'        UNION ALL
    SELECT 'tomato',                         3,                'piece'        UNION ALL
    SELECT 'garlic',                         4,                'clove'        UNION ALL
    SELECT 'ginger',                         1,                'tbsp'         UNION ALL
    SELECT 'green-chilli',                   2,                'piece'        UNION ALL
    SELECT 'cumin-seeds',                    1,                'tsp'          UNION ALL
    SELECT 'olive-oil',                      3,                'tbsp'         UNION ALL  -- 2 (chana masala) + 1 (chicken bowl)
    SELECT 'coriander-leaves',               1,                'tbsp'         UNION ALL
    SELECT 'chicken-breast',                 250,              'g'            UNION ALL
    SELECT 'basmati-rice',                   150,              'g'            UNION ALL
    SELECT 'lemon',                          1,                'piece'        UNION ALL
    SELECT 'black-pepper',                   1,                'tsp'          UNION ALL
    SELECT 'rolled-oats',                    60,               'g'            UNION ALL
    SELECT 'almond-milk',                    200,              'ml'           UNION ALL
    SELECT 'banana',                         1,                'piece'        UNION ALL
    SELECT 'peanut-butter',                  1,                'tbsp'         UNION ALL
    SELECT 'salt',                           NULL,             NULL
) src ON 1=1
JOIN ingredients i ON i.slug = src.ing_slug
WHERE sl.name = 'Demo — Week of May 4';
