# Phase 9 — Quality assurance

## Automated checks
The Windows build workflow restores and compiles the x86 .NET Framework 4.8 WPF app and runs --database-smoke-test on an isolated temporary database. It does not touch the live POS database. A nonzero exit code fails the workflow.

Coverage: schema initialization and repeat initialization; foreign keys and rollback; catalog create/search/update; stock adjustments and movement history; cashier login; category responsibility and admin authorization; cash and manually confirmed M-Pesa sales; duplicate reference rejection; held carts; receipt history; shift totals and variance; closed-shift rejection; refund and duplicate refund rejection; backup, restore and overwrite protection. Negative checks cover empty carts, invalid rates, unconfirmed/missing M-Pesa references, stale prices, insufficient stock, duplicate shifts, invalid backup and no mutation after rejection.

## Manual acceptance — required on target Windows 7 SP1 machine
Use a disposable test database and test accounts, not live business data. Record build commit, OS, architecture, .NET version, tester, date and pass/fail with evidence for each item.

- [ ] Install .NET Framework 4.8 and required runtime dependencies; launch x86 app on the target machine.
- [ ] First-run administrator setup, valid/invalid login, cashier permissions and logout.
- [ ] Create categories and employees; assign/reassign category responsibility; verify category stock and valuation.
- [ ] Create products, search by SKU/barcode, edit prices, receive supplier stock and inspect movements.
- [ ] Open shift; sell cash with change; confirm receipt, stock deduction and shift totals.
- [ ] Record confirmed M-Pesa payment; reject missing confirmation and duplicate reference.
- [ ] Reject insufficient stock, insufficient cash and stale prices without partial changes.
- [ ] Hold/resume cart; restart app and verify persisted data.
- [ ] Print and reprint receipt using the actual printer; verify layout and amounts.
- [ ] Refund with authorized operator; verify stock, receipt history and shift reconciliation; reject duplicate refund.
- [ ] Close shift with counted cash and verify variance; reject sales on closed shift.
- [ ] Create backup; restore offline into a test installation; verify products, sales and stock. Retain original backup.
- [ ] Test restart after unexpected power loss using disposable data; verify database integrity and last committed transaction.
- [ ] Verify screen scaling, keyboard/barcode scanner, performance and offline operation with network disconnected.

## Release gate
A green CI build is not proof of Windows 7 compatibility, printer operation, or full UI acceptance. Record defects, fix and rerun relevant checks. Do not deploy to live trading until the manual checklist passes and a backup/restore drill succeeds. Phase 10 covers packaging and deployment.
