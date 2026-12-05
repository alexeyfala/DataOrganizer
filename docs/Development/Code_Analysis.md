# Code analysis

## Levels of the rules

- Levels live in [`.editorconfig`](../../.editorconfig), section `[*.cs]`; the tests and the EF Core migrations have
  their own sections. A rule that does not fit is switched off there with a reason, never suppressed in the code.
- .NET analyzers: the `Recommended` mode (`AnalysisMode` in `Directory.Build.props`); every security rule is on
  (`AnalysisModeSecurity`).
- Code style (IDE) and NUnit style: every rule is a warning through the category `Style`.
- Roslynator: every rule is a warning, except the hidden ones listed as `silent`; another hidden rule that fires is
  fixed in the code or added to that list.
- StyleCop: every rule is a warning; its subsection also sets the options of the rules.
- Banned API: a call to an API listed in a `BannedSymbols.txt` is a warning (RS0030), with no exception in the code.
  The list in the root holds the bans of every project, `src/BannedSymbols.txt` those of the application.

## Report

All findings, hints included, grouped by rule; the code is not changed. The report runs on Windows only, where every
project of the solution builds; its findings do not depend on the machine. The recipes run from the root of the
repository; a saved report goes to `Analyzers`, ignored by git.

To the screen:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1
```

To a file:

```powershell
New-Item -ItemType Directory -Force Analyzers | Out-Null
$report = "Analyzers\report-$(Get-Date -Format yyyy-MM-dd_HH-mm).txt"
powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1 | Set-Content -Encoding utf8 $report
explorer.exe "/select,$((Resolve-Path $report).Path)"
```
