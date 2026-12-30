# Phase 10 — Packaging and deployment preparation

## Status: in progress

Phase 9 automated build and database smoke tests passed in workflow 52859628528. Physical acceptance is outstanding. This is a release-candidate preparation phase, not approval for live trading.

## Release target
- Windows 7 SP1 or later, .NET Framework 4.8, x86 application.
- WPF / C# / SQLite; core operations offline.
- Single terminal, individual accounts, KES, cash and manually confirmed M-Pesa.
- No cloud service required.

## Packaging
Build src/SupermarketPOS/SupermarketPOS.csproj in Release on a Windows build runner with the .NET Framework 4.8 targeting pack and NuGet restore. Package the entire output directory, including native SQLite dependencies, not just the EXE.

From Windows PowerShell, run:
```powershell
.\scripts\package-windows.ps1 -BuildDirectory .\src\SupermarketPOS\bin\Release\net48 -OutputZip .\SupermarketPOS-release-candidate.zip
```
Confirm the actual output directory first. The script refuses overwrite and checks the expected x86 SQLite runtime. Record the SHA-256 printed by the script. This script has not yet been executed in CI; verify package contents and test on a clean target machine before release.

## Installation checklist
1. Confirm Windows edition, SP1, .NET 4.8 and available disk space. Windows 7 is unsupported; use a supported OS if hardware permits.
2. Back up any existing data before replacing software. Extract the complete package into a dedicated folder.
3. Start SupermarketPOS.exe as the intended Windows user. Create the initial administrator and individual accounts. Do not use test credentials.
4. Configure business details, products, categories and opening stock. Verify prices and tax configuration with the owner.
5. Test a cash sale, manual M-Pesa record, receipt, refund, shift close and report using test data.
6. Test scanner, printer, cash drawer if present, display scaling, offline startup and restart.
7. Create and verify a backup on separate storage; rehearse restoration on a separate test copy. Never overwrite live data during a rehearsal.
8. Obtain owner sign-off and confirm applicable KRA eTIMS requirements before live sales.

## Data and recovery
The application stores pos.db under the current Windows user's LocalApplicationData\\SupermarketPOS folder. Use the same Windows account for routine operation. Close the POS before maintenance. Use the application's backup/restore facilities; retain a separate copy off the computer. Restore mode is launched with --restore-backup. Keep the pre-restore database copy and verify totals after recovery.

## Acceptance gates
- [ ] Release package built and its contents verified.
- [ ] Clean target Windows installation and offline startup.
- [ ] Real printer/scanner and cash drawer verified where applicable.
- [ ] Backup and restore verified on separate storage.
- [ ] Interruption and recovery tested on disposable data.
- [ ] Business owner validates reports and cash reconciliation.
- [ ] Compliance assessment completed.
- [ ] Owner approves controlled pilot.

## Scope notes
The master specification is a target, not proof every feature is implemented. Verify configurable permissions, split payments, weighted goods, batch/expiry handling, supplier balances, stocktake approvals, historical costing and receipt hardware against the actual application before sign-off. Record gaps and defer or implement them explicitly. Do not claim eTIMS compliance from an ordinary printed receipt.
