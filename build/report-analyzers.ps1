<#
.SYNOPSIS
    Lists the findings of every analyzer of the solution, grouped by rule.

.DESCRIPTION
    Rebuilds the solution and runs dotnet format for analyzers and code style without changing the code: the build
    gives the warnings, dotnet format the info hints and the style rules the build skips. A finding both report
    appears once; the messages are in English, so the two tools agree. PSScriptAnalyzer checks the scripts of build
    with the settings in PSScriptAnalyzerSettings.psd1.

    The report opens with the number of findings. Each rule shows its level, count and message once; a name that
    differs between the findings, or a word that differs between messages alike in two thirds of their words, stands
    as three dots and is listed at each place. A rule with several kinds of message counts each kind. A finding
    with no line is listed at its file, or at its project when it has no file, such as a rule on the assembly.

    A failed build prints Build failed and its errors, each once, and exits with code 1; so does a machine without the
    version of PSScriptAnalyzer the report asks for, after naming the instructions that install it.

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
$scriptFolder = Join-Path $repoRoot 'build'
$scriptSettings = Join-Path $repoRoot 'PSScriptAnalyzerSettings.psd1'
$hiddenName = "'...'"

# The version of PSScriptAnalyzer the report asks for; docs/Development/PSScriptAnalyzer.md installs the same one.
$scriptAnalyzer = @{ ModuleName = 'PSScriptAnalyzer'; RequiredVersion = '1.25.0' }

# A name in a message: one in quotes, where the apostrophe inside a word, as in "user's", opens none; or a full name
# with dots that ends the message, as CA1707 writes a type name.
$messageName = "(?<=^|[\s(])'[^']+'(?=[\s.,;:)]|$)|(?<=\s)(?:\w+\.)+\w+(?=\.?$)"

# origin(place): subcategory level id: text (help link) [project::target framework] - a finding as MSBuild prints it.
# The origin is a file or a tool, as CSC; the place, the subcategory, the id and the project may be missing.
$findingLine = '^\s*(?<origin>.+?)(?:\((?<line>\d+)(?:,(?<column>\d+))?(?:[-,]\d+)*\))? ?: (?:\S+ )?(?<level>info|warning|error) (?<id>\w*): (?<text>.+?)(?: \(https?://\S+\))?(?: \[(?<project>[^\[\]]+?)(?:::[^\]]*)?\])?$'


function Invoke-Dotnet ([string[]]$Arguments) {
    <#
    .SYNOPSIS
        Runs a dotnet command and returns its output and its error stream as lines.
    #>
    # dotnet format writes its findings to the error stream, which must not stop the script.
    $ErrorActionPreference = 'Continue'

    dotnet @Arguments 2>&1 | ForEach-Object { "$_" }
}


function ConvertTo-Finding ([string]$Key, [string]$Rule, [string]$File, [int]$Line, [string]$Text) {
    <#
    .SYNOPSIS
        Makes a finding: its place, its rule with the level, and its message with the names in it.
    #>
    # A place that is no path on the disk, as a tool or a file of a source generator, stays as printed.
    if (Test-Path -LiteralPath $File) {
        $File = Resolve-Path -Relative -LiteralPath $File
    }

    [pscustomobject]@{
        Key = $Key
        Rule = $Rule
        File = $File
        Line = $Line
        Text = $Text
        Names = @([regex]::Matches($Text, $script:messageName) | ForEach-Object Value)
        Template = [regex]::Replace($Text, $script:messageName, $script:hiddenName)
    }
}


function ConvertFrom-DotnetOutput ([string[]]$Lines) {
    <#
    .SYNOPSIS
        Turns the output of the build and of dotnet format into findings; a finding that both report comes once.
    #>
    $Lines |
        ForEach-Object {
            if ($_ -match $script:findingLine) {
                $where = $Matches.origin

                # A finding with no line and no file stands at its project, when the line names one.
                if (-not $Matches.line -and $Matches.project -and -not (Test-Path -LiteralPath $where -PathType Leaf)) {
                    $where = $Matches.project
                }

                $finding = @{
                    Key = "$where|$($Matches.line)|$($Matches.column)|$($Matches.id)|$($Matches.text)"
                    Rule = "$($Matches.id)  $($Matches.level)".Trim()
                    File = $where
                    Line = [int]$Matches.line
                    Text = $Matches.text
                }

                ConvertTo-Finding @finding
            }
        } |
        Sort-Object Key -Unique
}


function ConvertFrom-ScriptAnalyzerRecord ([object[]]$Records) {
    <#
    .SYNOPSIS
        Turns the records of PSScriptAnalyzer into findings; a message that spans lines becomes one line.
    #>
    $Records |
        ForEach-Object {
            $level = switch ($_.Severity) { 'Information' { 'info' } 'Warning' { 'warning' } default { 'error' } }
            $text = ($_.Message -replace '\s+', ' ').Trim()

            $finding = @{
                Key = "$($_.ScriptPath)|$($_.Line)|$($_.Column)|$($_.RuleName)|$text"
                Rule = "$($_.RuleName)  $level"
                File = $_.ScriptPath
                Line = $_.Line
                Text = $text
            }

            ConvertTo-Finding @finding
        }
}


function Merge-SimilarMessage ([object[]]$Items) {
    <#
    .SYNOPSIS
        Makes the messages of one rule that differ in a few words one kind: each such word becomes a name in quotes.
    #>
    foreach ($cluster in $Items | Group-Object Rule, { ($_.Template -split ' ').Count }) {
        $templates = @($cluster.Group | ForEach-Object Template | Sort-Object -Unique)

        if ($templates.Count -lt 2) {
            continue
        }

        $words = @($templates | ForEach-Object { , ($_ -split ' ') })
        $count = $words[0].Count
        $varying = @(
            for ($i = 0; $i -lt $count; $i++) {
                if (@($words | ForEach-Object { $_[$i] } | Sort-Object -Unique).Count -gt 1) {
                    $i
                }
            }
        )

        # Messages that differ in more than a third of their words stay apart.
        if ($varying.Count * 3 -gt $count) {
            continue
        }

        foreach ($item in $cluster.Group) {
            $names = [System.Collections.Generic.Queue[string]]::new([string[]]@($item.Names))
            $own = $item.Template -split ' '

            $text = @(
                for ($i = 0; $i -lt $count; $i++) {
                    $word = $own[$i]
                    $isName = $word.Contains($script:hiddenName)

                    # The names the template hides come back in their order.
                    while ($word.Contains($script:hiddenName)) {
                        $at = $word.IndexOf($script:hiddenName)
                        $word = $word.Substring(0, $at) + $names.Dequeue() + $word.Substring($at + $script:hiddenName.Length)
                    }

                    # A varying word becomes a name; one that is a name already stays as it is.
                    if ($varying -contains $i -and -not $isName -and $word -match '^(?<core>.*?)(?<tail>[.,;:)]*)$') {
                        "'$($Matches.core)'$($Matches.tail)"
                    } else {
                        $word
                    }
                }
            ) -join ' '

            $item.Text = $text
            $item.Names = @([regex]::Matches($text, $script:messageName) | ForEach-Object Value)
            $item.Template = [regex]::Replace($text, $script:messageName, $script:hiddenName)
        }
    }
}


function Format-Finding ([object[]]$Items) {
    <#
    .SYNOPSIS
        Lists the findings by rule: the level, the number and the message of each rule once, then its places.
    #>
    foreach ($rule in $Items | Group-Object Rule | Sort-Object Name) {
        $kinds = @($rule.Group | Group-Object Template | Sort-Object Count -Descending)
        $ruleLine = "$($rule.Name)  ($($rule.Count))"

        ''

        foreach ($kind in $kinds) {
            $places = @($kind.Group | Sort-Object File, Line)
            $first = $places[0]

            # Positions of the names that differ between the findings of this kind of message.
            $varying = @(
                for ($i = 0; $i -lt $first.Names.Count; $i++) {
                    if (@($places | ForEach-Object { $_.Names[$i] } | Sort-Object -Unique).Count -gt 1) {
                        $i
                    }
                }
            )

            $counter = @{ Index = -1 }

            $hideVarying = {
                param($Match)

                $counter.Index++

                if ($varying -contains $counter.Index) { $script:hiddenName } else { $Match.Value }
            }

            $message = [regex]::Replace($first.Text, $script:messageName, $hideVarying)

            if ($kinds.Count -eq 1) {
                "$ruleLine  $message"
            } else {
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


# Without the module the scripts go unchecked, and the report would claim findings it never looked for.
if (-not (Get-Module -ListAvailable -FullyQualifiedName $scriptAnalyzer)) {
    "PSScriptAnalyzer $($scriptAnalyzer.RequiredVersion) is not installed: see docs\Development\PSScriptAnalyzer.md"

    exit 1
}

Import-Module -FullyQualifiedName $scriptAnalyzer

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

        $build = @(Invoke-Dotnet -Arguments 'build', $solution, '--no-incremental', '-v', 'q', '--nologo')
        $buildFailed = $LASTEXITCODE -ne 0

        if (-not $buildFailed) {
            # dotnet format takes no UI language, only the invariant culture makes it write English. The build
            # stays out of it: it creates the cultures of the satellite resources.
            $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = 'true'

            # Without --verify-no-changes, dotnet format would apply the fixes of the rules.
            $check = '--verify-no-changes', '--severity', 'info', '--no-restore'

            $format = @(Invoke-Dotnet -Arguments (@('format', 'analyzers', $solution) + $check))
            $format += @(Invoke-Dotnet -Arguments (@('format', 'style', $solution) + $check))
        }
    } finally {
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

    $records = @(Invoke-ScriptAnalyzer -Path $scriptFolder -Recurse -Settings $scriptSettings)

    $findings = @(ConvertFrom-DotnetOutput ($build + $format)) + @(ConvertFrom-ScriptAnalyzerRecord $records)

    Merge-SimilarMessage $findings

    "Findings  ($($findings.Count))"

    Format-Finding $findings
} finally {
    $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = $invariantGlobalization
    $env:DOTNET_CLI_UI_LANGUAGE = $uiLanguage
    Pop-Location
}
