# PSScriptAnalyzer

PSScriptAnalyzer checks the PowerShell scripts of `build`; the analyzer report of
[Code_Analysis.md](Code_Analysis.md) lists its findings with the others. It runs in Windows PowerShell 5.1, the shell
of the scripts; the commands below start it from any shell, from the repository root.

## Install

Once for the user:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "Install-PackageProvider -Name NuGet -MinimumVersion 2.8.5.201 -Scope CurrentUser -Force"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Install-Module -Name PSScriptAnalyzer -RequiredVersion 1.25.0 -Repository PSGallery -Scope CurrentUser -Force"
```

Windows PowerShell installs a module through the NuGet provider; `-Force` answers the prompts, the one for the
untrusted PSGallery included.

Check:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "Get-Module -ListAvailable -Name PSScriptAnalyzer"
```

## Check the scripts

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "Invoke-ScriptAnalyzer -Path build -Recurse -Settings PSScriptAnalyzerSettings.psd1"
```

No output means no findings. The settings name the module of own rules by its path from the repository root, and
PSScriptAnalyzer looks for it from the current folder.

An error `Object reference not set to an instance of an object` from `UseCorrectCasing` is a race inside
PSScriptAnalyzer ([#1867](https://github.com/PowerShell/PSScriptAnalyzer/issues/1867)): run the command again.

## Rules

The default rules apply, and the formatting rules in the style of the scripts: an opening brace on the line of its
statement, `} else {`, four spaces, single spaces with no alignment. The indentation rule counts every bracket opened
on a line, so a block that opens inside brackets starts on a line of its own, a script block passed to a method goes
into a variable first, and a long sum is built with `+=`. Every function has help, and a string with nothing to expand
stands in single quotes.

Own rules check the rest of the style: two spaces before a comment that ends a line; a space between the name of a
function and its parameters; parameters in PascalCase, used and named as declared; help inside a function, at its
start; `$script:` when a function reads a variable of the script; a value with no `return`; two blank lines around a
function and the comment right above it.

A rule that does not fit is switched off in `ExcludeRules` of the settings, with a comment giving the reason.

## Version

The install recipe and the report name the same version; a guard test keeps them equal. To move to another version,
change both and run the install recipe.

## Editors

Visual Studio does not show the findings. The PowerShell extension of VS Code shows them while editing; by default
it reads the settings at the repository root.
