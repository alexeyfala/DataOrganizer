# PSScriptAnalyzer

PSScriptAnalyzer checks the PowerShell scripts of `build`. It runs in Windows PowerShell 5.1, the shell of the
scripts; the commands below start it from any shell, from the repository root.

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

No output means no findings.

## Rules

The default rules apply. A rule that does not fit is switched off in `ExcludeRules` of the settings, with a comment
giving the reason.

## Editors

Visual Studio does not show the findings. The PowerShell extension of VS Code shows them while editing; by default
it reads the settings at the repository root.
