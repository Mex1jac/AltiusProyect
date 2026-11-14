-- =============================================================
-- Symbio (SYM) configuration seed - price list TR.220.27.04
-- Source: TR.220.27.04 SYM 320-1600KG.pdf (pages 3-10).
--
-- The capacity title (load in kg + persons) is the key of the model:
--   elevator_capacities -> elevator_stop_prices        (14 per capacity)
--                       -> elevator_standard_dimensions (1:1)
--                       -> elevator_minimum_dimensions  (1:1)
--
-- price_amount is intentionally left NULL; only the field exists.
-- Every statement is idempotent, so the script can be re-run.
-- =============================================================

INSERT INTO elevator_models (code, name, price_list_reference)
VALUES ('SYM', 'Symbio', 'TR.220.27.04')
ON DUPLICATE KEY UPDATE name = VALUES(name),
    price_list_reference = VALUES(price_list_reference), is_active = TRUE;

SET @model_id = (SELECT model_id FROM elevator_models WHERE code = 'SYM');

INSERT INTO elevator_capacities (model_id, load_kg, persons, speed_mps, source_title, sort_order)
VALUES
    (@model_id, 320, 4, 1.00, '320 Kg (4 Pers.) 1 m/s', 1),
    (@model_id, 450, 6, 1.00, '450 Kg (6 Pers.) 1 m/s', 2),
    (@model_id, 630, 8, 1.00, '630 Kg (8 Pers.) 1 m/s', 3),
    (@model_id, 800, 10, 1.00, '800 Kg (10 Pers.) 1 m/s', 4),
    (@model_id, 1000, 13, 1.00, '1000 Kg (13 Pers.) 1 m/s', 5),
    (@model_id, 1125, 15, 1.00, '1125 Kg (15 Pers.) 1 m/s', 6),
    (@model_id, 1250, 16, 1.00, '1250 Kg (16 Pers.) 1 m/s', 7),
    (@model_id, 1600, 21, 1.00, '1600 Kg (21 Pers.) 1 m/s', 8)
ON DUPLICATE KEY UPDATE persons = VALUES(persons), speed_mps = VALUES(speed_mps),
    source_title = VALUES(source_title), sort_order = VALUES(sort_order), is_active = TRUE;

-- 320 Kg (4 Pers.) 1 m/s
SET @capacity_id = (SELECT capacity_id FROM elevator_capacities
    WHERE model_id = @model_id AND load_kg = 320 AND persons = 4);

INSERT INTO elevator_stop_prices (capacity_id, stops, travel_meters)
VALUES
    (@capacity_id, 2, 3),
    (@capacity_id, 3, 6),
    (@capacity_id, 4, 9),
    (@capacity_id, 5, 12),
    (@capacity_id, 6, 15),
    (@capacity_id, 7, 18),
    (@capacity_id, 8, 21),
    (@capacity_id, 9, 24),
    (@capacity_id, 10, 27),
    (@capacity_id, 11, 30),
    (@capacity_id, 12, 33),
    (@capacity_id, 13, 36),
    (@capacity_id, 14, 39),
    (@capacity_id, 15, 42)
ON DUPLICATE KEY UPDATE travel_meters = VALUES(travel_meters);

INSERT INTO elevator_standard_dimensions (capacity_id, pit_mm, overhead_mm)
VALUES (@capacity_id, 1200, 3700)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm);

INSERT INTO elevator_minimum_dimensions (capacity_id, pit_mm, overhead_mm, overhead_note)
VALUES (@capacity_id, 300, 2300, NULL)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm),
    overhead_note = VALUES(overhead_note);

-- 450 Kg (6 Pers.) 1 m/s
SET @capacity_id = (SELECT capacity_id FROM elevator_capacities
    WHERE model_id = @model_id AND load_kg = 450 AND persons = 6);

INSERT INTO elevator_stop_prices (capacity_id, stops, travel_meters)
VALUES
    (@capacity_id, 2, 3),
    (@capacity_id, 3, 6),
    (@capacity_id, 4, 9),
    (@capacity_id, 5, 12),
    (@capacity_id, 6, 15),
    (@capacity_id, 7, 18),
    (@capacity_id, 8, 21),
    (@capacity_id, 9, 24),
    (@capacity_id, 10, 27),
    (@capacity_id, 11, 30),
    (@capacity_id, 12, 33),
    (@capacity_id, 13, 36),
    (@capacity_id, 14, 39),
    (@capacity_id, 15, 42)
ON DUPLICATE KEY UPDATE travel_meters = VALUES(travel_meters);

INSERT INTO elevator_standard_dimensions (capacity_id, pit_mm, overhead_mm)
VALUES (@capacity_id, 1200, 3700)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm);

INSERT INTO elevator_minimum_dimensions (capacity_id, pit_mm, overhead_mm, overhead_note)
VALUES (@capacity_id, 300, 2300, NULL)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm),
    overhead_note = VALUES(overhead_note);

-- 630 Kg (8 Pers.) 1 m/s
SET @capacity_id = (SELECT capacity_id FROM elevator_capacities
    WHERE model_id = @model_id AND load_kg = 630 AND persons = 8);

INSERT INTO elevator_stop_prices (capacity_id, stops, travel_meters)
VALUES
    (@capacity_id, 2, 3),
    (@capacity_id, 3, 6),
    (@capacity_id, 4, 9),
    (@capacity_id, 5, 12),
    (@capacity_id, 6, 15),
    (@capacity_id, 7, 18),
    (@capacity_id, 8, 21),
    (@capacity_id, 9, 24),
    (@capacity_id, 10, 27),
    (@capacity_id, 11, 30),
    (@capacity_id, 12, 33),
    (@capacity_id, 13, 36),
    (@capacity_id, 14, 39),
    (@capacity_id, 15, 42)
ON DUPLICATE KEY UPDATE travel_meters = VALUES(travel_meters);

INSERT INTO elevator_standard_dimensions (capacity_id, pit_mm, overhead_mm)
VALUES (@capacity_id, 1200, 3700)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm);

INSERT INTO elevator_minimum_dimensions (capacity_id, pit_mm, overhead_mm, overhead_note)
VALUES (@capacity_id, 300, 2300, NULL)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm),
    overhead_note = VALUES(overhead_note);

-- 800 Kg (10 Pers.) 1 m/s
SET @capacity_id = (SELECT capacity_id FROM elevator_capacities
    WHERE model_id = @model_id AND load_kg = 800 AND persons = 10);

INSERT INTO elevator_stop_prices (capacity_id, stops, travel_meters)
VALUES
    (@capacity_id, 2, 3),
    (@capacity_id, 3, 6),
    (@capacity_id, 4, 9),
    (@capacity_id, 5, 12),
    (@capacity_id, 6, 15),
    (@capacity_id, 7, 18),
    (@capacity_id, 8, 21),
    (@capacity_id, 9, 24),
    (@capacity_id, 10, 27),
    (@capacity_id, 11, 30),
    (@capacity_id, 12, 33),
    (@capacity_id, 13, 36),
    (@capacity_id, 14, 39),
    (@capacity_id, 15, 42)
ON DUPLICATE KEY UPDATE travel_meters = VALUES(travel_meters);

INSERT INTO elevator_standard_dimensions (capacity_id, pit_mm, overhead_mm)
VALUES (@capacity_id, 1200, 3700)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm);

INSERT INTO elevator_minimum_dimensions (capacity_id, pit_mm, overhead_mm, overhead_note)
VALUES (@capacity_id, 300, 2300, NULL)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm),
    overhead_note = VALUES(overhead_note);

-- 1000 Kg (13 Pers.) 1 m/s
SET @capacity_id = (SELECT capacity_id FROM elevator_capacities
    WHERE model_id = @model_id AND load_kg = 1000 AND persons = 13);

INSERT INTO elevator_stop_prices (capacity_id, stops, travel_meters)
VALUES
    (@capacity_id, 2, 3),
    (@capacity_id, 3, 6),
    (@capacity_id, 4, 9),
    (@capacity_id, 5, 12),
    (@capacity_id, 6, 15),
    (@capacity_id, 7, 18),
    (@capacity_id, 8, 21),
    (@capacity_id, 9, 24),
    (@capacity_id, 10, 27),
    (@capacity_id, 11, 30),
    (@capacity_id, 12, 33),
    (@capacity_id, 13, 36),
    (@capacity_id, 14, 39),
    (@capacity_id, 15, 42)
ON DUPLICATE KEY UPDATE travel_meters = VALUES(travel_meters);

INSERT INTO elevator_standard_dimensions (capacity_id, pit_mm, overhead_mm)
VALUES (@capacity_id, 1200, 3700)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm);

INSERT INTO elevator_minimum_dimensions (capacity_id, pit_mm, overhead_mm, overhead_note)
VALUES (@capacity_id, 750, 2600, NULL)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm),
    overhead_note = VALUES(overhead_note);

-- 1125 Kg (15 Pers.) 1 m/s
SET @capacity_id = (SELECT capacity_id FROM elevator_capacities
    WHERE model_id = @model_id AND load_kg = 1125 AND persons = 15);

INSERT INTO elevator_stop_prices (capacity_id, stops, travel_meters)
VALUES
    (@capacity_id, 2, 3),
    (@capacity_id, 3, 6),
    (@capacity_id, 4, 9),
    (@capacity_id, 5, 12),
    (@capacity_id, 6, 15),
    (@capacity_id, 7, 18),
    (@capacity_id, 8, 21),
    (@capacity_id, 9, 24),
    (@capacity_id, 10, 27),
    (@capacity_id, 11, 30),
    (@capacity_id, 12, 33),
    (@capacity_id, 13, 36),
    (@capacity_id, 14, 39),
    (@capacity_id, 15, 42)
ON DUPLICATE KEY UPDATE travel_meters = VALUES(travel_meters);

INSERT INTO elevator_standard_dimensions (capacity_id, pit_mm, overhead_mm)
VALUES (@capacity_id, 1200, 3700)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm);

INSERT INTO elevator_minimum_dimensions (capacity_id, pit_mm, overhead_mm, overhead_note)
VALUES (@capacity_id, 750, 2600, NULL)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm),
    overhead_note = VALUES(overhead_note);

-- 1250 Kg (16 Pers.) 1 m/s
SET @capacity_id = (SELECT capacity_id FROM elevator_capacities
    WHERE model_id = @model_id AND load_kg = 1250 AND persons = 16);

INSERT INTO elevator_stop_prices (capacity_id, stops, travel_meters)
VALUES
    (@capacity_id, 2, 3),
    (@capacity_id, 3, 6),
    (@capacity_id, 4, 9),
    (@capacity_id, 5, 12),
    (@capacity_id, 6, 15),
    (@capacity_id, 7, 18),
    (@capacity_id, 8, 21),
    (@capacity_id, 9, 24),
    (@capacity_id, 10, 27),
    (@capacity_id, 11, 30),
    (@capacity_id, 12, 33),
    (@capacity_id, 13, 36),
    (@capacity_id, 14, 39),
    (@capacity_id, 15, 42)
ON DUPLICATE KEY UPDATE travel_meters = VALUES(travel_meters);

INSERT INTO elevator_standard_dimensions (capacity_id, pit_mm, overhead_mm)
VALUES (@capacity_id, 1200, 3700)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm);

INSERT INTO elevator_minimum_dimensions (capacity_id, pit_mm, overhead_mm, overhead_note)
VALUES (@capacity_id, 750, 2600, NULL)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm),
    overhead_note = VALUES(overhead_note);

-- 1600 Kg (21 Pers.) 1 m/s
SET @capacity_id = (SELECT capacity_id FROM elevator_capacities
    WHERE model_id = @model_id AND load_kg = 1600 AND persons = 21);

INSERT INTO elevator_stop_prices (capacity_id, stops, travel_meters)
VALUES
    (@capacity_id, 2, 3),
    (@capacity_id, 3, 6),
    (@capacity_id, 4, 9),
    (@capacity_id, 5, 12),
    (@capacity_id, 6, 15),
    (@capacity_id, 7, 18),
    (@capacity_id, 8, 21),
    (@capacity_id, 9, 24),
    (@capacity_id, 10, 27),
    (@capacity_id, 11, 30),
    (@capacity_id, 12, 33),
    (@capacity_id, 13, 36),
    (@capacity_id, 14, 39),
    (@capacity_id, 15, 42)
ON DUPLICATE KEY UPDATE travel_meters = VALUES(travel_meters);

INSERT INTO elevator_standard_dimensions (capacity_id, pit_mm, overhead_mm)
VALUES (@capacity_id, 1200, 3700)
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm);

INSERT INTO elevator_minimum_dimensions (capacity_id, pit_mm, overhead_mm, overhead_note)
VALUES (@capacity_id, 750, NULL, 'CONSULTAR')
ON DUPLICATE KEY UPDATE pit_mm = VALUES(pit_mm), overhead_mm = VALUES(overhead_mm),
    overhead_note = VALUES(overhead_note);
