# Phase 4–5 integration (development)
RovaPOS shop workspace and blue navigation are selectively adapted; MIT attribution remains in docs/licenses. No upstream database or payment logic imported.

## Implemented
- Local first-admin setup, password login, cashier creation under Settings, role-gated catalog and inventory.
- Administrator stock adjustments with reason and ledger audit.
- Cashier product search, barcode/SKU lookup, whole-unit cart and quantity controls.
- Open shift, cash tender/change, manually verified M-Pesa reference, duplicate reference rejection.
- Atomic sale, payment, sale lines and stock deduction; itemized receipt preview and print dialog (cash tender/change or M-Pesa reference).
- Exact barcode/SKU entry on Enter; unknown codes do not silently select another product. Search results can be explicitly selected.
- Smoke tests for login, cash and M-Pesa, insufficient cash and duplicate reference.

## Not complete
- Shift closing and reconciliation, receipt reprint and itemized receipt, configurable merchant Paybill/Till details, cashier account lifecycle.
- Purchase/receiving workflow and opening stock workflow beyond admin adjustment.
- Phase 5 still requires discounts, tax calculation, hold/resume, persistent receipt history/reprint, receipt numbering and configurable branding, payment reconciliation and duplicate submission/crash tests. Cash tender/change is currently displayed on the immediate receipt, not persisted for reprint.
- Returns, reporting and audit/settings screens; these require further implementation.
- Automated M-Pesa verification requires connectivity and an authorized integration; offline confirmation is manual from merchant's trusted channel.
- Windows 7 SP1/.NET 4.8 target hardware and printer acceptance tests outstanding.
- Card and mixed payments excluded from current scope. No production deployment until acceptance tests pass.
