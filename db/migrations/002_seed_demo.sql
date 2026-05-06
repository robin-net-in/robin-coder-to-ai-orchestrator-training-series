-- 002_seed_demo.sql
-- Demo data for v0. Idempotent via INSERT IGNORE on natural keys (slug).
-- Assumes 001_initial.sql has run and dietary_tags seed is present.

SET NAMES utf8mb4;

-- -----------------------------------------------------------------------------
-- Ingredients (canonical, slug = natural key)
-- -----------------------------------------------------------------------------
INSERT IGNORE INTO ingredients (name, slug) VALUES
    ('paneer',           'paneer'),
    ('spinach',          'spinach'),
    ('tomato',           'tomato'),
    ('onion',            'onion'),
    ('garlic',           'garlic'),
    ('ginger',           'ginger'),
    ('green chilli',     'green-chilli'),
    ('basmati rice',     'basmati-rice'),
    ('chickpeas',        'chickpeas'),
    ('chicken breast',   'chicken-breast'),
    ('olive oil',        'olive-oil'),
    ('cumin seeds',      'cumin-seeds'),
    ('coriander leaves', 'coriander-leaves'),
    ('lemon',            'lemon'),
    ('salt',             'salt'),
    ('black pepper',     'black-pepper'),
    ('almond milk',      'almond-milk'),
    ('rolled oats',      'rolled-oats'),
    ('banana',           'banana'),
    ('peanut butter',    'peanut-butter'),
    ('cauliflower',      'cauliflower'),
    ('greek yogurt',     'greek-yogurt'),
    ('cucumber',         'cucumber'),
    ('mint',             'mint'),
    ('whole wheat flour','whole-wheat-flour');

-- -----------------------------------------------------------------------------
-- Recipes (slug = natural key)
-- -----------------------------------------------------------------------------
INSERT IGNORE INTO recipes
    (title, slug, description, servings, prep_minutes, cook_minutes, calories_kcal, cost_inr, source_url)
VALUES
    ('Palak Paneer',           'palak-paneer',
     'Creamy spinach curry with cubes of paneer.',                        2, 15, 25,  520, 220.00, NULL),
    ('Chana Masala',           'chana-masala',
     'North Indian chickpea curry, vegan and high-protein.',              2, 10, 30,  480, 140.00, NULL),
    ('Grilled Chicken Bowl',   'grilled-chicken-bowl',
     'Lemon-pepper chicken over basmati with cucumber raita on the side.',2, 15, 20,  610, 260.00, NULL),
    ('Overnight Oats',         'overnight-oats',
     'No-cook oats soaked in almond milk, topped with banana.',           1,  5,  0,  380,  90.00, NULL),
    ('Cauliflower Rice Pulao', 'cauliflower-rice-pulao',
     'Low-carb cauliflower pulao with cumin tempering.',                  2, 10, 15,  240, 130.00, NULL),
    ('Cucumber Mint Raita',    'cucumber-mint-raita',
     'Cooling yogurt side with cucumber and mint.',                       2,  5,  0,  120,  70.00, NULL);

-- -----------------------------------------------------------------------------
-- recipe_ingredients (lookup via slugs to keep referential integrity)
-- -----------------------------------------------------------------------------

-- Palak Paneer
INSERT IGNORE INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit, notes, sort_order)
SELECT r.id, i.id, q.quantity, q.unit, q.notes, q.sort_order
FROM recipes r
JOIN (
    SELECT 'spinach'         AS ing, 300 AS quantity, 'g'    AS unit, 'washed'         AS notes, 1 AS sort_order UNION ALL
    SELECT 'paneer',                  200,             'g',          'cubed',                     2 UNION ALL
    SELECT 'onion',                   1,               'piece',      'finely chopped',            3 UNION ALL
    SELECT 'tomato',                  2,               'piece',      'pureed',                    4 UNION ALL
    SELECT 'garlic',                  4,               'clove',      NULL,                        5 UNION ALL
    SELECT 'ginger',                  1,               'tbsp',       'grated',                    6 UNION ALL
    SELECT 'olive oil',               2,               'tbsp',       NULL,                        7 UNION ALL
    SELECT 'salt',                    NULL,            NULL,         'to taste',                  8
) q ON 1=1
JOIN ingredients i ON i.slug = REPLACE(LOWER(q.ing),' ','-')
WHERE r.slug = 'palak-paneer';

-- Chana Masala
INSERT IGNORE INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit, notes, sort_order)
SELECT r.id, i.id, q.quantity, q.unit, q.notes, q.sort_order
FROM recipes r
JOIN (
    SELECT 'chickpeas'    AS ing, 250 AS quantity, 'g'    AS unit, 'soaked overnight' AS notes, 1 AS sort_order UNION ALL
    SELECT 'onion',                2,               'piece',      'chopped',                     2 UNION ALL
    SELECT 'tomato',               3,               'piece',      'chopped',                     3 UNION ALL
    SELECT 'garlic',               4,               'clove',      NULL,                          4 UNION ALL
    SELECT 'ginger',               1,               'tbsp',       'grated',                      5 UNION ALL
    SELECT 'green chilli',         2,               'piece',      'slit',                        6 UNION ALL
    SELECT 'cumin seeds',          1,               'tsp',        NULL,                          7 UNION ALL
    SELECT 'olive oil',            2,               'tbsp',       NULL,                          8 UNION ALL
    SELECT 'coriander leaves',     1,               'tbsp',       'for garnish',                 9 UNION ALL
    SELECT 'salt',                 NULL,            NULL,         'to taste',                   10
) q ON 1=1
JOIN ingredients i ON i.slug = REPLACE(LOWER(q.ing),' ','-')
WHERE r.slug = 'chana-masala';

-- Grilled Chicken Bowl
INSERT IGNORE INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit, notes, sort_order)
SELECT r.id, i.id, q.quantity, q.unit, q.notes, q.sort_order
FROM recipes r
JOIN (
    SELECT 'chicken breast' AS ing, 250 AS quantity, 'g'   AS unit, 'butterflied' AS notes, 1 AS sort_order UNION ALL
    SELECT 'basmati rice',           150,             'g',         'rinsed',                2 UNION ALL
    SELECT 'lemon',                  1,               'piece',     'juiced',                3 UNION ALL
    SELECT 'olive oil',              1,               'tbsp',      NULL,                    4 UNION ALL
    SELECT 'black pepper',           1,               'tsp',       NULL,                    5 UNION ALL
    SELECT 'salt',                   NULL,            NULL,        'to taste',              6
) q ON 1=1
JOIN ingredients i ON i.slug = REPLACE(LOWER(q.ing),' ','-')
WHERE r.slug = 'grilled-chicken-bowl';

-- Overnight Oats
INSERT IGNORE INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit, notes, sort_order)
SELECT r.id, i.id, q.quantity, q.unit, q.notes, q.sort_order
FROM recipes r
JOIN (
    SELECT 'rolled oats'    AS ing, 60  AS quantity, 'g'  AS unit, NULL AS notes, 1 AS sort_order UNION ALL
    SELECT 'almond milk',            200,             'ml',        NULL,           2 UNION ALL
    SELECT 'banana',                 1,               'piece',     'sliced',       3 UNION ALL
    SELECT 'peanut butter',          1,               'tbsp',      NULL,           4
) q ON 1=1
JOIN ingredients i ON i.slug = REPLACE(LOWER(q.ing),' ','-')
WHERE r.slug = 'overnight-oats';

-- Cauliflower Rice Pulao
INSERT IGNORE INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit, notes, sort_order)
SELECT r.id, i.id, q.quantity, q.unit, q.notes, q.sort_order
FROM recipes r
JOIN (
    SELECT 'cauliflower'   AS ing, 400 AS quantity, 'g'    AS unit, 'riced' AS notes, 1 AS sort_order UNION ALL
    SELECT 'cumin seeds',           1,               'tsp',        NULL,             2 UNION ALL
    SELECT 'onion',                 1,               'piece',      'sliced',         3 UNION ALL
    SELECT 'green chilli',          1,               'piece',      'slit',           4 UNION ALL
    SELECT 'olive oil',             1,               'tbsp',       NULL,             5 UNION ALL
    SELECT 'salt',                  NULL,            NULL,         'to taste',       6
) q ON 1=1
JOIN ingredients i ON i.slug = REPLACE(LOWER(q.ing),' ','-')
WHERE r.slug = 'cauliflower-rice-pulao';

-- Cucumber Mint Raita
INSERT IGNORE INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit, notes, sort_order)
SELECT r.id, i.id, q.quantity, q.unit, q.notes, q.sort_order
FROM recipes r
JOIN (
    SELECT 'greek yogurt' AS ing, 200 AS quantity, 'g'    AS unit, 'whisked' AS notes, 1 AS sort_order UNION ALL
    SELECT 'cucumber',             1,               'piece',      'grated',            2 UNION ALL
    SELECT 'mint',                 10,              'g',          'chopped',           3 UNION ALL
    SELECT 'salt',                 NULL,            NULL,         'to taste',          4
) q ON 1=1
JOIN ingredients i ON i.slug = REPLACE(LOWER(q.ing),' ','-')
WHERE r.slug = 'cucumber-mint-raita';

-- -----------------------------------------------------------------------------
-- recipe_tags (lookup tags by slug; slugs from 001_initial.sql seed)
-- -----------------------------------------------------------------------------

-- Palak Paneer: vegetarian, gluten-free
INSERT IGNORE INTO recipe_tags (recipe_id, tag_id)
SELECT r.id, t.id FROM recipes r JOIN dietary_tags t ON t.slug IN ('vegetarian','gluten-free')
WHERE r.slug = 'palak-paneer';

-- Chana Masala: vegan, vegetarian, gluten-free, lactose-free, high-protein
INSERT IGNORE INTO recipe_tags (recipe_id, tag_id)
SELECT r.id, t.id FROM recipes r JOIN dietary_tags t
    ON t.slug IN ('vegan','vegetarian','gluten-free','lactose-free','high-protein')
WHERE r.slug = 'chana-masala';

-- Grilled Chicken Bowl: gluten-free, lactose-free, high-protein
INSERT IGNORE INTO recipe_tags (recipe_id, tag_id)
SELECT r.id, t.id FROM recipes r JOIN dietary_tags t
    ON t.slug IN ('gluten-free','lactose-free','high-protein')
WHERE r.slug = 'grilled-chicken-bowl';

-- Overnight Oats: vegan, vegetarian, lactose-free
INSERT IGNORE INTO recipe_tags (recipe_id, tag_id)
SELECT r.id, t.id FROM recipes r JOIN dietary_tags t
    ON t.slug IN ('vegan','vegetarian','lactose-free')
WHERE r.slug = 'overnight-oats';

-- Cauliflower Rice Pulao: vegan, vegetarian, gluten-free, lactose-free, low-carb
INSERT IGNORE INTO recipe_tags (recipe_id, tag_id)
SELECT r.id, t.id FROM recipes r JOIN dietary_tags t
    ON t.slug IN ('vegan','vegetarian','gluten-free','lactose-free','low-carb')
WHERE r.slug = 'cauliflower-rice-pulao';

-- Cucumber Mint Raita: vegetarian, gluten-free, low-carb, high-protein
INSERT IGNORE INTO recipe_tags (recipe_id, tag_id)
SELECT r.id, t.id FROM recipes r JOIN dietary_tags t
    ON t.slug IN ('vegetarian','gluten-free','low-carb','high-protein')
WHERE r.slug = 'cucumber-mint-raita';
