# Application icon

The icon is drawn once, in `src/DataOrganizer.UI/Assets/Logo.svg`. `build/Development/gen-app-icons.cs` makes the
icon files of Windows, Linux and macOS from it; they are kept in git, and a guard test fails when they were made from
another SVG.

## Changing the icon

Put the new drawing in place of `Logo.svg`, then run the recipe from the root of the repository. Before the generator,
it gives the SVG the CRLF line ends that git checks it out with: the generator takes no others. The files are made on
Windows: on macOS SkiaSharp draws the edges of the shapes slightly differently, and all three files would change with
no visible difference.

In PowerShell:

```powershell
$svg = (Resolve-Path src\DataOrganizer.UI\Assets\Logo.svg).Path
[IO.File]::WriteAllText($svg, ([IO.File]::ReadAllText($svg) -replace "\r?\n", "`r`n"))
dotnet build/Development/gen-app-icons.cs
dotnet test DataOrganizerApp.Tests.slnf
```
