CREATE TABLE IF NOT EXISTS product_categories (
    category_id BIGINT NOT NULL AUTO_INCREMENT,
    name VARCHAR(120) NOT NULL,
    slug VARCHAR(140) NOT NULL,
    description TEXT NULL,
    sort_order INT NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (category_id),
    UNIQUE KEY uq_product_categories_slug (slug),
    KEY ix_product_categories_active_sort (is_active, sort_order)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS products (
    product_id BIGINT NOT NULL AUTO_INCREMENT,
    category_id BIGINT NOT NULL,
    sku VARCHAR(64) NOT NULL,
    name VARCHAR(180) NOT NULL,
    description TEXT NULL,
    unit VARCHAR(32) NOT NULL,
    unit_price DECIMAL(12,2) NOT NULL,
    currency CHAR(3) NOT NULL DEFAULT 'MXN',
    elevator_model_id BIGINT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (product_id),
    UNIQUE KEY uq_products_sku (sku),
    KEY ix_products_category_active_name (category_id, is_active, name),
    CONSTRAINT fk_products_category FOREIGN KEY (category_id)
        REFERENCES product_categories (category_id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS product_images (
    image_id BIGINT NOT NULL AUTO_INCREMENT,
    product_id BIGINT NOT NULL,
    storage_key VARCHAR(500) NOT NULL,
    alt_text VARCHAR(250) NOT NULL DEFAULT '',
    sort_order INT NOT NULL DEFAULT 0,
    is_primary BOOLEAN NOT NULL DEFAULT FALSE,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PRIMARY KEY (image_id),
    KEY ix_product_images_product_sort (product_id, sort_order),
    CONSTRAINT fk_product_images_product FOREIGN KEY (product_id)
        REFERENCES products (product_id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS quotes (
    quote_id BIGINT NOT NULL AUTO_INCREMENT,
    quote_number VARCHAR(40) NOT NULL,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PRIMARY KEY (quote_id),
    UNIQUE KEY uq_quotes_number (quote_number)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS quote_versions (
    quote_id BIGINT NOT NULL,
    version_number INT NOT NULL,
    status VARCHAR(20) NOT NULL,
    customer_name VARCHAR(180) NOT NULL,
    customer_email VARCHAR(254) NULL,
    customer_phone VARCHAR(40) NULL,
    customer_address VARCHAR(500) NULL,
    currency CHAR(3) NOT NULL DEFAULT 'MXN',
    valid_until DATE NULL,
    notes TEXT NULL,
    subtotal DECIMAL(14,2) NOT NULL,
    tax_amount DECIMAL(14,2) NOT NULL,
    total DECIMAL(14,2) NOT NULL,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    sent_at DATETIME(6) NULL,
    PRIMARY KEY (quote_id, version_number),
    CONSTRAINT fk_quote_versions_quote FOREIGN KEY (quote_id)
        REFERENCES quotes (quote_id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS quote_items (
    item_id BIGINT NOT NULL AUTO_INCREMENT,
    quote_id BIGINT NOT NULL,
    version_number INT NOT NULL,
    product_id BIGINT NULL,
    sku VARCHAR(64) NULL,
    product_name VARCHAR(180) NOT NULL,
    description TEXT NULL,
    quantity DECIMAL(12,3) NOT NULL,
    unit_price DECIMAL(12,2) NOT NULL,
    tax_rate DECIMAL(5,2) NOT NULL,
    subtotal DECIMAL(14,2) NOT NULL,
    tax_amount DECIMAL(14,2) NOT NULL,
    total DECIMAL(14,2) NOT NULL,
    elevator_capacity_id BIGINT NULL,
    elevator_stop_price_id BIGINT NULL,
    elevator_persons SMALLINT NULL,
    elevator_load_kg INT NULL,
    elevator_stops SMALLINT NULL,
    elevator_travel_meters SMALLINT NULL,
    elevator_pit_mm INT NULL,
    elevator_overhead_mm INT NULL,
    PRIMARY KEY (item_id),
    KEY ix_quote_items_version (quote_id, version_number),
    KEY ix_quote_items_product (product_id),
    CONSTRAINT fk_quote_items_version FOREIGN KEY (quote_id, version_number)
        REFERENCES quote_versions (quote_id, version_number) ON DELETE CASCADE,
    CONSTRAINT fk_quote_items_product FOREIGN KEY (product_id)
        REFERENCES products (product_id) ON DELETE SET NULL,
    CONSTRAINT ck_quote_items_quantity CHECK (quantity > 0),
    CONSTRAINT ck_quote_items_price CHECK (unit_price >= 0),
    CONSTRAINT ck_quote_items_tax_rate CHECK (tax_rate >= 0 AND tax_rate <= 100)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS quote_status_history (
    history_id BIGINT NOT NULL AUTO_INCREMENT,
    quote_id BIGINT NOT NULL,
    version_number INT NOT NULL,
    from_status VARCHAR(20) NULL,
    to_status VARCHAR(20) NOT NULL,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    note VARCHAR(500) NULL,
    PRIMARY KEY (history_id),
    KEY ix_quote_status_history_version (quote_id, version_number, history_id),
    CONSTRAINT fk_quote_status_history_version FOREIGN KEY (quote_id, version_number)
        REFERENCES quote_versions (quote_id, version_number) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ---------------------------------------------------------------
-- Elevator configuration catalog (price list TR.220.27.04, Symbio).
-- The capacity (load in kg + persons) is the key that groups both
-- the stops/meters price rows and the pit/overhead (foso/huida) tables.
-- ---------------------------------------------------------------

CREATE TABLE IF NOT EXISTS elevator_models (
    model_id BIGINT NOT NULL AUTO_INCREMENT,
    code VARCHAR(40) NOT NULL,
    name VARCHAR(120) NOT NULL,
    price_list_reference VARCHAR(60) NULL,
    product_id BIGINT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (model_id),
    UNIQUE KEY uq_elevator_models_code (code),
    KEY ix_elevator_models_product (product_id),
    CONSTRAINT fk_elevator_models_product FOREIGN KEY (product_id)
        REFERENCES products (product_id) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS elevator_capacities (
    capacity_id BIGINT NOT NULL AUTO_INCREMENT,
    model_id BIGINT NOT NULL,
    load_kg INT NOT NULL,
    persons SMALLINT NOT NULL,
    speed_mps DECIMAL(4,2) NOT NULL DEFAULT 1.00,
    source_title VARCHAR(60) NOT NULL,
    sort_order INT NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (capacity_id),
    UNIQUE KEY uq_elevator_capacities_model_load_persons (model_id, load_kg, persons),
    CONSTRAINT fk_elevator_capacities_model FOREIGN KEY (model_id)
        REFERENCES elevator_models (model_id) ON DELETE CASCADE,
    CONSTRAINT ck_elevator_capacities_load CHECK (load_kg > 0),
    CONSTRAINT ck_elevator_capacities_persons CHECK (persons > 0),
    CONSTRAINT ck_elevator_capacities_speed CHECK (speed_mps > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS elevator_stop_prices (
    stop_price_id BIGINT NOT NULL AUTO_INCREMENT,
    capacity_id BIGINT NOT NULL,
    stops SMALLINT NOT NULL,
    travel_meters SMALLINT NOT NULL,
    price_amount DECIMAL(12,2) NULL,
    currency CHAR(3) NOT NULL DEFAULT 'MXN',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (stop_price_id),
    UNIQUE KEY uq_elevator_stop_prices_capacity_stops (capacity_id, stops),
    CONSTRAINT fk_elevator_stop_prices_capacity FOREIGN KEY (capacity_id)
        REFERENCES elevator_capacities (capacity_id) ON DELETE CASCADE,
    CONSTRAINT ck_elevator_stop_prices_stops CHECK (stops BETWEEN 2 AND 15),
    CONSTRAINT ck_elevator_stop_prices_meters CHECK (travel_meters > 0),
    CONSTRAINT ck_elevator_stop_prices_amount CHECK (price_amount IS NULL OR price_amount >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS elevator_standard_dimensions (
    capacity_id BIGINT NOT NULL,
    pit_mm INT NOT NULL,
    overhead_mm INT NOT NULL,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (capacity_id),
    CONSTRAINT fk_elevator_standard_dimensions_capacity FOREIGN KEY (capacity_id)
        REFERENCES elevator_capacities (capacity_id) ON DELETE CASCADE,
    CONSTRAINT ck_elevator_standard_dimensions_pit CHECK (pit_mm > 0),
    CONSTRAINT ck_elevator_standard_dimensions_overhead CHECK (overhead_mm > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS elevator_minimum_dimensions (
    capacity_id BIGINT NOT NULL,
    pit_mm INT NOT NULL,
    overhead_mm INT NULL,
    overhead_note VARCHAR(60) NULL,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (capacity_id),
    CONSTRAINT fk_elevator_minimum_dimensions_capacity FOREIGN KEY (capacity_id)
        REFERENCES elevator_capacities (capacity_id) ON DELETE CASCADE,
    CONSTRAINT ck_elevator_minimum_dimensions_pit CHECK (pit_mm > 0),
    CONSTRAINT ck_elevator_minimum_dimensions_overhead CHECK (overhead_mm IS NULL OR overhead_mm > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ---------------------------------------------------------------
-- Cross references resolved after every table exists (products and
-- quote_items are created before the elevator configuration tables).
-- ---------------------------------------------------------------

ALTER TABLE products
    ADD CONSTRAINT fk_products_elevator_model FOREIGN KEY (elevator_model_id)
        REFERENCES elevator_models (model_id) ON DELETE SET NULL;

ALTER TABLE quote_items
    ADD CONSTRAINT fk_quote_items_elevator_capacity FOREIGN KEY (elevator_capacity_id)
        REFERENCES elevator_capacities (capacity_id) ON DELETE SET NULL,
    ADD CONSTRAINT fk_quote_items_elevator_stop_price FOREIGN KEY (elevator_stop_price_id)
        REFERENCES elevator_stop_prices (stop_price_id) ON DELETE SET NULL;
