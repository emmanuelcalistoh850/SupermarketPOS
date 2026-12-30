# Phase 2 — Database foundation

## Implemented
- SQLite via Microsoft.Data.Sqlite 8.0.22, x86 build.
- Local database: %LOCALAPPDATA%\\SupermarketPOS\\pos.db.
- Transactional schema version 1 initialization; foreign keys enabled per connection.
- Catalog, users, suppliers, shifts, purchases, sales, payments, returns, stock movements, audit and settings tables.
- Money in integer minor units; quantities in thousandths.
- Online backup refuses to overwrite existing files.
- Offline restore stages a validated SQLite backup, preserves the previous database on replacement, and refuses existing sidecars. Caller must stop all POS instances and ensure exclusive access. Not exposed in the UI.
- CI smoke checks initialization, integrity, foreign keys, rollback, backup integrity, overwrite protection, restore and catalog persistence.

## Verification
- Windows CI result must be checked for the latest commit.
- Windows 7 SP1 with .NET Framework 4.8 hardware testing remains outstanding.
- Restore is an offline maintenance primitive, not an operator-ready recovery workflow.
- Checkout, authentication, stock reconciliation and sale immutability are not implemented. Do not use for real sales.
- Keep database files and backups outside Git.
