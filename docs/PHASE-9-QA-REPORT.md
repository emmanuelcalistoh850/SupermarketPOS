# Phase 9 — QA and stress-test report

## Status
Automated CI passed for commit 26b48ff377fd43e26c1b0f1153ea398116344650. Physical acceptance remains open.
Workflow: https://github.com/emmanuelcalistoh850/SupermarketPOS/actions/runs/52859628528

## Previous run
Run 52859090334: compilation succeeded (0 errors, 0 warnings); smoke test failed in RefundDaySimulation because the second shift opening float was below the prior-shift cash refund. Corrected fixture in 745e65775ac02d200ebfed4d2ef8246ddcfa504a. This is not a confirmed production defect.

## Automated coverage
- First setup, login, unregistered and incorrect credentials; cashier restrictions.
- Catalog validation, stock adjustment, category assignment and inventory reporting.
- 24 deterministic cash/M-Pesa, quantity, discount and tax combinations.
- Invalid checkout, insufficient stock/cash, duplicate payment, stale price and held cart.
- Four refund combinations: cash/M-Pesa, same/prior shift; duplicate refund and reconciliation.
- New load day: 100 products, 200 sales, 10 refunds; stock, totals, reconciliation, integrity, foreign keys, backup and restore.
- Database initialization, rollback, invalid backup, backup overwrite protection.

## Acceptance limitations
Tests use disposable databases on a Windows CI runner, not the target Windows 7 computer. Automated load simulation is sequential, not a hardware benchmark. Printer, scanner, power loss, disk full, real M-Pesa, physical recovery, usability and target-machine acceptance remain outstanding. No claim of complete phase coverage or production readiness until verified.
