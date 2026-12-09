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

    The Markdown report is meant for a file in the Analyzers folder at the root of the repository: its links to the
    files of the findings climb one folder.

    Pairs with docs/Development/Code_Analysis.md.

.PARAMETER Markdown
    Writes the report as a Markdown table: a row for each kind of message of a rule, with its level, count and message,
    and its places as links to their files.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1 | Set-Content -Encoding utf8 report.txt

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1 -Markdown | Set-Content -Encoding utf8 Analyzers\report.md
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [switch]$Markdown
)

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

# The Markdown report lies in Analyzers, one folder below the root, where the places of the findings start.
$markdownRoot = '../'

# Signs that Markdown escapes: those of its syntax anywhere; any sign that starts a word, and a colon or a dash right
# after the first letter of a word, as the preview of Visual Studio turns a word that starts as :) or -> into an emoji.
$markdownSign = '[\\`*_\[\]<>|~&]|(?<=^|\s)[!-/:-@\[-`{-~]|(?<=(?:^|\s)[A-Za-z0-9])[:-]'


function Invoke-Dotnet ([string[]]$Arguments) {
    <#
    .SYNOPSIS
        Runs a dotnet command and returns its output and its error stream as lines.
    #>
    # dotnet format writes its findings to the error stream, which must not stop the script.
    $ErrorActionPreference = 'Continue'

    dotnet @Arguments 2>&1 | ForEach-Object { "$_" }
}


function ConvertTo-Finding ([string]$Key, [string]$Id, [string]$Level, [string]$File, [int]$Line, [string]$Text) {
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
        Id = $Id
        Level = $Level
        Rule = "$Id  $Level".Trim()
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
                    Id = $Matches.id
                    Level = $Matches.level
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
                Id = $_.RuleName
                Level = $level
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


function Group-Finding ([object[]]$Items) {
    <#
    .SYNOPSIS
        Groups the findings by rule, then by kind of message; the names that differ within a kind go to its places.
    #>
    foreach ($rule in $Items | Group-Object Rule | Sort-Object Name) {
        $kinds = @(
            foreach ($kind in $rule.Group | Group-Object Template | Sort-Object Count -Descending) {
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

                [pscustomobject]@{
                    Message = [regex]::Replace($first.Text, $script:messageName, $hideVarying)
                    Places = @(
                        foreach ($place in $places) {
                            [pscustomobject]@{
                                File = $place.File
                                Line = $place.Line
                                Names = @($varying | ForEach-Object { $place.Names[$_] })
                            }
                        }
                    )
                }
            }
        )

        [pscustomobject]@{
            Id = $rule.Group[0].Id
            Level = $rule.Group[0].Level
            Rule = $rule.Name
            Count = $rule.Count
            Kinds = $kinds
        }
    }
}


function Format-Finding ([object[]]$Groups) {
    <#
    .SYNOPSIS
        Lists the findings by rule: the level, the number and the message of each rule once, then its places.
    #>
    foreach ($rule in $Groups) {
        $ruleLine = "$($rule.Rule)  ($($rule.Count))"

        ''

        foreach ($kind in $rule.Kinds) {
            if ($rule.Kinds.Count -eq 1) {
                "$ruleLine  $($kind.Message)"
            } else {
                if ($ruleLine) {
                    $ruleLine
                    $ruleLine = $null
                }

                "  $($kind.Message)  ($($kind.Places.Count))"
            }

            foreach ($place in $kind.Places) {
                $names = $place.Names -join ', '
                $where = if ($place.Line) { "$($place.File):$($place.Line)" } else { $place.File }

                if ($names) { "    $where  $names" } else { "    $where" }
            }
        }
    }
}


function ConvertTo-MarkdownText ([string]$Text) {
    <#
    .SYNOPSIS
        Escapes plain text for Markdown, so it shows as written.
    #>
    [regex]::Replace($Text, $script:markdownSign, '\$&')
}


function ConvertTo-MarkdownCode ([string]$Name) {
    <#
    .SYNOPSIS
        Shows a name of a message as code, without its quotes.
    #>
    $code = $Name -replace "^'(.*)'$", '$1'

    # The fence is longer than any run of backticks inside, as in the generic name List`1.
    $longest = ([regex]::Matches($code, '`+') | ForEach-Object Length | Measure-Object -Maximum).Maximum
    $fence = '`' * ($longest + 1)

    if ($code.StartsWith('`') -or $code.EndsWith('`')) {
        $code = " $code "
    }

    "$fence$code$fence"
}


function ConvertTo-MarkdownMessage ([string]$Text) {
    <#
    .SYNOPSIS
        Turns a message into Markdown: its names as code, the rest as escaped text.
    #>
    $at = 0

    $parts = foreach ($match in [regex]::Matches($Text, $script:messageName)) {
        ConvertTo-MarkdownText $Text.Substring($at, $match.Index - $at)
        ConvertTo-MarkdownCode $match.Value
        $at = $match.Index + $match.Length
    }

    (@($parts) + (ConvertTo-MarkdownText $Text.Substring($at))) -join ''
}


function ConvertTo-MarkdownPlace ([string]$File, [int]$Line) {
    <#
    .SYNOPSIS
        Makes a place a link to its file, with the line in its text; a place that is no file, such as a tool, or a
        file on another drive stays as text.
    #>
    $path = $File -replace '^\.\\', '' -replace '\\', '/'
    $text = ConvertTo-MarkdownText $(if ($Line) { "${path}:$Line" } else { $path })

    if ([System.IO.Path]::IsPathRooted($File) -or -not (Test-Path -LiteralPath $File -PathType Leaf)) {
        $text
    } else {
        $target = ($path -split '/' | ForEach-Object { [uri]::EscapeDataString($_) }) -join '/'

        "[$text]($script:markdownRoot$target)"
    }
}


function Format-FindingMarkdown ([int]$Count, [object[]]$Groups) {
    <#
    .SYNOPSIS
        Writes the report as a Markdown table: a row for each kind of message of a rule, with its places as links.
    #>
    "# Findings ($Count)"

    if ($Groups.Count) {
        ''
        '| Rule | Level | Count | Message | Places |'
        '| --- | --- | ---: | --- | --- |'
    }

    foreach ($rule in $Groups) {
        $id = ConvertTo-MarkdownText $(if ($rule.Id) { $rule.Id } else { $rule.Level })

        foreach ($kind in $rule.Kinds) {
            # One place a line, the names that differ after its link. The dash is an entity, as the report goes out in
            # the encoding of the console, which may have no such sign.
            $places = @(
                foreach ($place in $kind.Places) {
                    $where = ConvertTo-MarkdownPlace $place.File $place.Line

                    if ($place.Names.Count) {
                        "$where &mdash; $(($place.Names | ForEach-Object { ConvertTo-MarkdownCode $_ }) -join ', ')"
                    } else {
                        $where
                    }
                }
            ) -join '<br>'

            "| $id | $($rule.Level) | $($kind.Places.Count) | $(ConvertTo-MarkdownMessage $kind.Message) | $places |"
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
        $errors = @($build | Where-Object { $_ -match $findingLine -and $Matches.level -eq 'error' })

        if ($Markdown) {
            '# Build failed'
            ''

            foreach ($finding in ConvertFrom-DotnetOutput $errors) {
                $place = ConvertTo-MarkdownPlace $finding.File $finding.Line

                "- $place $(ConvertTo-MarkdownText $finding.Id): $(ConvertTo-MarkdownMessage $finding.Text)"
            }
        } else {
            'Build failed'

            $errors | ForEach-Object Trim | Select-Object -Unique
        }

        exit 1
    }

    $records = @(Invoke-ScriptAnalyzer -Path $scriptFolder -Recurse -Settings $scriptSettings)

    $findings = @(ConvertFrom-DotnetOutput ($build + $format)) + @(ConvertFrom-ScriptAnalyzerRecord $records)

    Merge-SimilarMessage $findings

    $groups = @(Group-Finding $findings)

    if ($Markdown) {
        Format-FindingMarkdown -Count $findings.Count -Groups $groups
    } else {
        "Findings  ($($findings.Count))"

        Format-Finding $groups
    }
} finally {
    $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = $invariantGlobalization
    $env:DOTNET_CLI_UI_LANGUAGE = $uiLanguage
    Pop-Location
}
