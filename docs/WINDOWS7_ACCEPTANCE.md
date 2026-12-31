# Devitas POS — Windows 7 test deployment

## Release status
Test candidate only. Do not use for live sales until acceptance is signed off. Windows 7 is end-of-support; keep this terminal offline. Do not treat a successful modern Windows CI build as Windows 7 certification.

## Target machine checklist
- Confirm Windows 7 SP1, x86/x64 architecture, available disk space and administrator access.
- Install Microsoft .NET Framework 4.8 and its required Windows updates from trusted Microsoft media; restart if required. Windows 7 without SP1 is not supported.
- Use a clean test Windows account. Copy the entire extracted release folder, not just the EXE. The app is x86 and requires the bundled SQLite native and managed dependencies.
- Run SupermarketPOS.exe. Local database is created under %LOCALAPPDATA%\SupermarketPOS\pos.db for the current Windows account. Use the same Windows account for daily operation and backups.
- Never copy a live database while the application is running. Use the app backup feature and verify a restore on a separate test copy.

## Acceptance checklist (record pass/fail and evidence)
1. Launch, login, logout, restart and persistence.
2. Create categories, products, stock and staff assignments; verify role restrictions.
3. Cash sale, change, manual M-Pesa confirmation, receipt and shift close; reconcile totals.
4. Partial and full refunds, duplicate/excess refund rejection, stock and shift reconciliation.
5. Purchase, expense, stock adjustment and reports; compare totals to manual calculations.
6. Backup, restore to a disposable test database and verify sales and stock.
7. Check every screen at actual display resolution; test keyboard, mouse, barcode scanner and receipt printer if available.
8. Test interruption/restart with test data; run a full simulated trading day.
9. Record OS edition, service pack, architecture, .NET version, device models and issues. Do not use real customer data.

## Release gate
No live deployment until all critical tests pass on the actual Windows 7 machine, payment/refund limitations are resolved or explicitly accepted, screenshots are reviewed, and backup/restore is demonstrated. Preserve the previous working release and a verified backup before upgrades.
