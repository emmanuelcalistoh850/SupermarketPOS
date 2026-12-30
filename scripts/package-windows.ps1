param(
    [Parameter(Mandatory=$true)][string]$BuildDirectory,
    [Parameter(Mandatory=$true)][string]$OutputZip
)
$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $BuildDirectory).Path
$destination = [IO.Path]::GetFullPath($OutputZip)
if (Test-Path -LiteralPath $destination) { throw 'Output already exists; choose a new filename.' }
if (!(Test-Path -LiteralPath (Join-Path $source 'SupermarketPOS.exe'))) { throw 'Missing SupermarketPOS.exe.' }
if (!(Test-Path -LiteralPath (Join-Path $source 'Microsoft.Data.Sqlite.dll'))) { throw 'Missing SQLite managed dependency.' }
if (!(Test-Path -LiteralPath (Join-Path $source 'runtimes\win-x86\native\e_sqlite3.dll'))) { throw 'Missing x86 SQLite native runtime. Inspect build output before packaging.' }
if ($destination.StartsWith($source + [IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) { throw 'Place the ZIP outside the build directory.' }
Compress-Archive -Path (Join-Path $source '*') -DestinationPath $destination
Write-Output ('Package: ' + $destination)
Write-Output ('SHA256: ' + (Get-FileHash -Algorithm SHA256 -LiteralPath $destination).Hash)
