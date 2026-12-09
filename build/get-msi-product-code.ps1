<#
.SYNOPSIS
    Prints the ProductCode of an .msi.

.DESCRIPTION
    A bundle tells whether the very build it carries is installed by the ProductCode of its .msi,
    and WiX hands a bundle no bind variable for it. Bundle.wixproj runs this script after Setup is built.

.PARAMETER MsiFile
    The .msi to read.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File build\get-msi-product-code.ps1 -MsiFile artifacts\DataOrganizer-0.3.0-win-x64.msi
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$MsiFile
)

$ErrorActionPreference = 'Stop'


function Invoke-Member ($Target, [string]$Name, [System.Reflection.BindingFlags]$Kind, [object[]]$Arguments) {
    <#
    .SYNOPSIS
        Calls a member of a Windows Installer automation object.
    .DESCRIPTION
        Windows PowerShell reaches the members of these objects only through InvokeMember.
    #>
    $Target.GetType().InvokeMember($Name, $Kind, $null, $Target, $Arguments)
}


$installer = New-Object -ComObject WindowsInstaller.Installer
# Mode 0 opens the database read-only.
$database = Invoke-Member -Target $installer -Name 'OpenDatabase' -Kind 'InvokeMethod' -Arguments @((Resolve-Path -LiteralPath $MsiFile).ProviderPath, 0)
$view = Invoke-Member -Target $database -Name 'OpenView' -Kind 'InvokeMethod' -Arguments @('SELECT `Value` FROM `Property` WHERE `Property` = ''ProductCode''')
Invoke-Member -Target $view -Name 'Execute' -Kind 'InvokeMethod' -Arguments $null
$record = Invoke-Member -Target $view -Name 'Fetch' -Kind 'InvokeMethod' -Arguments $null
if (-not $record) { throw "$MsiFile has no ProductCode." }

Invoke-Member -Target $record -Name 'StringData' -Kind 'GetProperty' -Arguments @([int]1)
