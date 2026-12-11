<#
.SYNOPSIS
    Deletes the bin and obj folders of every project in src and tests.

.DESCRIPTION
    Runs from any folder. Close Visual Studio first: it holds files in bin and creates obj again.

    Pairs with docs/Publishing/Publish.md.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File build\bin-obj-clean.ps1

.EXAMPLE
    pwsh build/bin-obj-clean.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent

$deleted = 0
foreach ($group in 'src', 'tests') {
    foreach ($project in Get-ChildItem -LiteralPath (Join-Path $repoRoot $group) -Directory) {
        foreach ($output in 'bin', 'obj') {
            $path = Join-Path $project.FullName $output
            if (Test-Path -LiteralPath $path) {
                # Windows PowerShell 5.1 deletes paths over 260 characters only in the \\?\ form of a drive path.
                if ($path -match '^[a-z]:\\') {
                    $path = '\\?\' + $path
                }
                Remove-Item -LiteralPath $path -Recurse -Force
                $deleted++
            }
        }
    }
}

Write-Host "Deleted $deleted bin and obj folders in src and tests."
