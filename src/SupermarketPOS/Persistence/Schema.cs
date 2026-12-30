using System;

namespace SupermarketPOS.Persistence
{
    internal static class Schema
    {
        // Version 1. Monetary values are integer minor units (KES cents).
        // Quantities use integer thousandths of the product's base unit.
        internal const string V1 = @"
CREATE TABLE categories (
 id INTEGER PRIMARY KEY, name TEXT NOT NULL UNIQUE, active INTEGER NOT NULL DEFAULT 1 CHECK(active IN (0,1))
);
CREATE TABLE products (
 id INTEGER PRIMARY KEY, sku TEXT NOT NULL UNIQUE, barcode TEXT UNIQUE,
 name TEXT NOT NULL, category_id INTEGER REFERENCES categories(id),
 unit TEXT NOT NULL DEFAULT 'each', price_minor INTEGER NOT NULL CHECK(price_minor>=0),
 cost_minor INTEGER NOT NULL DEFAULT 0 CHECK(cost_minor>=0),
 active INTEGER NOT NULL DEFAULT 1 CHECK(active IN (0,1))
);
CREATE TABLE users (
 id INTEGER PRIMARY KEY, username TEXT NOT NULL UNIQUE, password_hash TEXT NOT NULL,
 role TEXT NOT NULL CHECK(role IN ('admin','cashier')), active INTEGER NOT NULL DEFAULT 1 CHECK(active IN (0,1))
);
CREATE TABLE suppliers (
 id INTEGER PRIMARY KEY, name TEXT NOT NULL, contact TEXT, active INTEGER NOT NULL DEFAULT 1 CHECK(active IN (0,1))
);
CREATE TABLE shifts (
 id INTEGER PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id),
 opened_utc TEXT NOT NULL, closed_utc TEXT, opening_minor INTEGER NOT NULL CHECK(opening_minor>=0)
);
CREATE TABLE purchases (
 id INTEGER PRIMARY KEY, supplier_id INTEGER NOT NULL REFERENCES suppliers(id),
 reference TEXT, created_utc TEXT NOT NULL, user_id INTEGER NOT NULL REFERENCES users(id)
);
CREATE TABLE purchase_lines (
 id INTEGER PRIMARY KEY, purchase_id INTEGER NOT NULL REFERENCES purchases(id),
 product_id INTEGER NOT NULL REFERENCES products(id), qty_milli INTEGER NOT NULL CHECK(qty_milli>0),
 unit_cost_minor INTEGER NOT NULL CHECK(unit_cost_minor>=0)
);
CREATE TABLE sales (
 id INTEGER PRIMARY KEY, receipt_no TEXT NOT NULL UNIQUE, shift_id INTEGER NOT NULL REFERENCES shifts(id),
 user_id INTEGER NOT NULL REFERENCES users(id), created_utc TEXT NOT NULL,
 total_minor INTEGER NOT NULL CHECK(total_minor>=0)
);
CREATE TABLE sale_lines (
 id INTEGER PRIMARY KEY, sale_id INTEGER NOT NULL REFERENCES sales(id),
 product_id INTEGER NOT NULL REFERENCES products(id), product_name TEXT NOT NULL,
 qty_milli INTEGER NOT NULL CHECK(qty_milli>0), unit_price_minor INTEGER NOT NULL CHECK(unit_price_minor>=0),
 line_total_minor INTEGER NOT NULL CHECK(line_total_minor>=0)
);
CREATE TABLE payments (
 id INTEGER PRIMARY KEY, sale_id INTEGER NOT NULL REFERENCES sales(id),
 method TEXT NOT NULL CHECK(method IN ('cash','mpesa','card')),
 amount_minor INTEGER NOT NULL CHECK(amount_minor>0), reference TEXT
);
CREATE TABLE returns (
 id INTEGER PRIMARY KEY, sale_id INTEGER NOT NULL REFERENCES sales(id),
 user_id INTEGER NOT NULL REFERENCES users(id), created_utc TEXT NOT NULL,
 reason TEXT NOT NULL, total_minor INTEGER NOT NULL CHECK(total_minor>=0)
);
CREATE TABLE return_lines (
 id INTEGER PRIMARY KEY, return_id INTEGER NOT NULL REFERENCES returns(id),
 sale_line_id INTEGER NOT NULL REFERENCES sale_lines(id), qty_milli INTEGER NOT NULL CHECK(qty_milli>0),
 amount_minor INTEGER NOT NULL CHECK(amount_minor>=0)
);
CREATE TABLE stock_movements (
 id INTEGER PRIMARY KEY, product_id INTEGER NOT NULL REFERENCES products(id),
 qty_milli INTEGER NOT NULL CHECK(qty_milli<>0),
 kind TEXT NOT NULL CHECK(kind IN ('opening','purchase','sale','return','adjustment')),
 reference_id INTEGER, user_id INTEGER NOT NULL REFERENCES users(id), created_utc TEXT NOT NULL
);
CREATE TABLE audit_log (
 id INTEGER PRIMARY KEY, user_id INTEGER REFERENCES users(id), action TEXT NOT NULL,
 entity TEXT NOT NULL, entity_id INTEGER, created_utc TEXT NOT NULL, details TEXT
);
CREATE TABLE settings (key TEXT PRIMARY KEY, value TEXT NOT NULL);
CREATE INDEX ix_stock_product ON stock_movements(product_id,id);
CREATE INDEX ix_sales_created ON sales(created_utc);
CREATE INDEX ix_sale_lines_sale ON sale_lines(sale_id);
CREATE INDEX ix_payments_sale ON payments(sale_id);
CREATE INDEX ix_audit_created ON audit_log(created_utc);
";
    }
}
