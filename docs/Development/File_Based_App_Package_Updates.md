# File-based app package updates

The NuGet package manager of Visual Studio lists only the packages of projects. The programs of `build` are not
projects, so the packages that only they take through `#:package` are missing there. Their updates are listed by this
recipe, run from the root of the repository.

In PowerShell:

```powershell
Get-ChildItem build -Recurse -Filter *.cs | Where-Object { $_.FullName -notlike '*\build\Shared\*' } |
    ForEach-Object { (dotnet package list --file $_.FullName --outdated --format json | Out-String | ConvertFrom-Json).projects.frameworks.topLevelPackages } |
    Sort-Object id -Unique | Format-Table id, requestedVersion, latestVersion
```

A new version goes into `build/Directory.Packages.props` by hand: `dotnet package update` rewrites the whole file in its
own layout.
