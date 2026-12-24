# Publishing Recipes

> **Before any Release / distributable build — regenerate third-party license notices.**
> Once per release is enough: the notices do not depend on the platform. Restore first so `project.assets.json` is
> current.
>
> ```shell
> dotnet restore
> dotnet build/Publishing/gen-third-party-notices.cs
> ```
>
> Check the console summary for `UNKNOWN` licenses and commit the updated `THIRD-PARTY-NOTICES.txt`.

> **Every recipe builds from scratch.** Its first command, `build/Publishing/bin-obj-clean.cs`, deletes the `bin` and
> `obj` folders of all projects; the installers take **Rebuild** in Visual Studio. Close Visual Studio before a recipe
> that runs in a terminal: it holds files in `bin` and creates `obj` again.

> **Run the recipes in a terminal in the root folder of the repository.** No recipe changes the folder. A build leaves
> its package in `artifacts` and shows it there.

---

## Windows

### Installer (`.msi` + `.exe`)

In Visual Studio:

1\. Set **Release** or **Debug** mode.

2\. Rebuild the **Setup** project → produces the `*.msi` file.

3\. Rebuild the **Bundle** project → produces the `*.exe` file.

In a terminal, without Visual Studio, the same two builds take one command each. For the `*.msi` file
alone:

```shell
dotnet build/Publishing/bin-obj-clean.cs
dotnet build src/Setup/Setup.wixproj -c:Release
```

For the `*.exe` file together with a fresh `*.msi` file:

```shell
dotnet build/Publishing/bin-obj-clean.cs
dotnet build src/Bundle/Bundle.wixproj -c:Release
```

For a Debug build, use `-c:Debug` in either command.

### Updating the .NET runtime in the bundle

The bundle embeds the installer of the .NET Runtime, `dotnet-runtime-<version>-win-x64.exe`. Its build
takes the file from `artifacts\` and downloads it from Microsoft when it is not there. Either way the
file must match the checksum of the project, or the build fails.

For a new patch of the .NET the application targets:

```shell
dotnet build/Publishing/update-dotnet-runtime.cs
```

Check the diff and commit it. The next build of the bundle brings the new installer. The old one in
`artifacts\` may be deleted. The installer may also be put there by hand: the page of that .NET version at
<https://dotnet.microsoft.com/en-us/download/dotnet> has it as the x64 Windows installer of the .NET Runtime.

### Portable — Release

```shell
dotnet build/Publishing/bin-obj-clean.cs
dotnet build/Publishing/Packaging/delete-package.cs -- --package WindowsPortable --configuration Release
dotnet publish src/DataOrganizer.Desktop/DataOrganizer.Desktop.csproj -c:Release -p:PublishSingleFile=true -r:win-x64 --self-contained true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugSymbols=false -verbosity:diag
dotnet build/Publishing/Packaging/pack-portable-win.cs -- --configuration Release
dotnet build/Publishing/Packaging/reveal-package.cs -- --package WindowsPortable --configuration Release
```

### Portable — Debug

```shell
dotnet build/Publishing/bin-obj-clean.cs
dotnet build/Publishing/Packaging/delete-package.cs -- --package WindowsPortable --configuration Debug
dotnet publish src/DataOrganizer.Desktop/DataOrganizer.Desktop.csproj -c:Debug -p:PublishSingleFile=true -r:win-x64 --self-contained true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugSymbols=false -verbosity:diag
dotnet build/Publishing/Packaging/pack-portable-win.cs -- --configuration Debug
dotnet build/Publishing/Packaging/reveal-package.cs -- --package WindowsPortable --configuration Debug
```

---

## Linux

The application in the archive may run at once, even when the archive was made on Windows: unpack it with `tar -xzf` and
start the file.

### Portable — Release

```shell
dotnet build/Publishing/bin-obj-clean.cs
dotnet build/Publishing/Packaging/delete-package.cs -- --package LinuxPortable --configuration Release
dotnet publish src/DataOrganizer.Desktop/DataOrganizer.Desktop.csproj -c:Release -p:PublishSingleFile=true -r:linux-x64 --self-contained true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugSymbols=false -verbosity:diag
dotnet build/Publishing/Packaging/pack-portable-linux.cs -- --configuration Release
dotnet build/Publishing/Packaging/reveal-package.cs -- --package LinuxPortable --configuration Release
```

### Portable — Debug

```shell
dotnet build/Publishing/bin-obj-clean.cs
dotnet build/Publishing/Packaging/delete-package.cs -- --package LinuxPortable --configuration Debug
dotnet publish src/DataOrganizer.Desktop/DataOrganizer.Desktop.csproj -c:Debug -p:PublishSingleFile=true -r:linux-x64 --self-contained true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugSymbols=false -verbosity:diag
dotnet build/Publishing/Packaging/pack-portable-linux.cs -- --configuration Debug
dotnet build/Publishing/Packaging/reveal-package.cs -- --package LinuxPortable --configuration Debug
```

### Native installers — `.deb` / `.rpm` / AppImage / Flatpak (PupNet)

A separate staged workflow that runs in WSL/Ubuntu. Follow the stages in order:

- [Stage 1 — Prepare the Linux build environment (WSL)](PupNet_Instructions/1_Setup.md)
- [Stage 2 — Build Linux packages](PupNet_Instructions/2_Build.md)

---

## macOS

Three output formats: a `.dmg` (recommended for end users — drag-to-Applications, uninstall by dragging to Trash), a `.pkg` installer, and a portable `.zip` (the `.app` bundle archived as-is — no installer, runs from anywhere).

The recipes publish one universal app for Intel and Apple Silicon Macs, Release and Debug alike, so a package can go to a tester with either Mac; a build in VS Code or with `dotnet build` is for the Mac it runs on only. The `verify-app-signature.cs` line of a recipe checks the signature of the app: an Apple Silicon Mac does not start code without one.

> The second `bin-obj-clean.cs` of a recipe is required, not just cleanup: the build leaves a copy of `DataOrganizer.app` under
> `bin`, which macOS LaunchServices may register instead of the copy installed into `/Applications`. Until
> `bin` is removed the installed app is not discoverable in Finder/Launchpad and cannot be uninstalled by
> dragging it to Trash.

### `.dmg` — Release

```bash
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/delete-package.cs -- --package MacDmg --configuration Release && \
dotnet publish src/DataOrganizer.MacOS/DataOrganizer.MacOS.csproj -c:Release -p:CreatePackage=false -verbosity:diag && \
dotnet build/Publishing/Packaging/verify-app-signature.cs -- --configuration Release && \
dotnet build/Publishing/Packaging/pack-dmg.cs -- --configuration Release && \
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/reveal-package.cs -- --package MacDmg --configuration Release
```

### `.dmg` — Debug

```bash
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/delete-package.cs -- --package MacDmg --configuration Debug && \
dotnet publish src/DataOrganizer.MacOS/DataOrganizer.MacOS.csproj -c:Debug -p:CreatePackage=false -verbosity:diag && \
dotnet build/Publishing/Packaging/verify-app-signature.cs -- --configuration Debug && \
dotnet build/Publishing/Packaging/pack-dmg.cs -- --configuration Debug && \
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/reveal-package.cs -- --package MacDmg --configuration Debug
```

### `.pkg` — Release

```bash
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/delete-package.cs -- --package MacPkg --configuration Release && \
dotnet publish src/DataOrganizer.MacOS/DataOrganizer.MacOS.csproj -c:Release -verbosity:diag && \
dotnet build/Publishing/Packaging/verify-app-signature.cs -- --configuration Release && \
dotnet build/Publishing/Packaging/pack-pkg.cs -- --configuration Release && \
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/reveal-package.cs -- --package MacPkg --configuration Release
```

### `.pkg` — Debug

```bash
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/delete-package.cs -- --package MacPkg --configuration Debug && \
dotnet publish src/DataOrganizer.MacOS/DataOrganizer.MacOS.csproj -c:Debug -verbosity:diag && \
dotnet build/Publishing/Packaging/verify-app-signature.cs -- --configuration Debug && \
dotnet build/Publishing/Packaging/pack-pkg.cs -- --configuration Debug && \
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/reveal-package.cs -- --package MacPkg --configuration Debug
```

### Portable (`.zip`) — Release

```bash
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/delete-package.cs -- --package MacPortable --configuration Release && \
dotnet publish src/DataOrganizer.MacOS/DataOrganizer.MacOS.csproj -c:Release -p:CreatePackage=false -verbosity:diag && \
dotnet build/Publishing/Packaging/verify-app-signature.cs -- --configuration Release && \
dotnet build/Publishing/Packaging/pack-portable-macos.cs -- --configuration Release && \
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/reveal-package.cs -- --package MacPortable --configuration Release
```

### Portable (`.zip`) — Debug

```bash
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/delete-package.cs -- --package MacPortable --configuration Debug && \
dotnet publish src/DataOrganizer.MacOS/DataOrganizer.MacOS.csproj -c:Debug -p:CreatePackage=false -verbosity:diag && \
dotnet build/Publishing/Packaging/verify-app-signature.cs -- --configuration Debug && \
dotnet build/Publishing/Packaging/pack-portable-macos.cs -- --configuration Debug && \
dotnet build/Publishing/bin-obj-clean.cs && \
dotnet build/Publishing/Packaging/reveal-package.cs -- --package MacPortable --configuration Debug
```

### Second instance

Opening `DataOrganizer.app` again from Finder, the Dock or with plain `open` only brings the running instance to the front: LaunchServices keeps one instance per app. `open -n` starts another one; its window title carries the instance number, such as `Data Organizer (2)`.

In the folder that holds the app:

```bash
open -n DataOrganizer.app
```
