<#
.SYNOPSIS
    Lists the findings of every analyzer of the solution, grouped by rule.

.DESCRIPTION
    Rebuilds the solution and runs dotnet format for analyzers and for code style without changing the code. The
    build reports the warnings of every analyzer; dotnet format adds the hints of level info and the code style
    rules the build leaves out. A finding that both report appears once. The messages are in English whatever the
    language of Windows, so that the two tools agree.

    The report opens with the number of its findings, even when there are none. Each rule shows its level, the
    number of its findings and its message once. A name that differs between the findings, in quotes or a full
    name that ends the message, stands as three dots in the message and is listed at each place. A rule with
    several kinds of message shows each kind with its own number.

    A failed build gives no report: the line Build failed, then the errors of the build, each once; the script
    exits with code 1.

    Pairs with docs/Development/Code_Analysis.md.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1 | Set-Content -Encoding utf8 report.txt
#>
#Requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$solution = Join-Path $repoRoot 'DataOrganizerApp.slnx'
$hiddenName = "'...'"

# A name in a message: one in quotes, where the apostrophe inside a word, as in "user's", opens none; or a full name
# with dots that ends the message, as CA1707 writes a type name.
$messageName = "(?<=^|[\s(])'[^']+'(?=[\s.,;:)]|$)|(?<=\s)(?:\w+\.)+\w+(?=\.?$)"

# file(line,column): level id: text (help link) [project]
$findingLine = '^\s*(?<file>.+?)\((?<line>\d+),(?<column>\d+)\): (?<level>info|warning|error) (?<id>\w+): (?<text>.+?)(?: \(https?://\S+\))? \[[^\[]+\]$'

# An error of the build, after the file or the tool that reports it; matched case-sensitively.
$buildError = ': error '

<#
.SYNOPSIS
    Runs a dotnet command and returns its output and its error stream as lines.
#>
function Invoke-Dotnet {
    # dotnet format writes its findings to the error stream, which must not stop the script.
    $ErrorActionPreference = 'Continue'

    dotnet @args 2>&1 | ForEach-Object { "$_" }
}

<#
.SYNOPSIS
    Turns the output of the build and of dotnet format into findings; a finding that both report comes once.
#>
function ConvertTo-Finding([string[]]$Lines) {
    $Lines |
        ForEach-Object {
            if ($_ -match $findingLine) {
                [pscustomobject]@{
                    Key = "$($Matches.file)|$($Matches.line)|$($Matches.column)|$($Matches.id)"
                    Rule = "$($Matches.id)  $($Matches.level)"
                    File = Resolve-Path -Relative $Matches.file
                    Line = [int]$Matches.line
                    Text = $Matches.text
                    Names = @([regex]::Matches($Matches.text, $messageName) | ForEach-Object Value)
                    Template = [regex]::Replace($Matches.text, $messageName, $hiddenName)
                }
            }
        } |
        Sort-Object Key -Unique
}

<#
.SYNOPSIS
    Lists the findings by rule: the level, the number and the message of each rule once, then its places.
#>
function Format-Finding([object[]]$Items) {
    foreach ($rule in $Items | Group-Object Rule | Sort-Object Name) {
        $kinds = @($rule.Group | Group-Object Template | Sort-Object Count -Descending)
        $ruleLine = "$($rule.Name)  ($($rule.Count))"

        ''

        foreach ($kind in $kinds) {
            $places = @($kind.Group | Sort-Object File, Line)
            $first = $places[0]

            # Positions of the names that differ between the findings of this kind of message.
            $varying = @(for ($i = 0; $i -lt $first.Names.Count; $i++) {
                if (@($places | ForEach-Object { $_.Names[$i] } | Sort-Object -Unique).Count -gt 1) {
                    $i
                }
            })

            $counter = @{ Index = -1 }

            $message = [regex]::Replace($first.Text, $messageName, {
                param($match)

                $counter.Index++

                if ($varying -contains $counter.Index) { $hiddenName } else { $match.Value }
            })

            if ($kinds.Count -eq 1) {
                "$ruleLine  $message"
            }
            else {
                if ($ruleLine) {
                    $ruleLine
                    $ruleLine = $null
                }

                "  $message  ($($places.Count))"
            }

            foreach ($place in $places) {
                $names = ($varying | ForEach-Object { $place.Names[$_] }) -join ', '

                if ($names) { "    $($place.File):$($place.Line)  $names" } else { "    $($place.File):$($place.Line)" }
            }
        }
    }
}

Push-Location $repoRoot

$consoleEncoding = [Console]::OutputEncoding
$forceUtf8 = $env:DOTNET_CLI_FORCE_UTF8_ENCODING
$invariantGlobalization = $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT
$uiLanguage = $env:DOTNET_CLI_UI_LANGUAGE

try {
    $env:DOTNET_CLI_UI_LANGUAGE = 'en'

    try {
        # The commands write UTF-8, with a console or without one, and PowerShell reads their output in it.
        [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
        $env:DOTNET_CLI_FORCE_UTF8_ENCODING = 'true'

        $build = @(Invoke-Dotnet build $solution --no-incremental -v q --nologo)
        $buildFailed = $LASTEXITCODE -ne 0

        if (-not $buildFailed) {
            # dotnet format takes no UI language, only the invariant culture makes it write English. The build
            # stays out of it: it creates the cultures of the satellite resources.
            $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = 'true'

            # Without --verify-no-changes, dotnet format would apply the fixes of the rules.
            $format = @(Invoke-Dotnet format analyzers $solution --verify-no-changes --severity info --no-restore) +
                @(Invoke-Dotnet format style $solution --verify-no-changes --severity info --no-restore)
        }
    }
    finally {
        # The report goes out in the encoding of the console, the one a calling PowerShell reads it in.
        [Console]::OutputEncoding = $consoleEncoding
        $env:DOTNET_CLI_FORCE_UTF8_ENCODING = $forceUtf8
    }

    # Without the build, dotnet format reports the code as if no reference loaded, so its findings say nothing.
    if ($buildFailed) {
        'Build failed'

        $build | Where-Object { $_ -cmatch $buildError } | ForEach-Object Trim | Select-Object -Unique

        exit 1
    }

    $findings = @(ConvertTo-Finding ($build + $format))

    "Findings  ($($findings.Count))"

    Format-Finding $findings
}
finally {
    $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = $invariantGlobalization
    $env:DOTNET_CLI_UI_LANGUAGE = $uiLanguage
    Pop-Location
}
