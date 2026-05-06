-- 003_shopping_lists.sql
-- Adds shopping_lists and shopping_list_items tables.
-- MySQL 8, InnoDB, utf8mb4_unicode_ci. Schema-first: this file is the source of truth.
-- Depends on: 001_initial.sql (ingredients table must exist).

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 1;

-- -----------------------------------------------------------------------------
-- shopping_lists
-- A named, user-facing shopping list (e.g. generated from a meal plan).
-- -----------------------------------------------------------------------------
CREATE TABLE shopping_lists (
    id          BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    name        VARCHAR(120)    NOT NULL,
    notes       VARCHAR(500)    NULL,
    created_at  DATETIME(3)     NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    updated_at  DATETIME(3)     NOT NULL DEFAULT CURRENT_TIMESTAMP(3)
                                ON UPDATE CURRENT_TIMESTAMP(3),
    PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- shopping_list_items
-- One row per ingredient per list. A UNIQUE key prevents duplicate
-- (list, ingredient, unit) combinations; NULL unit is treated as a distinct
-- value by MySQL's UNIQUE semantics, so callers should normalise NULL to ''
-- if a single canonical "unitless" row per ingredient is required.
-- -----------------------------------------------------------------------------
CREATE TABLE shopping_list_items (
    id              BIGINT UNSIGNED   NOT NULL AUTO_INCREMENT,
    list_id         BIGINT UNSIGNED   NOT NULL,
    ingredient_id   INT UNSIGNED      NOT NULL,
    quantity        DECIMAL(10,3)     NULL,
    unit            VARCHAR(20)       NULL,
    purchased       TINYINT(1)        NOT NULL DEFAULT 0,
    sort_order      SMALLINT UNSIGNED NOT NULL DEFAULT 0,
    PRIMARY KEY (id),
    UNIQUE KEY uq_sli_list_ing_unit (list_id, ingredient_id, unit),
    KEY ix_sli_list (list_id),
    CONSTRAINT fk_sli_list
        FOREIGN KEY (list_id)       REFERENCES shopping_lists(id) ON DELETE CASCADE,
    CONSTRAINT fk_sli_ingredient
        FOREIGN KEY (ingredient_id) REFERENCES ingredients(id)    ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
