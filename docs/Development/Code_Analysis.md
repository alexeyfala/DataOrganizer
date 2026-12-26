# Code analysis

## Levels of the rules

- Levels live in [`.editorconfig`](../../.editorconfig), section `[*.cs]`; the tests and the EF Core migrations have
  their own sections. A rule that does not fit is switched off there with a reason, never suppressed in the code. The
  rules whose findings lie outside the C# files take their levels from [`.globalconfig`](../../.globalconfig).
- .NET analyzers: every rule is a warning (`AnalysisMode` `All` in `Directory.Build.props`).
- Code style (IDE) and NUnit style: every rule is a warning through the category `Style`; a rule of another category
  has a line of its own.
- Roslynator: every rule the package enables is a warning, except the hidden ones listed as `silent`; another hidden
  rule that fires is fixed in the code or added to that list.
- StyleCop: every rule the package enables is a warning; its subsection sets the options of the rules.
- Banned API: a call to a banned API is a warning, with no exception in the code.
- Threading (VSTHRD): the rules keep their default levels.
- SharpSource: the rules keep the levels of the package; its subsection switches off those that do not fit, with
  reasons.
- A rule is off when a rule of another analyzer that stays on reports every case it reports; where each of two rules
  catches cases of its own, both stay on and such a defect is reported twice. The compiler warnings stay on: they
  also check generated code.

## Report

To the screen:

```shell
dotnet build/Development/Analysis/run-analyzers.cs
dotnet build/Development/Analysis/report-analyzers.cs
```

To a text file:

```powershell
dotnet build/Development/Analysis/run-analyzers.cs
$run = (Get-ChildItem Analyzers -Directory | Sort-Object Name | Select-Object -Last 1).FullName
dotnet build/Development/Analysis/report-analyzers.cs | Set-Content -Encoding utf8 "$run\report.txt"
explorer.exe "/select,$run\report.txt"
```

To a Markdown file in Visual Studio:

```powershell
dotnet build/Development/Analysis/run-analyzers.cs
dotnet build/Development/Analysis/gen-analyzer-report.cs
$run = (Get-ChildItem Analyzers -Directory | Sort-Object Name | Select-Object -Last 1).FullName
$devenv = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property productPath
& $devenv /Edit "$run\report.md"
```

Every report reads the latest run, so a second one needs no new run.

## Rules and guards

To a Markdown file in Visual Studio:

```powershell
dotnet build/Development/Analysis/gen-rules-and-guards-report.cs
$devenv = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property productPath
& $devenv /Edit "$PWD\Analyzers\rules-and-guards.md"
```
