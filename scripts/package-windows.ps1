param(
    [Parameter(Mandatory=$true)][string]$BuildDirectory,
    [Parameter(Mandatory=$true)][string]$OutputZip
)
$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $BuildDirectory).Path
# Resolve relative paths against PowerShell's current location, not the
# process working directory (which AppVeyor may set to System32).
$destination = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputZip)
$destination = [IO.Path]::GetFullPath($destination)
$parent = [IO.Path]::GetDirectoryName($destination)
if (!(Test-Path -LiteralPath $parent -PathType Container)) {
    New-Item -ItemType Directory -Path $parent -Force | Out-Null
}
if (Test-Path -LiteralPath $destination) { throw 'Output already exists; choose a new filename.' }
if (!(Test-Path -LiteralPath (Join-Path $source 'SupermarketPOS.exe'))) { throw 'Missing SupermarketPOS.exe.' }
if (!(Test-Path -LiteralPath (Join-Path $source 'Microsoft.Data.Sqlite.dll'))) { throw 'Missing SQLite managed dependency.' }
# .NET Framework NuGet builds may copy native assets to x86/ rather than runtimes/.
$nativeCandidates = @('e_sqlite3.dll', 'runtimes\win-x86\native\e_sqlite3.dll', 'x86\e_sqlite3.dll')
$native = @($nativeCandidates | Where-Object { Test-Path -LiteralPath (Join-Path $source $_) -PathType Leaf })
if ($native.Count -eq 0) {
    Get-ChildItem -LiteralPath $source -Recurse -File | ForEach-Object { Write-Output $_.FullName }
    throw 'Missing x86 SQLite native runtime. Inspect build output before packaging.'
}
# Verify the managed files required by the executable before publishing.
foreach ($required in @('SupermarketPOS.exe.config', 'SQLitePCLRaw.batteries_v2.dll', 'SQLitePCLRaw.core.dll', 'SQLitePCLRaw.provider.dynamic_cdecl.dll')) {
    if (!(Test-Path -LiteralPath (Join-Path $source $required) -PathType Leaf)) {
        throw ('Missing required runtime file: ' + $required)
    }
}
Write-Output ('SQLite native runtime: ' + ($native -join ', '))
if ($destination.StartsWith($source + [IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) { throw 'Place the ZIP outside the build directory.' }
# Include the target-machine acceptance guide with every candidate.
$guide = Join-Path $PSScriptRoot '..\docs\WINDOWS7_ACCEPTANCE.md'
if (!(Test-Path -LiteralPath $guide -PathType Leaf)) { throw 'Missing Windows 7 acceptance guide.' }
Copy-Item -LiteralPath $guide -Destination (Join-Path $source 'WINDOWS7_ACCEPTANCE.md') -Force
$readme = Join-Path $PSScriptRoot '..\docs\TEST_PACKAGE_README.txt'
if (!(Test-Path -LiteralPath $readme -PathType Leaf)) { throw 'Missing test package instructions.' }
Copy-Item -LiteralPath $readme -Destination (Join-Path $source 'START-HERE.txt') -Force
Compress-Archive -Path (Join-Path $source '*') -DestinationPath $destination
Write-Output ('Package: ' + $destination)
Write-Output ('SHA256: ' + (Get-FileHash -Algorithm SHA256 -LiteralPath $destination).Hash)
