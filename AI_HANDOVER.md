# WilKTech — Supermarket POS handover

## How to continue (read first)
1. Read this file, README.md, and the current source before editing. Inspect main branch and latest GitHub Actions run; do not assume previous work passed.
2. Work in small, traceable commits. Record each change, commit SHA, tests, failures and next action here. Never mark a feature complete without verification.
3. Preserve the existing RovaPOS-based WPF foundation and bespoke business logic. Avoid replacing the app with a new template.
4. Build and run the Windows database smoke test in .github/workflows/build.yml. Fix failures before expanding scope. Do not claim physical Windows 7 compatibility without testing on that OS.
5. Keep secrets, real customer data and production databases out of Git.

## Product requirements
- Devitas Supermarket POS, developed by WilKTech. Offline, one terminal, multiple role-based users; KES cash and manually confirmed M-Pesa.
- Windows desktop, C# WPF, .NET Framework 4.8, x86 SQLite. Windows 7/8.1/10/11 are compatibility targets, not all verified.
- Navy blue, red and white branding. Category stock ownership by responsible staff. Show actual screenshots of every screen for review before deployment.
- Deliver a Windows ZIP, not APK. Physical supermarket UAT is required before production.

## Current implementation
- Catalog, inventory movements, checkout, receipts, shifts, full refunds, purchase invoices, expenses, category ownership, reports, backup and offline restore.
- Schema version 6; shared PosDatabase.CurrentSchemaVersion. Do not change migrations already released; add a new migration for schema changes.
- Key paths: src/SupermarketPOS/Persistence/ (services, schema, simulations); src/SupermarketPOS/ (WPF screens); scripts/package-windows.ps1.
- DatabaseChecks.cs and CategoryShiftSimulation.cs run via --database-smoke-test. Windows CI builds and runs smoke tests.
- Baseline: commit 781e510, Windows workflow 52866903589 succeeded. Earlier failure was backup test expecting schema 4 instead of 5; corrected.

## Remaining work (priority order)
1. Partial refunds: engine, selection UI and smoke tests implemented; verify CI and manual UI. Single-payment sales only. Check rounding, zero-value lines, over-refunds and sellable-stock policy before release.
2. Mixed cash/M-Pesa payments and refund allocation; update shift reconciliation and receipt UI.
3. Weighted products, batch/expiry, stocktake approvals and supplier credit balances.
4. Granular permissions and historical profitability using cost snapshots.
5. Finish visual integration; capture real screenshots of every screen, stress/compatibility tests, release ZIP and physical UAT.

## Safety / accounting invariants
Use integer minor currency units and milliunits for stock. Never silently modify historical sales. Refunds must not exceed original quantities or paid amounts. Require admin authorization, reason and unique confirmed M-Pesa refund reference. All financial and stock changes must commit atomically. Preserve audit trail. Never restore a live database.

## Continuation log
- 2026-12-31: Baseline CI success verified for 781e510. Handover created; next task partial refunds.

- 2026-12-31: Partial refund engine 149c65f; remaining-line lookup 2a59410; UI d23a655; simulation 0ca03a4. Refunds allocate net sale total proportionally across lines and cumulative returned quantities; all stock and accounting writes are transactional. Mixed-payment refunds not supported. CI pending. Next: verify this build, then mixed cash/M-Pesa payments and refund reconciliation. Do not deploy before UI and accounting UAT.

- 2026-12-31: Windows 7 SP1 confirmed as target by user (actual service pack still to verify). Added docs/WINDOWS7_ACCEPTANCE.md (0361023) and bundled guide in candidate ZIP (aa52bb1). CI run 52868425528 for d74de2a was in progress at review; newer commit run not yet visible. No Windows 7 hardware test performed. Next: verify CI, complete mixed payment/refund reconciliation and remaining critical release gates, produce test ZIP.

- 2026-12-31: Split cash/M-Pesa checkout, proportional cumulative refund allocation, shift totals and receipt history/printing implemented (schema 6 migration). Mixed regression simulation added. Branded navigation and cashier emphasis updated. Latest code 5829627. CI queued at review; run 52869617965 failed before runner assignment (no steps or logs available); subsequent runs queued. No Windows 7 execution or screenshots verified. Next: verify CI, test split refunds and real UI, capture screenshots, package and physical UAT. Remaining features and release gates above are not certified complete.
