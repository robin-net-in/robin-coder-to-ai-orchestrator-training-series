-- 001_initial.sql
-- v0 schema: recipes, ingredients, dietary tags, and join tables.
-- MySQL 8, InnoDB, utf8mb4_unicode_ci. Schema-first: this file is the source of truth.

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 1;

-- -----------------------------------------------------------------------------
-- recipes
-- -----------------------------------------------------------------------------
CREATE TABLE recipes (
    id              BIGINT UNSIGNED  NOT NULL AUTO_INCREMENT,
    title           VARCHAR(200)     NOT NULL,
    slug            VARCHAR(220)     NOT NULL,
    description     TEXT             NULL,
    servings        TINYINT UNSIGNED NOT NULL DEFAULT 2,
    prep_minutes    SMALLINT UNSIGNED NULL,
    cook_minutes    SMALLINT UNSIGNED NULL,
    calories_kcal   INT UNSIGNED     NULL,
    cost_inr        DECIMAL(8,2)     NULL,
    source_url      VARCHAR(500)     NULL,
    created_at      DATETIME(3)      NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    updated_at      DATETIME(3)      NOT NULL DEFAULT CURRENT_TIMESTAMP(3)
                                     ON UPDATE CURRENT_TIMESTAMP(3),
    PRIMARY KEY (id),
    UNIQUE KEY uq_recipes_slug (slug),
    KEY ix_recipes_title (title)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- ingredients (canonical, deduped via slug)
-- -----------------------------------------------------------------------------
CREATE TABLE ingredients (
    id          INT UNSIGNED   NOT NULL AUTO_INCREMENT,
    name        VARCHAR(120)   NOT NULL,
    slug        VARCHAR(140)   NOT NULL,
    created_at  DATETIME(3)    NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    PRIMARY KEY (id),
    UNIQUE KEY uq_ingredients_slug (slug)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- recipe_ingredients (composite PK; the pair is the identity)
-- -----------------------------------------------------------------------------
CREATE TABLE recipe_ingredients (
    recipe_id       BIGINT UNSIGNED   NOT NULL,
    ingredient_id   INT UNSIGNED      NOT NULL,
    quantity        DECIMAL(10,3)     NULL,
    unit            VARCHAR(20)       NULL,
    notes           VARCHAR(200)      NULL,
    sort_order      SMALLINT UNSIGNED NOT NULL DEFAULT 0,
    PRIMARY KEY (recipe_id, ingredient_id),
    KEY ix_recipe_ingredients_ingredient (ingredient_id),
    CONSTRAINT fk_recipe_ingredients_recipe
        FOREIGN KEY (recipe_id)     REFERENCES recipes(id)     ON DELETE CASCADE,
    CONSTRAINT fk_recipe_ingredients_ingredient
        FOREIGN KEY (ingredient_id) REFERENCES ingredients(id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- dietary_tags (stable slug — referenced by user profile slugs later)
-- -----------------------------------------------------------------------------
CREATE TABLE dietary_tags (
    id          SMALLINT UNSIGNED NOT NULL AUTO_INCREMENT,
    slug        VARCHAR(40)       NOT NULL,
    label       VARCHAR(80)       NOT NULL,
    description VARCHAR(240)      NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_dietary_tags_slug (slug)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- recipe_tags (composite PK; FR-107 filter)
-- -----------------------------------------------------------------------------
CREATE TABLE recipe_tags (
    recipe_id   BIGINT UNSIGNED   NOT NULL,
    tag_id      SMALLINT UNSIGNED NOT NULL,
    PRIMARY KEY (recipe_id, tag_id),
    KEY ix_recipe_tags_tag (tag_id),
    CONSTRAINT fk_recipe_tags_recipe
        FOREIGN KEY (recipe_id) REFERENCES recipes(id)      ON DELETE CASCADE,
    CONSTRAINT fk_recipe_tags_tag
        FOREIGN KEY (tag_id)    REFERENCES dietary_tags(id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- Seed: dietary tags (idempotent)
-- -----------------------------------------------------------------------------
INSERT IGNORE INTO dietary_tags (slug, label, description) VALUES
    ('vegan',         'Vegan',         'Contains no animal-derived ingredients.'),
    ('vegetarian',    'Vegetarian',    'Contains no meat, poultry, or fish.'),
    ('gluten-free',   'Gluten-free',   'Contains no wheat, barley, rye, or derivatives.'),
    ('lactose-free',  'Lactose-free',  'Contains no lactose-containing dairy.'),
    ('low-carb',      'Low-carb',      'Reduced carbohydrate content per serving.'),
    ('high-protein',  'High-protein',  'Elevated protein content per serving.');
