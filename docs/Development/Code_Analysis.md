# Code analysis

The build runs the .NET, NUnit, Roslynator and StyleCop analyzers; a change adds no warning.

## Levels of the rules

- Levels live in [`.editorconfig`](../../.editorconfig), section `[*.cs]`. A rule that does not fit is switched off
  there, never suppressed in the code. The tests and the EF Core migrations have their own sections at the end.
- .NET analyzers: the `Recommended` mode (`AnalysisMode` in `Directory.Build.props`), which reports more rules.
- Code style (IDE) and NUnit style: every rule is a warning through the category `Style`, except those switched off
  with a reason.
- Roslynator: every rule is a warning, except the hidden ones listed as `silent`. Another hidden rule that fires is
  fixed in the code or added to that list.
- StyleCop: every rule is a warning, except those switched off with a reason. The same subsection sets how the rules
  check, such as the documentation of non-public members.

## Report

All findings, hints included, grouped by rule: its count and message, then the places. The build gives the warnings,
`dotnet format` the hints and the style rules the build skips; the code is not changed.

The recipes run from the root of the repository. A saved report goes to `Analyzers/report-<date>_<time>.txt`, ignored
by git; the newest comes last, and the file manager selects it. The script checks every platform by default;
`-Platform` limits it to one, which takes about a third of the time.

### Windows

Windows only, to the screen:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1 -Platform Windows
```

Windows only, to a file:

```powershell
New-Item -ItemType Directory -Force Analyzers | Out-Null
$report = "Analyzers\report-$(Get-Date -Format yyyy-MM-dd_HH-mm).txt"
powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1 -Platform Windows | Set-Content -Encoding utf8 $report
explorer.exe "/select,$((Resolve-Path $report).Path)"
```

All platforms, to the screen:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1
```

All platforms, to a file:

```powershell
New-Item -ItemType Directory -Force Analyzers | Out-Null
$report = "Analyzers\report-$(Get-Date -Format yyyy-MM-dd_HH-mm).txt"
powershell -NoProfile -ExecutionPolicy Bypass -File build\report-analyzers.ps1 | Set-Content -Encoding utf8 $report
explorer.exe "/select,$((Resolve-Path $report).Path)"
```

### Linux

To the screen:

```bash
pwsh -NoProfile -File build/report-analyzers.ps1
```

To a file; the file manager selects it through `org.freedesktop.FileManager1`, and the path of the repository must
hold no spaces:

```bash
mkdir -p Analyzers
report="Analyzers/report-$(date +%Y-%m-%d_%H-%M).txt"
pwsh -NoProfile -File build/report-analyzers.ps1 > "$report"
dbus-send --session --dest=org.freedesktop.FileManager1 --type=method_call /org/freedesktop/FileManager1 org.freedesktop.FileManager1.ShowItems array:string:"file://$PWD/$report" string:
```

### macOS

To the screen:

```bash
pwsh -NoProfile -File build/report-analyzers.ps1
```

To a file:

```bash
mkdir -p Analyzers
report="Analyzers/report-$(date +%Y-%m-%d_%H-%M).txt"
pwsh -NoProfile -File build/report-analyzers.ps1 > "$report"
open -R "$report"
```
