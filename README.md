# Devitas Supermarket POS | WilK tech

Bespoke, offline, single-cashier point of sale for Devitas Supermarket.

## Platform
- Windows 7 SP1 or later, x86 application
- .NET Framework 4.8 (install separately if absent)
- C# / WPF / SQLite
- Local database: `%LOCALAPPDATA%\SupermarketPOS\pos.db` (per Windows user)

Windows 7 is out of support. Keep the terminal offline. A successful CI build is not a substitute for testing on the actual till.

## Modules
- Operator login and first administrator setup
- Cashier, cash and manually confirmed M-Pesa payments
- Products, categories, stock, purchases and stock adjustments
- Category responsibility and inventory reporting
- Expenses, shifts, refunds and receipt printing
- Backup and restore, checkout and account settings

## Download and install
1. Open [AppVeyor builds](https://ci.appveyor.com/project/emmanuelcalistoh850/supermarketpos).
2. Select a successful build and open Artifacts.
3. Download the Windows ZIP, extract the entire archive to a local folder and keep all files together.
4. Install .NET Framework 4.8 from Microsoft if required; Windows 7 requires SP1.
5. Run SupermarketPOS.exe. On first launch create the administrator account.
6. Follow START-HERE.txt and WINDOWS7_ACCEPTANCE.md included in the package.

## Development and validation
AppVeyor restores NuGet packages, builds x86 Release, runs database smoke and extended 5,000-sale tests, and packages the application. The build log contains the ZIP SHA-256. Test results do not establish printer or Windows 7 compatibility.

## Release gate
Use test data until the actual till passes acceptance. Verify tax configuration with the business, manually reconcile M-Pesa against the merchant account, test receipt printing and backup/restore, and retain a verified backup before upgrades. The app does not automatically confirm M-Pesa payments. Do not use a test database for live sales.

See [Windows 7 acceptance](docs/WINDOWS7_ACCEPTANCE.md) for the full checklist.
