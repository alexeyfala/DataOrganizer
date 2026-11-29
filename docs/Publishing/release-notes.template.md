## Data Organizer {version}

<!-- 2–4 plain-language highlights of what changed in this release. -->

### Downloads

| Platform | Installer | Portable |
|---|---|---|
| Windows (x64) | `DataOrganizer-{version}-win-x64-setup.exe` (includes the .NET runtime) or `DataOrganizer-{version}-win-x64.msi` (needs the .NET 11 Runtime) | `DataOrganizer-{version}-win-x64-portable.zip` |
| Linux (x64) | `dataorganizer_{version}-1_amd64.deb` | `DataOrganizer-{version}-1.x86_64.AppImage` |
| macOS (Intel and Apple Silicon) | `DataOrganizer-{version}-osx-universal.dmg` | `DataOrganizer-{version}-osx-universal-portable.zip` |

The portable builds and the Linux and macOS packages are self-contained — the .NET runtime is bundled, no separate install required. The Windows `-setup.exe` installs the [.NET 11 Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/11.0) when it is missing; the `.msi` needs it installed first.
(The `-1` in the Linux file names is the package revision; bump it when re-packaging the same version.)

### Install & run

**Windows** — run the `-setup.exe`: it installs the .NET 11 Runtime when it is missing, and **Options** chooses between all users and just you. The `.msi` needs the runtime installed first. Or unzip the portable archive and launch `DataOrganizer.exe`. The build is unsigned, so SmartScreen may warn: *More info → Run anyway*.

**Linux** — `.deb`: `sudo apt install ./dataorganizer_{version}-1_amd64.deb`. AppImage: `chmod +x DataOrganizer-{version}-1.x86_64.AppImage` then run it (on hosts without `libfuse2`, add `--appimage-extract-and-run`).

**macOS** — the app is not signed or notarized, so Gatekeeper blocks it on first launch. Try to open the app once, then click **Open Anyway** in **System Settings → Privacy & Security**, or clear the quarantine flag: `xattr -dr com.apple.quarantine DataOrganizer.app`. From the `.dmg`: drag the app to Applications. Portable: unzip and run the `.app`. One app runs natively on Intel and Apple Silicon Macs.

### Notes

- Windows and Linux: x64 only.
- `*.sha256.txt` files are provided for the Linux packages to verify downloads. Each holds the checksum alone: `echo "$(cat dataorganizer_{version}-1_amd64.deb.sha256.txt)  dataorganizer_{version}-1_amd64.deb" | sha256sum -c`.
