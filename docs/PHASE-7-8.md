# Phases 7–8: inventory reporting and reliability

## Category stock
Administrator: Reports → Yes (category inventory report).
Create categories, then assign products to categories in Products. Select a category and an active staff account to assign responsibility. One owner per category; one person may own several categories. Unassigned is supported. Responsibility is a reporting label, not an access-control boundary. Cashier access is unchanged.

The report shows active product counts, out-of-stock counts (balance <= 0), low-stock counts (0 < balance <= threshold), current cost and retail valuation in KES. View products opens individual balances with units. The threshold is a common numeric threshold, not a per-product reorder point. Values use current catalog prices, not historical cost or realized profit. Uncategorized products are shown separately. Stock quantities are not summed across unlike units.

## Backup and recovery
Administrator: Backup → Create backup. Select a new file on a separate drive. Back up daily and before upgrades; keep a second copy and periodically test recovery on a separate machine. Backups contain account and transaction data; restrict access.

Restore is an offline maintenance operation, not a live UI action. Stop all POS processes first. OfflineRestore validates integrity, foreign keys and schema version, stages a copy, and retains the previous database when replacing it. Do not delete SQLite journal/WAL files to force a restore. A supported maintenance launcher and an end-to-end Windows recovery rehearsal remain deployment work.

## Verification
GitHub Actions builds the Windows .NET Framework 4.8 x86 application and runs database smoke checks. Checks cover schema migration, category assignment authorization, stock, checkout, refunds, backup and restore. A successful CI run is not a substitute for a Windows 7 SP1 machine and printer test. Review the latest workflow run before declaring the phase accepted.
