-- =============================================================
-- Elevator configuration linked to catalog products and quotes.
--
-- products.elevator_model_id marks a product that must ask the
-- customer for persons and floors. When it is NULL the product
-- behaves like a plain catalog item.
--
-- quote_items keeps the reference to the resolved capacity and
-- stop row plus a full snapshot, so an issued quote never changes
-- when the price list is edited later.
--
-- Every block is guarded, so the script can be re-run.
-- =============================================================

SET @has_product_column = (
    SELECT COUNT(*) FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'products'
      AND COLUMN_NAME = 'elevator_model_id');

SET @sql = IF(@has_product_column = 0,
    'ALTER TABLE products
        ADD COLUMN elevator_model_id BIGINT NULL AFTER currency,
        ADD CONSTRAINT fk_products_elevator_model FOREIGN KEY (elevator_model_id)
            REFERENCES elevator_models (model_id) ON DELETE SET NULL',
    'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @has_quote_column = (
    SELECT COUNT(*) FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'quote_items'
      AND COLUMN_NAME = 'elevator_capacity_id');

SET @sql = IF(@has_quote_column = 0,
    'ALTER TABLE quote_items
        ADD COLUMN elevator_capacity_id BIGINT NULL AFTER total,
        ADD COLUMN elevator_stop_price_id BIGINT NULL AFTER elevator_capacity_id,
        ADD COLUMN elevator_persons SMALLINT NULL AFTER elevator_stop_price_id,
        ADD COLUMN elevator_load_kg INT NULL AFTER elevator_persons,
        ADD COLUMN elevator_stops SMALLINT NULL AFTER elevator_load_kg,
        ADD COLUMN elevator_travel_meters SMALLINT NULL AFTER elevator_stops,
        ADD COLUMN elevator_pit_mm INT NULL AFTER elevator_travel_meters,
        ADD COLUMN elevator_overhead_mm INT NULL AFTER elevator_pit_mm,
        ADD CONSTRAINT fk_quote_items_elevator_capacity FOREIGN KEY (elevator_capacity_id)
            REFERENCES elevator_capacities (capacity_id) ON DELETE SET NULL,
        ADD CONSTRAINT fk_quote_items_elevator_stop_price FOREIGN KEY (elevator_stop_price_id)
            REFERENCES elevator_stop_prices (stop_price_id) ON DELETE SET NULL',
    'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- Link the two test products to the Symbio model (no-op when the
-- seed has not been applied yet or the products do not exist).
UPDATE products
SET elevator_model_id = (SELECT model_id FROM elevator_models WHERE code = 'SYM')
WHERE sku IN ('TEST-20261105-86B16D-P01', 'TEST-20261105-86B16D-P02')
  AND elevator_model_id IS NULL;
