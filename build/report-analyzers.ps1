<#
.SYNOPSIS
    Lists the findings of every analyzer of the solution, grouped by rule.

.DESCRIPTION
    Rebuilds the solution and runs dotnet format for analyzers and code style without changing the code: the build
    gives the warnings, dotnet format the info hints and the style rules the build skips. A finding both report
    appears once; the messages are in English, so the two tools agree.

    The report opens with the number of findings. Each rule shows its level, count and message once; a name that
    differs between the findings, or a word that differs between messages alike in two thirds of their words, stands
    as three dots and is listed at each place. A rule with several kinds of message counts each kind. A finding
    with no line is listed at its file, or at its project when it has no file, such as a rule on the assembly.

    A failed build prints Build failed and its errors, each once, and exits with code 1.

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

# origin(place): subcategory level id: text (help link) [project::target framework] - a finding as MSBuild prints it.
# The origin is a file or a tool, as CSC; the place, the subcategory, the id and the project may be missing.
$findingLine = '^\s*(?<origin>.+?)(?:\((?<line>\d+)(?:,(?<column>\d+))?(?:[-,]\d+)*\))? ?: (?:\S+ )?(?<level>info|warning|error) (?<id>\w*): (?<text>.+?)(?: \(https?://\S+\))?(?: \[(?<project>[^\[\]]+?)(?:::[^\]]*)?\])?$'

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
                $where = $Matches.origin

                # A finding with no line and no file stands at its project, when the line names one.
                if (-not $Matches.line -and $Matches.project -and -not (Test-Path -LiteralPath $where -PathType Leaf)) {
                    $where = $Matches.project
                }

                # A place that is no path on the disk, as a tool or a file of a source generator, stays as printed.
                if (Test-Path -LiteralPath $where) {
                    $where = Resolve-Path -Relative -LiteralPath $where
                }

                [pscustomobject]@{
                    Key = "$where|$($Matches.line)|$($Matches.column)|$($Matches.id)|$($Matches.text)"
                    Rule = "$($Matches.id)  $($Matches.level)".Trim()
                    File = $where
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
    Makes the messages of one rule that differ in a few words one kind: each such word becomes a name in quotes.
#>
function Merge-SimilarMessage([object[]]$Items) {
    foreach ($cluster in $Items | Group-Object Rule, { ($_.Template -split ' ').Count }) {
        $templates = @($cluster.Group | ForEach-Object Template | Sort-Object -Unique)

        if ($templates.Count -lt 2) {
            continue
        }

        $words = @($templates | ForEach-Object { , ($_ -split ' ') })
        $count = $words[0].Count
        $varying = @(for ($i = 0; $i -lt $count; $i++) {
            if (@($words | ForEach-Object { $_[$i] } | Sort-Object -Unique).Count -gt 1) {
                $i
            }
        })

        # Messages that differ in more than a third of their words stay apart.
        if ($varying.Count * 3 -gt $count) {
            continue
        }

        foreach ($item in $cluster.Group) {
            $names = [System.Collections.Generic.Queue[string]]::new([string[]]@($item.Names))
            $own = $item.Template -split ' '

            $text = @(for ($i = 0; $i -lt $count; $i++) {
                $word = $own[$i]
                $isName = $word.Contains($hiddenName)

                # The names the template hides come back in their order.
                while ($word.Contains($hiddenName)) {
                    $at = $word.IndexOf($hiddenName)
                    $word = $word.Substring(0, $at) + $names.Dequeue() + $word.Substring($at + $hiddenName.Length)
                }

                # A varying word becomes a name; one that is a name already stays as it is.
                if ($varying -contains $i -and -not $isName -and $word -match '^(?<core>.*?)(?<tail>[.,;:)]*)$') {
                    "'$($Matches.core)'$($Matches.tail)"
                }
                else {
                    $word
                }
            }) -join ' '

            $item.Text = $text
            $item.Names = @([regex]::Matches($text, $messageName) | ForEach-Object Value)
            $item.Template = [regex]::Replace($text, $messageName, $hiddenName)
        }
    }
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
                $where = if ($place.Line) { "$($place.File):$($place.Line)" } else { $place.File }

                if ($names) { "    $where  $names" } else { "    $where" }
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

        $build |
            Where-Object { $_ -match $findingLine -and $Matches.level -eq 'error' } |
            ForEach-Object Trim |
            Select-Object -Unique

        exit 1
    }

    $findings = @(ConvertTo-Finding ($build + $format))

    Merge-SimilarMessage $findings

    "Findings  ($($findings.Count))"

    Format-Finding $findings
}
finally {
    $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = $invariantGlobalization
    $env:DOTNET_CLI_UI_LANGUAGE = $uiLanguage
    Pop-Location
}
