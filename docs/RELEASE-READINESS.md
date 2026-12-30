# Release readiness

## Delivery format
This is a Windows desktop WPF application, not Android. Deliver a complete Windows ZIP, not an APK or a standalone EXE. Extract the entire archive on the target PC. .NET Framework 4.8 and a compatible Windows installation are required. The release candidate is not yet approved for live trading.

## Template
RovaPOS (MIT) is the visual reference. Preserve the license in docs/licenses. The existing application uses its blue navigation direction with our own WPF screens and SQLite services. Reuse the layout consistently; do not import upstream business logic or its database. The template does not supply missing business features automatically.

## Gates before physical UAT
- Build and smoke tests pass on the exact release commit.
- Extended 5,000-sale simulation passes; category and cross-shift receiving/refund checks pass.
- ZIP contains executable, config, managed dependencies and native SQLite; checksum recorded. Extract and launch from a clean test directory.
- Review feature gaps against the master specification. Do not mark unimplemented features as passed.
- Test each available Windows version independently. Record OS build, architecture, .NET version, results and evidence. Untested versions remain unverified.
- Run larger catalogue/history and recovery tests on disposable data; a sequential load test alone does not certify performance or power-loss recovery.

## Known limitations to resolve or explicitly accept
- Current roles are admin and cashier; additional roles and granular permissions are not established.
- Receiving screen currently handles one product per delivery, with a unique supplier reference; no supplier credit ledger or multi-line invoice workflow.
- Refund service currently supports full-sale refunds only, not partial refunds.
- Split payments, weighted checkout, expiry/batch tracking, expenses, stocktake approvals and historical profit reporting require verification or implementation.
- M-Pesa confirmation is manual. Confirm applicable KRA eTIMS obligations separately.
- Windows 7, 8.1, 10 and 11 compatibility and physical peripherals are not certified by a modern CI build.

## Transfer and final acceptance
Download the successful workflow's SupermarketPOS-Release-Candidate artifact, extract the inner ZIP, and copy it to USB. Keep a copy of the checksum and commit ID. On the supermarket PC use a test Windows account and disposable data. Test startup offline, scanner, printer, cash, M-Pesa, refund, shift close, backup and restore. Do not use real trading data until owner acceptance and compliance review.
