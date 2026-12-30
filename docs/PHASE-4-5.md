# Phase 4–5 integration (development)
RovaPOS shop workspace and blue navigation are selectively adapted; MIT attribution remains in docs/licenses. No upstream database or payment logic imported.

## Implemented
- Local first-admin setup, password login, cashier creation under Settings, role-gated catalog and inventory.
- Administrator stock adjustments with reason and ledger audit.
- Cashier product search, barcode/SKU lookup, whole-unit cart and quantity controls.
- Open shift, cash tender/change, manually verified M-Pesa reference, duplicate reference rejection.
- Atomic sale, payment, sale lines and stock deduction; receipt preview and print dialog.
- Smoke tests for login, cash and M-Pesa, insufficient cash and duplicate reference.

## Not complete
- Shift closing and reconciliation, receipt reprint and itemized receipt, configurable merchant Paybill/Till details, cashier account lifecycle.
- Purchase/receiving workflow and opening stock workflow beyond admin adjustment.
- Discounts, returns, reporting and audit/settings screens; these require further implementation.
- Automated M-Pesa verification requires connectivity and an authorized integration; offline confirmation is manual from merchant's trusted channel.
- Windows 7 SP1/.NET 4.8 target hardware and printer acceptance tests outstanding.
- Card and mixed payments excluded from current scope. No production deployment until acceptance tests pass.
