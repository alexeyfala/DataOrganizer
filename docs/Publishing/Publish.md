# Publishing Recipes

> **Before any Release / distributable build — regenerate third-party license notices.**
> Once per release is enough: the notices do not depend on the platform. Restore first so `project.assets.json` is
> current.
>
> ```powershell
> dotnet restore
> powershell -NoProfile -ExecutionPolicy Bypass -File build\gen-third-party-notices.ps1
> ```
>
> Check the console summary for `UNKNOWN` licenses and commit the updated `THIRD-PARTY-NOTICES.txt`.

> **Every recipe builds from scratch.** Its first command, `build/bin-obj-clean.ps1`, deletes the `bin` and `obj`
> folders of all projects; the installers take **Rebuild** in Visual Studio. Close Visual Studio before a recipe that
> runs in a terminal: it holds files in `bin` and creates `obj` again.

---

## Windows

### Installer (`.msi` + `.exe`)

In Visual Studio:

1\. Set **Release** or **Debug** mode.

2\. Rebuild the **Setup** project → produces the `*.msi` file.

3\. Rebuild the **Bundle** project → produces the `*.exe` file.

In a terminal, without Visual Studio, the same two builds take one command each. Open the terminal in the
`src\Setup` project for the `*.msi` file alone:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ..\..\build\bin-obj-clean.ps1
dotnet build -c:Release
```

Or open it in the `src\Bundle` project for the `*.exe` file together with a fresh `*.msi` file:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ..\..\build\bin-obj-clean.ps1
dotnet build -c:Release
```

For a Debug build, use `-c:Debug` in either command.

Either build opens `artifacts\` with its file selected.

### Updating the .NET runtime in the bundle

The bundle embeds the installer of the .NET Runtime, `dotnet-runtime-<version>-win-x64.exe`. Its build
takes the file from `artifacts\` and downloads it from Microsoft when it is not there. Either way the
file must match the checksum of the project, or the build fails.

For a new patch of the .NET the application targets, run this script in PowerShell at the repository root. It
writes the version of the latest patch and the checksum of its x64 Windows installer into
`src\Bundle\Bundle.wixproj` (`DotNetVersion`, `DotNetInstallerSha512`), or changes nothing when the bundle has that
patch already. Check the diff and commit it:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build\update-dotnet-runtime.ps1
```

The next build of the bundle brings the new installer. The old one in `artifacts\` may be deleted.
The installer may also be put there by hand: the page of that .NET version at
<https://dotnet.microsoft.com/en-us/download/dotnet> has it as the x64 Windows installer of the .NET Runtime.

### Portable — Release

Open a terminal in the `DataOrganizer.Desktop` project.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ..\..\build\bin-obj-clean.ps1
dotnet publish -c:Release -p:PublishSingleFile=true -r:win-x64 --self-contained true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugSymbols=false -verbosity:diag -p:PublishDir="..\..\artifacts"
$name = (dotnet msbuild DataOrganizer.Desktop.csproj -getProperty:PortableName -p:RuntimeIdentifier=win-x64 -p:Configuration=Release).Trim()
Compress-Archive -Path "..\..\artifacts\$name.exe","..\..\artifacts\LICENSE","..\..\artifacts\NOTICE","..\..\artifacts\THIRD-PARTY-NOTICES.txt" -DestinationPath "..\..\artifacts\$name.zip" -Force
Remove-Item "..\..\artifacts\$name.exe","..\..\artifacts\LICENSE","..\..\artifacts\NOTICE","..\..\artifacts\THIRD-PARTY-NOTICES.txt"
explorer "/select,$(Resolve-Path ..\..\artifacts\$name.zip)"
```

### Portable — Debug

Open a terminal in the `DataOrganizer.Desktop` project.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ..\..\build\bin-obj-clean.ps1
dotnet publish -c:Debug -p:PublishSingleFile=true -r:win-x64 --self-contained true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugSymbols=false -verbosity:diag -p:PublishDir="..\..\artifacts"
$name = (dotnet msbuild DataOrganizer.Desktop.csproj -getProperty:PortableName -p:RuntimeIdentifier=win-x64 -p:Configuration=Debug).Trim()
Compress-Archive -Path "..\..\artifacts\$name.exe","..\..\artifacts\LICENSE","..\..\artifacts\NOTICE","..\..\artifacts\THIRD-PARTY-NOTICES.txt" -DestinationPath "..\..\artifacts\$name.zip" -Force
Remove-Item "..\..\artifacts\$name.exe","..\..\artifacts\LICENSE","..\..\artifacts\NOTICE","..\..\artifacts\THIRD-PARTY-NOTICES.txt"
explorer "/select,$(Resolve-Path ..\..\artifacts\$name.zip)"
```

---

## Linux

An archive made on Windows carries no execute bit: make the unpacked file executable on Linux.

```bash
chmod +x DataOrganizer-*
```

### Portable — Release

Open a terminal in the `DataOrganizer.Desktop` project.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ..\..\build\bin-obj-clean.ps1
dotnet publish -c:Release -p:PublishSingleFile=true -r:linux-x64 --self-contained true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugSymbols=false -verbosity:diag -p:PublishDir="..\..\artifacts"
$name = (dotnet msbuild DataOrganizer.Desktop.csproj -getProperty:PortableName -p:RuntimeIdentifier=linux-x64 -p:Configuration=Release).Trim()
tar -czf "../../artifacts/$name.tar.gz" -C ../../artifacts "$name" LICENSE NOTICE THIRD-PARTY-NOTICES.txt
Remove-Item "../../artifacts/$name","../../artifacts/LICENSE","../../artifacts/NOTICE","../../artifacts/THIRD-PARTY-NOTICES.txt"
explorer "/select,$(Resolve-Path ..\..\artifacts\$name.tar.gz)"
```

### Portable — Debug

Open a terminal in the `DataOrganizer.Desktop` project.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ..\..\build\bin-obj-clean.ps1
dotnet publish -c:Debug -p:PublishSingleFile=true -r:linux-x64 --self-contained true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugSymbols=false -verbosity:diag -p:PublishDir="..\..\artifacts"
$name = (dotnet msbuild DataOrganizer.Desktop.csproj -getProperty:PortableName -p:RuntimeIdentifier=linux-x64 -p:Configuration=Debug).Trim()
tar -czf "../../artifacts/$name.tar.gz" -C ../../artifacts "$name" LICENSE NOTICE THIRD-PARTY-NOTICES.txt
Remove-Item "../../artifacts/$name","../../artifacts/LICENSE","../../artifacts/NOTICE","../../artifacts/THIRD-PARTY-NOTICES.txt"
explorer "/select,$(Resolve-Path ..\..\artifacts\$name.tar.gz)"
```

### Native installers — `.deb` / `.rpm` / AppImage / Flatpak (PupNet)

A separate staged workflow that runs in WSL/Ubuntu. Follow the stages in order:

- [Stage 1 — Prepare the Linux build environment (WSL)](PupNet_Instructions/1_Setup.md)
- [Stage 2 — Build Linux packages](PupNet_Instructions/2_Build.md)

---

## macOS

Three output formats: a `.dmg` (recommended for end users — drag-to-Applications, uninstall by dragging to Trash), a `.pkg` installer, and a portable `.zip` (the `.app` bundle archived as-is — no installer, runs from anywhere).

The recipes publish one universal app for Intel and Apple Silicon Macs, Release and Debug alike, so a package can go to a tester with either Mac; a build in VS Code or with `dotnet build` is for the Mac it runs on only. The `codesign --verify` line of a recipe checks the signature of the app: an Apple Silicon Mac does not start code without one.

The recipes need PowerShell (`pwsh`). Install it once as a .NET global tool:

```bash
dotnet tool install --global PowerShell
pwsh --version
```

> PowerShell 7.7.0 as a global tool crashes on macOS ([#28392](https://github.com/PowerShell/PowerShell/issues/28392)).
> Until it is fixed, remove it and install the `.pkg` of the
> [latest release](https://github.com/PowerShell/PowerShell/releases/latest): `osx-x64` for Intel, `osx-arm64` for
> Apple Silicon.
>
> ```bash
> dotnet tool uninstall --global PowerShell
> ```

> The `rm -rf bin` step at the end of a recipe is required, not just cleanup: the build leaves a copy of `DataOrganizer.app` under
> `bin`, which macOS LaunchServices may register instead of the copy installed into `/Applications`. Until
> `bin` is removed the installed app is not discoverable in Finder/Launchpad and cannot be uninstalled by
> dragging it to Trash.

### `.dmg` — Release

Open a terminal in macOS.

```bash
cd src/DataOrganizer.MacOS && \
pwsh ../../build/bin-obj-clean.ps1 && \
dotnet publish -c:Release -p:CreatePackage=false -verbosity:diag && \
NAME=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:MacInstallerName -p:Configuration=Release) && \
TFM=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:TargetFramework) && \
cd ../.. && \
mkdir -p artifacts/dmg-staging && \
cp -R "src/DataOrganizer.MacOS/bin/Release/$TFM/DataOrganizer.app" artifacts/dmg-staging/ && \
codesign --verify --deep --strict --verbose=2 artifacts/dmg-staging/DataOrganizer.app && \
ln -s /Applications artifacts/dmg-staging/Applications && \
hdiutil create -volname "Data Organizer" -srcfolder artifacts/dmg-staging -ov -format UDZO "artifacts/$NAME.dmg" && \
rm -rf artifacts/dmg-staging && \
rm -rf src/DataOrganizer.MacOS/bin && \
open -R "artifacts/$NAME.dmg"
```

### `.dmg` — Debug

Open a terminal in macOS.

```bash
cd src/DataOrganizer.MacOS && \
pwsh ../../build/bin-obj-clean.ps1 && \
dotnet publish -c:Debug -p:CreatePackage=false -verbosity:diag && \
NAME=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:MacInstallerName -p:Configuration=Debug) && \
TFM=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:TargetFramework) && \
cd ../.. && \
mkdir -p artifacts/dmg-staging && \
cp -R "src/DataOrganizer.MacOS/bin/Debug/$TFM/DataOrganizer.app" artifacts/dmg-staging/ && \
codesign --verify --deep --strict --verbose=2 artifacts/dmg-staging/DataOrganizer.app && \
ln -s /Applications artifacts/dmg-staging/Applications && \
hdiutil create -volname "Data Organizer" -srcfolder artifacts/dmg-staging -ov -format UDZO "artifacts/$NAME.dmg" && \
rm -rf artifacts/dmg-staging && \
rm -rf src/DataOrganizer.MacOS/bin && \
open -R "artifacts/$NAME.dmg"
```

### `.pkg` — Release

Open a terminal in macOS.

```bash
cd src/DataOrganizer.MacOS && \
pwsh ../../build/bin-obj-clean.ps1 && \
NAME=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:MacInstallerName -p:Configuration=Release) && \
TFM=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:TargetFramework) && \
dotnet publish -c:Release -verbosity:diag -p:PublishDir="../../artifacts" -p:PkgPackagePath="../../artifacts/$NAME.pkg" && \
codesign --verify --deep --strict --verbose=2 "bin/Release/$TFM/DataOrganizer.app" && \
rm -rf bin && \
open -R "../../artifacts/$NAME.pkg"
```

### `.pkg` — Debug

Open a terminal in macOS.

```bash
cd src/DataOrganizer.MacOS && \
pwsh ../../build/bin-obj-clean.ps1 && \
NAME=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:MacInstallerName -p:Configuration=Debug) && \
TFM=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:TargetFramework) && \
dotnet publish -c:Debug -verbosity:diag -p:PublishDir="../../artifacts" -p:PkgPackagePath="../../artifacts/$NAME.pkg" && \
codesign --verify --deep --strict --verbose=2 "bin/Debug/$TFM/DataOrganizer.app" && \
rm -rf bin && \
open -R "../../artifacts/$NAME.pkg"
```

### Portable (`.zip`) — Release

Open a terminal in macOS.

```bash
cd src/DataOrganizer.MacOS && \
pwsh ../../build/bin-obj-clean.ps1 && \
dotnet publish -c:Release -p:CreatePackage=false -verbosity:diag && \
NAME=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:MacPortableName -p:Configuration=Release) && \
TFM=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:TargetFramework) && \
cd ../.. && \
mkdir -p artifacts && \
codesign --verify --deep --strict --verbose=2 "src/DataOrganizer.MacOS/bin/Release/$TFM/DataOrganizer.app" && \
ditto -c -k --keepParent "src/DataOrganizer.MacOS/bin/Release/$TFM/DataOrganizer.app" "artifacts/$NAME.zip" && \
rm -rf src/DataOrganizer.MacOS/bin && \
open -R "artifacts/$NAME.zip"
```

### Portable (`.zip`) — Debug

Open a terminal in macOS.

```bash
cd src/DataOrganizer.MacOS && \
pwsh ../../build/bin-obj-clean.ps1 && \
dotnet publish -c:Debug -p:CreatePackage=false -verbosity:diag && \
NAME=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:MacPortableName -p:Configuration=Debug) && \
TFM=$(dotnet msbuild DataOrganizer.MacOS.csproj -getProperty:TargetFramework) && \
cd ../.. && \
mkdir -p artifacts && \
codesign --verify --deep --strict --verbose=2 "src/DataOrganizer.MacOS/bin/Debug/$TFM/DataOrganizer.app" && \
ditto -c -k --keepParent "src/DataOrganizer.MacOS/bin/Debug/$TFM/DataOrganizer.app" "artifacts/$NAME.zip" && \
rm -rf src/DataOrganizer.MacOS/bin && \
open -R "artifacts/$NAME.zip"
```

### Second instance

Opening `DataOrganizer.app` again from Finder, the Dock or with plain `open` only brings the running instance to the front: LaunchServices keeps one instance per app. `open -n` starts another one; its window title carries the instance number, such as `Data Organizer (2)`.

Open a terminal in macOS.

```bash
open -n DataOrganizer.app
```
