# Phases 11–13 — Extended verification plan

Status: planned; no new test results claimed. Phase 15 physical supermarket PC UAT is last. Use disposable databases only.

## Phase 11 — Business combinations
Build deterministic fixtures with independent expected totals and stock balances. Cover:
- Cash, manually confirmed M-Pesa and split payments where implemented; exact cash, change, insufficient payment, duplicate submission.
- Discounts, tax, rounding, zero/invalid quantities, stale prices and insufficient stock.
- Full/partial refunds, prior shift refunds, repeated refunds, cancelled/held carts.
- Purchases, stock adjustments, category responsibility, stocktakes and approval, expiry and damage where implemented.
- Shift opening/closing, expenses, supplier balances, historical cost and profit reports.
- Role and permission outcomes for each supported role.
- Mark unimplemented features as GAP, never PASS. Record unsupported combinations explicitly.

For each case record ID, seed, inputs, expected/actual totals, stock movement, cash/M-Pesa reconciliation and result. Reconcile against independently calculated values, not the production calculation itself.

## Phase 12 — Stress and recovery
Proposed escalating tiers (not yet executed):
1. 100 products / 200 sales / 10 refunds (existing baseline).
2. 5,000 products / 5,000 sales, multiple shifts and refunds.
3. 50,000 products / 1,000,000 historical sales, subject to available CI resources.
4. 72-hour soak on a dedicated test machine; CI time limits may require separate execution.

Measure elapsed time, throughput, peak memory, database size, report latency and integrity. Establish baseline and agree performance limits before declaring pass. Check transaction atomicity and reconciliation after each tier.
Simulate process termination during disposable transactions, restart, interrupted backup, low disk space and unavailable printer. Never run destructive tests against live data. Hardware power-loss behavior requires a separate controlled test; process termination is not equivalent.

## Phase 13 — Windows compatibility
Matrix: Windows 7 SP1 x86/x64, Windows 8.1, Windows 10, Windows 11; future Windows versions only when released and available. Test the actual OS edition, build, architecture, .NET Framework 4.8 and SQLite native dependency. Modern hosted CI is not evidence for Windows 7.
For each environment: clean install, offline launch, setup, sale, refund, report, backup/restore, restart and upgrade with preserved data. Record PASS/FAIL/NOT TESTED and evidence. Windows 7 is unsupported by Microsoft; legacy compatibility is not a security endorsement.
Use a shared codebase and separate release packages only when required. No future OS compatibility guarantee.

## Release gates
Phase 10: package build and artifact verified.
Phase 11: critical workflows and reconciliation pass; gaps resolved or explicitly accepted.
Phase 12: agreed stress and recovery thresholds pass.
Phase 13: at least one target OS verified; document all untested systems.
Phase 14: release candidate, checksum, manuals and rollback procedure.
Phase 15: final physical supermarket PC UAT with printer, scanner, offline operation and owner sign-off.
Phase 16: controlled production deployment after applicable compliance review.
