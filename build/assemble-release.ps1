# Merge only already-verified outputs from this run; never invent checksums for
# unverified downloads. Both platform jobs must pass before this script runs.
param(
    [Parameter(Mandatory=$true)][string]$WindowsDirectory,
    [Parameter(Mandatory=$true)][string]$LinuxDirectory,
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [Parameter(Mandatory=$true)][string]$Version
)
$ErrorActionPreference='Stop'
& "$PSScriptRoot/verify-release.ps1" -Directory $WindowsDirectory -Version $Version -Scope Windows
& "$PSScriptRoot/verify-release.ps1" -Directory $LinuxDirectory -Version $Version -Scope Linux
if(Test-Path $OutputDirectory){throw 'Output directory must be new'}
New-Item -ItemType Directory -Path $OutputDirectory | Out-Null
foreach($dir in @($WindowsDirectory,$LinuxDirectory)){
    Get-ChildItem -LiteralPath $dir -File | Where-Object Name -ne 'SHA256SUMS.txt' |
        ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $OutputDirectory -ErrorAction Stop }
}
@((Get-Content (Join-Path $WindowsDirectory 'SHA256SUMS.txt'))+
  (Get-Content (Join-Path $LinuxDirectory 'SHA256SUMS.txt'))) |
    Sort-Object { ($_ -split '  ',2)[1] } |
    Set-Content (Join-Path $OutputDirectory 'SHA256SUMS.txt') -Encoding ascii
& "$PSScriptRoot/verify-release.ps1" -Directory $OutputDirectory -Version $Version -Scope All
