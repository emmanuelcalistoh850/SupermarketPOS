# Phase 2 — Database foundation

## Implemented
- SQLite via Microsoft.Data.Sqlite 8.0.22.
- Local database: %LOCALAPPDATA%\SupermarketPOS\pos.db.
- Transactional schema version 1 initialization; foreign keys enabled per connection.
- Tables for catalog, users, suppliers, shifts, purchases, sales, payments, returns, stock movements, audit and settings.
- Money stored in integer minor units; quantities in thousandths.
- Backup API uses SQLite online backup and refuses to overwrite an existing file.
- Isolated CI smoke test initializes twice, checks integrity and creates a backup.

## Remaining
- Verify Windows CI build and smoke test, then test on Windows 7 SP1 with .NET Framework 4.8.
- Implement repositories and application services with parameterized SQL.
- Implement safe restore with validation and exclusive access.
- Add tests for transaction rollback, foreign keys, backup integrity and business rules.
- Enforce completed-sale immutability and stock/payment reconciliation in application services.
- No production checkout or authentication is implemented yet.

Do not use the current shell for real sales. Keep database files and backups outside Git.
