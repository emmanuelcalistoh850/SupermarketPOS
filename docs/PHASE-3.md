# Phase 3 — Catalog and inventory

## Implemented
- RovaPOS-inspired blue navigation and modular management windows.
- Product catalog add/edit, search, SKU/barcode, prices and active flag.
- Stock balance calculated from movement ledger; low-stock filter with user-entered threshold.
- Recent movement history (latest 500, UTC).
- Transactional administrator-only stock adjustment service with audit entry and negative-stock prevention.
- CI smoke checks catalog persistence, stock adjustments, rejection of negative stock and movement history.

## Remaining
- Authentication and administrator session; do not expose stock writes without it.
- Stock adjustment UI and stock-in/purchase workflow.
- Persistent per-product low-stock thresholds.
- Cashier checkout, payment, receipt and atomic stock deduction.
- Windows 7 SP1 hardware validation and end-to-end operator testing.

The current inventory screen is read-only. Stock service is not exposed in the UI. No production sales.
