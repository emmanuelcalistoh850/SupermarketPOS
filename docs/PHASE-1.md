# Phase 1 — Foundation

## Scope
Single-cashier, offline supermarket POS for Windows 7 SP1 with .NET Framework 4.8. KES is the initial currency. No internet is required at runtime. Multi-counter support is a future extension.

## Architecture
WPF desktop UI -> application services -> domain rules -> SQLite persistence.
Keep business rules outside UI. Use integer minor units for money, and explicit quantities and rounding rules. Sales, payments and stock movements must commit atomically. Completed sales are immutable; corrections use linked returns or reversals. Keep an audit trail. Never commit live databases or credentials.

## Delivery sequence
1. Foundation: WPF shell, source layout, Windows CI build, artifact verification.
2. Persistence: SQLite schema, migrations, repositories, backup and restore.
3. Master data: users and roles, products, categories, units, barcodes, suppliers.
4. Inventory: opening stock, purchases, adjustments, movement ledger.
5. Checkout: cart, pricing, discounts, cash, manual M-Pesa, card and mixed payments, receipts.
6. Operations: shifts, returns, reports, audit and settings.
7. Verification: automated tests, offline acceptance, recovery tests and Windows 7 SP1 deployment checks.

## Phase 1 acceptance
- Source builds in Windows CI and produces a downloadable application artifact.
- Shell launches on a machine with .NET Framework 4.8.
- Windows 7 SP1 compatibility must be tested on actual target hardware or a suitable VM before deployment.
- No sales or stock functionality is implemented yet.

## Constraints
Do not require cloud services for checkout. eTIMS integration is a separate future workstream. The original template is a reference candidate only; no third-party template code has been imported. Windows 7 is unsupported by Microsoft; isolate the machine and plan a supported OS migration.
