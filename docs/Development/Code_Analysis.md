# Code analysis

## Levels of the rules

- Levels live in [`.editorconfig`](../../.editorconfig), section `[*.cs]`; the tests and the EF Core migrations have
  their own sections. A rule that does not fit is switched off there with a reason, never suppressed in the code. The
  rules whose findings lie outside the C# files take their levels from [`.globalconfig`](../../.globalconfig).
- .NET analyzers: every rule is a warning (`AnalysisMode` `All` in `Directory.Build.props`).
- Code style (IDE) and NUnit style: every rule is a warning through the category `Style`.
- Roslynator: every rule the package enables is a warning, except the hidden ones listed as `silent`; another hidden
  rule that fires is fixed in the code or added to that list.
- StyleCop: every rule the package enables is a warning; its subsection sets the options of the rules.
- Banned API: a call to a banned API is a warning, with no exception in the code.
- Threading (VSTHRD): the rules keep their default levels.
- SharpSource: the rules keep the levels of the package; its subsection switches off those that do not fit, with
  reasons.
- PowerShell scripts of `build` (PSScriptAnalyzer): the default rules, the formatting rules and own rules, see
  [PSScriptAnalyzer.md](PSScriptAnalyzer.md).
- A rule is off when a rule of another analyzer that stays on reports every case it reports; where each of two rules
  catches cases of its own, both stay on and such a defect is reported twice. The compiler warnings stay on: they
  also check generated code.

## Report

All findings, hints included, grouped by rule; the code is not changed. The report runs on Windows only, where every
project of the solution builds; its findings do not depend on the machine. The recipes run from the root of the
repository; a saved report goes to `Analyzers`, ignored by git. The report needs PSScriptAnalyzer, installed by
[PSScriptAnalyzer.md](PSScriptAnalyzer.md).

To the screen:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1
```

To a text file:

```powershell
New-Item -ItemType Directory -Force Analyzers | Out-Null
$report = "Analyzers\report-$(Get-Date -Format yyyy-MM-dd_HH-mm).txt"
powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1 | Set-Content -Encoding utf8 $report
explorer.exe "/select,$((Resolve-Path $report).Path)"
```

To a Markdown file in Visual Studio:

```powershell
New-Item -ItemType Directory -Force Analyzers | Out-Null
$report = "Analyzers\report-$(Get-Date -Format yyyy-MM-dd_HH-mm).md"
powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1 -Markdown | Set-Content -Encoding utf8 $report
$devenv = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property productPath
& $devenv /Edit (Resolve-Path $report).Path
```
