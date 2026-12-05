<#
.SYNOPSIS
    Runs the Stryker mutation test of each project against its own test projects.

.DESCRIPTION
    Pairs every project src/X/X.csproj of the repository with tests/X.UnitTests/X.UnitTests.csproj and
    tests/X.IntegrationTests/X.IntegrationTests.csproj, whichever exist. A project without such a test
    project is skipped, and so is a project with Avalonia views (*.axaml): Stryker cannot build it.
    A project whose test projects compile its files instead of referencing it is skipped too:
    Stryker mutates only a referenced project.

    Each project runs from its own folder. From the repository root Stryker would find the solution
    and take every test project that depends on the project, whatever the command line says.
    The settings shared by all runs come from stryker-config.json.

    The reports of each project land in StrykerOutput/<time>/<Project>/reports. At the end a table
    shows the counts and the scores of each project, followed by the methods Stryker dropped in safe
    mode, and StrykerOutput/<time>/mutation-report.html joins the reports of all projects in one.

    Pairs with docs/Development/Stryker_Mutation_Testing.md.

.PARAMETER Project
    Names of the projects to run, as their folders are named, separated by commas without spaces.
    Defaults to every paired project.

.PARAMETER Concurrency
    Number of parallel test sessions. Defaults to the Stryker default: half of the logical processors.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File build\run-stryker.ps1

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File build\run-stryker.ps1 -Project DataOrganizer.Hierarchy,DataOrganizer.Documents
#>
#Requires -Version 5.1
[CmdletBinding(PositionalBinding = $false)]
param(
    [string[]]$Project,
    [int]$Concurrency
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$configFile = Join-Path $repoRoot 'stryker-config.json'

# --- Pair each project with its own test projects --------------------------------
function Get-TestProjects([string]$name) {
    foreach ($suffix in 'UnitTests', 'IntegrationTests') {
        $testProject = Join-Path $repoRoot "tests\$name.$suffix\$name.$suffix.csproj"
        if (Test-Path $testProject) {
            $testProject
        }
    }
}

function Test-IsReferenced([string]$name, [string[]]$testProjects) {
    $reference = [regex]::Escape("$name\$name.csproj")
    $null -ne ($testProjects | Where-Object { (Get-Content $_ -Raw) -match $reference } | Select-Object -First 1)
}

function Test-HasViews([string]$folder) {
    $views = Get-ChildItem $folder -Recurse -File -Filter *.axaml |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
        Select-Object -First 1
    $null -ne $views
}

$pairs = @()
$withViews = @()
$unreferenced = @()
foreach ($folder in Get-ChildItem (Join-Path $repoRoot 'src') -Directory) {
    if (-not (Test-Path (Join-Path $folder.FullName "$($folder.Name).csproj"))) {
        continue
    }
    $testProjects = @(Get-TestProjects $folder.Name)
    if ($testProjects.Count -eq 0) {
        continue
    }
    if (-not (Test-IsReferenced $folder.Name $testProjects)) {
        $unreferenced += $folder.Name
        continue
    }
    if (Test-HasViews $folder.FullName) {
        $withViews += $folder.Name
        continue
    }
    $pairs += [pscustomobject]@{ Name = $folder.Name; Folder = $folder.FullName; TestProjects = $testProjects }
}

if ($Project) {
    # -File passes "A,B" as one string, while a PowerShell prompt passes an array.
    $Project = @($Project -split ',' | Where-Object { $_ })
    foreach ($name in $Project) {
        if ($name -in $withViews) {
            throw "$name has Avalonia views; Stryker cannot build it."
        }
        if ($name -in $unreferenced) {
            throw "$name is compiled into its tests, not referenced by them; Stryker cannot mutate it."
        }
        if ($name -notin $pairs.Name) {
            throw "$name is not a project with its own test project."
        }
    }
    $pairs = @($pairs | Where-Object { $_.Name -in $Project })
} else {
    if ($withViews) {
        Write-Host "Skipped, as Stryker cannot build Avalonia views: $($withViews -join ', ')" -ForegroundColor Yellow
    }
    if ($unreferenced) {
        Write-Host "Skipped, as their tests compile their files instead of referencing them: $($unreferenced -join ', ')" -ForegroundColor Yellow
    }
}

# --- Read a report: the counts by status and the flips of the ConfigureAwait flag --
# A flip of ConfigureAwait(false) to (true) changes nothing a test can see, so the second
# score and the joined report leave the flips out.
function Test-IsFlip($mutant, [string[]]$lines) {
    $line = $lines[$mutant.location.start.line - 1]
    $before = $line.Substring(0, [Math]::Min($mutant.location.start.column - 1, $line.Length))
    $mutant.mutatorName -like '*Boolean*' -and $before.TrimEnd().EndsWith('ConfigureAwait(')
}

function Read-Report([string]$reportFile) {
    $report = Get-Content $reportFile -Raw -Encoding UTF8 | ConvertFrom-Json
    $counts = @{}
    $flips = @{}
    foreach ($file in $report.files.PSObject.Properties) {
        $lines = $file.Value.source -split "`n"
        foreach ($mutant in $file.Value.mutants) {
            $counts[$mutant.status] = 1 + $counts[$mutant.status]
            if (Test-IsFlip $mutant $lines) {
                $flips[$mutant.status] = 1 + $flips[$mutant.status]
            }
        }
    }
    [pscustomobject]@{ Data = $report; Counts = $counts; Flips = $flips }
}

function Get-Score([hashtable]$counts) {
    $detected = [int]$counts['Killed'] + [int]$counts['Timeout']
    $valid = $detected + [int]$counts['Survived'] + [int]$counts['NoCoverage']
    if ($valid -eq 0) {
        return '-'
    }
    '{0:N1} %' -f (100 * $detected / $valid)
}

# --- Methods dropped in safe mode, from the console output of a run ---------------
# A compile error that Stryker cannot pin on one mutant drops every mutant of its method.
function Get-DroppedMethods([object[]]$output) {
    $file = $null
    foreach ($line in $output) {
        if ("$line" -match 'An unidentified mutation in (.+?) resulted in a compile error') {
            $file = Split-Path $Matches[1] -Leaf
        } elseif ("$line" -match 'Safe Mode! Stryker will remove all mutations in (\S+)') {
            "${file}: $($Matches[1])"
        }
    }
}

# --- One report of all projects -------------------------------------------------------
# The html of Stryker carries its report as "app.report = <json>;", so the html of one
# project with the files of all projects shows them as folders of one tree.
function Write-JoinedReport([object[]]$reports, [string]$htmlTemplateFile, [string]$folder) {
    $template = Get-Content $htmlTemplateFile -Raw -Encoding UTF8
    $marker = 'app.report = '
    $start = $template.IndexOf($marker)
    $end = $template.LastIndexOf(';', [Math]::Max(0, $template.LastIndexOf('function updateTheme')))
    if ($start -lt 0 -or $end -lt $start) {
        Write-Warning "The html of Stryker no longer carries its report as '$marker...;'; no joined report."
        return
    }

    $files = [ordered]@{}
    $testFiles = [ordered]@{}
    foreach ($report in $reports) {
        foreach ($file in $report.files.PSObject.Properties) {
            $lines = $file.Value.source -split "`n"
            foreach ($mutant in $file.Value.mutants) {
                if ($mutant.status -in 'Killed', 'Timeout', 'Survived', 'NoCoverage' -and (Test-IsFlip $mutant $lines)) {
                    $mutant.status = 'Ignored'
                    $mutant | Add-Member -NotePropertyName statusReason -NotePropertyValue 'A flip of ConfigureAwait, invisible to any test' -Force
                }
            }
            $files[$file.Name] = $file.Value
        }
        if ($report.testFiles) {
            foreach ($file in $report.testFiles.PSObject.Properties) {
                $testFiles[$file.Name] = $file.Value
            }
        }
    }
    $joined = [ordered]@{
        files         = $files
        projectRoot   = $repoRoot
        schemaVersion = $reports[0].schemaVersion
        testFiles     = $testFiles
        thresholds    = $reports[0].thresholds
    }
    # ConvertTo-Json escapes < and >, so no source text can close the script element.
    $json = $joined | ConvertTo-Json -Depth 20 -Compress
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText((Join-Path $folder 'mutation-report.json'), $json, $utf8)
    $html = $template.Substring(0, $start + $marker.Length) + $json + $template.Substring($end)
    [System.IO.File]::WriteAllText((Join-Path $folder 'mutation-report.html'), $html, $utf8)
}

# --- Run ----------------------------------------------------------------------------
$runFolder = Join-Path $repoRoot ('StrykerOutput\' + (Get-Date -Format 'yyyy-MM-dd.HH-mm-ss'))
$results = @()
$reports = @()
$dropped = @()
$failed = @()
foreach ($pair in $pairs) {
    $outputFolder = Join-Path $runFolder $pair.Name
    $arguments = @('dotnet-stryker', '-f', $configFile, '-p', "$($pair.Name).csproj", '-O', $outputFolder)
    foreach ($testProject in $pair.TestProjects) {
        $arguments += '-tp', $testProject
    }
    if ($Concurrency) {
        $arguments += '-c', $Concurrency
    }

    Write-Host "=== $($pair.Name)" -ForegroundColor Cyan
    Push-Location $pair.Folder
    try {
        & dotnet @arguments | Tee-Object -Variable output | Out-Host
    } finally {
        Pop-Location
    }

    $reportFile = Join-Path $outputFolder 'reports\mutation-report.json'
    if (-not (Test-Path $reportFile)) {
        $failed += $pair.Name
        continue
    }
    $report = Read-Report $reportFile
    $reports += $report.Data
    $withoutFlips = @{}
    foreach ($status in $report.Counts.Keys) {
        $withoutFlips[$status] = $report.Counts[$status] - $report.Flips[$status]
    }
    $results += [pscustomobject][ordered]@{
        Project         = $pair.Name
        Mutants         = ($report.Counts.Values | Measure-Object -Sum).Sum
        Killed          = [int]$report.Counts['Killed']
        Survived        = [int]$report.Counts['Survived']
        NoCoverage      = [int]$report.Counts['NoCoverage']
        Timeout         = [int]$report.Counts['Timeout']
        CompileError    = [int]$report.Counts['CompileError']
        Score           = Get-Score $report.Counts
        'Without flips' = Get-Score $withoutFlips
    }
    $dropped += Get-DroppedMethods $output | Select-Object -Unique | ForEach-Object { "$($pair.Name) - $_" }
}

# --- Summary ------------------------------------------------------------------------
$results | Format-Table -AutoSize | Out-Host
if ($dropped) {
    Write-Host 'Methods dropped in safe mode, to be checked by hand:'
    $dropped | ForEach-Object { Write-Host "  $_" }
}
if ($reports) {
    $htmlTemplateFile = Join-Path $runFolder "$($results[0].Project)\reports\mutation-report.html"
    Write-JoinedReport $reports $htmlTemplateFile $runFolder
    Write-Host "Report of all projects: $(Join-Path $runFolder 'mutation-report.html')"
}
if ($failed) {
    Write-Host "No report, see the output above: $($failed -join ', ')" -ForegroundColor Red
    exit 1
}
