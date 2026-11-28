#Requires -Version 5.1
<#
.SYNOPSIS
    Prints the ProductCode of an .msi.

.DESCRIPTION
    A bundle tells whether the very build it carries is installed by the ProductCode of its .msi,
    and WiX hands a bundle no bind variable for it. Bundle.wixproj runs this script after Setup is built.

.PARAMETER MsiFile
    The .msi to read.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File build/get-msi-product-code.ps1 -MsiFile artifacts\DataOrganizer-0.3.0-win-x64.msi
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$MsiFile
)

$ErrorActionPreference = 'Stop'

# Windows PowerShell reaches the members of the Windows Installer automation objects only through InvokeMember.
function Invoke-Member($target, [string]$name, [System.Reflection.BindingFlags]$kind, [object[]]$arguments) {
    $target.GetType().InvokeMember($name, $kind, $null, $target, $arguments)
}

$installer = New-Object -ComObject WindowsInstaller.Installer
# Mode 0 opens the database read-only.
$database = Invoke-Member $installer 'OpenDatabase' 'InvokeMethod' @((Resolve-Path -LiteralPath $MsiFile).ProviderPath, 0)
$view = Invoke-Member $database 'OpenView' 'InvokeMethod' @('SELECT `Value` FROM `Property` WHERE `Property` = ''ProductCode''')
Invoke-Member $view 'Execute' 'InvokeMethod' $null
$record = Invoke-Member $view 'Fetch' 'InvokeMethod' $null
if (-not $record) { throw "$MsiFile has no ProductCode." }

Invoke-Member $record 'StringData' 'GetProperty' @([int]1)
