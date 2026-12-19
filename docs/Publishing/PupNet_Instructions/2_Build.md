# Stage 2 — Build Linux packages

> **Prerequisite:** Stage 1. Builds run in WSL (Ubuntu) and need internet access (`dotnet publish` pulls the `linux-x64` runtime and NuGet packages).

---

## Linux package formats PupNet can build

| `-k` | Output | Target | Conf section | One-time tooling (WSL) |
|---|---|---|---|---|
| `deb` | `.deb` | Debian / Ubuntu / Mint | `# DEBIAN OPTIONS` | — |
| `rpm` | `.rpm` | Fedora / RHEL / openSUSE | `# RPM OPTIONS` | `rpmbuild` |
| `appimage` | `.AppImage` | single portable file, any distro | `# APPIMAGE OPTIONS` | `appimagetool` + type2 runtime |
| `flatpak` | `.flatpak` | sandboxed, Flathub / any distro | `# FLATPAK OPTIONS` | `flatpak` + `flatpak-builder` + runtimes |
| `zip` | `.zip` | portable archive | `# ZIP OPTIONS` | — |

---

## Build recipes

Copy each block whole. Close Visual Studio first, as for every recipe of [Publish.md](../Publish.md).

`[1]` in `--app-version "$(dataorg_ver)[1]"` is the package revision: bump it to re-package the same version. `--verbose` shows why a build fails; the first build of each kind takes longer.

> **Debug:** add `-c Debug` to `pupnet` (it builds Release by default, whatever Visual Studio selects); the package gets `.Debug` in its `AppId` and installs beside the Release one.

### Debian (.deb)

```bash
cd "$DATAORG_REPO" && \
dotnet build/Publishing/bin-obj-clean.cs && \
pupnet build/app.pupnet.conf -r linux-x64 -k deb -y --app-version "$(dataorg_ver)[1]" && \
rm -rf artifacts/Artifacts.Deb.amd64 && \
ls -la artifacts/*.deb
```

> **WSL1 with Ubuntu 26.04.** `dpkg-deb` needs the `tar` of Ubuntu 24.04 that Stage 1 step 6 put on `PATH`; without it, it fails with `tar: ./opt/…: Cannot stat: Function not implemented`.

### RPM (.rpm)

One-time: `sudo apt install -y rpm`

```bash
cd "$DATAORG_REPO" && \
dotnet build/Publishing/bin-obj-clean.cs && \
pupnet build/app.pupnet.conf -r linux-x64 -k rpm -y --app-version "$(dataorg_ver)[1]" && \
rm -rf artifacts/Artifacts.Rpm.x86_64 && \
ls -la artifacts/*.rpm
```

### AppImage (.AppImage)

**One-time setup (copy once).** WSL has no `appimagetool`; fetch it once. It downloads its own type2 runtime, so `AppImageRuntimePath` in `app.pupnet.conf` stays empty: PupNet checks a path there for every `-k`.

```bash
sudo curl -L -o /usr/local/bin/appimagetool-x86_64.AppImage \
  https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-x86_64.AppImage && \
sudo chmod +x /usr/local/bin/appimagetool-x86_64.AppImage
```

**Build (copy once).** `APPIMAGE_EXTRACT_AND_RUN=1` lets the bundled tools run without `libfuse2` (WSL ships only `fuse3`):

```bash
cd "$DATAORG_REPO" && \
dotnet build/Publishing/bin-obj-clean.cs && \
APPIMAGE_EXTRACT_AND_RUN=1 pupnet build/app.pupnet.conf -r linux-x64 -k appimage -y --app-version "$(dataorg_ver)[1]" && \
rm -rf artifacts/Artifacts.AppImage.x86_64 && \
ls -la artifacts/*.AppImage
```

> The same FUSE caveat applies to **running** the finished file on a host without `libfuse2`: `./DataOrganizer*.AppImage --appimage-extract-and-run` (or install `libfuse2`).

### Flatpak (.flatpak)

> **WSL2 or a Linux machine only.** Under WSL1 `flatpak-builder` has no `/dev/fuse`, `bwrap` no kernel namespaces, and the sandboxed build calls the missing `statx`.

**One-time setup (copy once).** In WSL `flathub.org` may hang, so the repo file comes from `dl.flathub.org`, which serves the runtimes too; they install `--user`:

```bash
sudo apt install -y flatpak flatpak-builder && \
curl -L -o /tmp/flathub.flatpakrepo https://dl.flathub.org/repo/flathub.flatpakrepo && \
flatpak remote-add --if-not-exists --user flathub /tmp/flathub.flatpakrepo && \
flatpak install -y --user flathub org.freedesktop.Platform//25.08 org.freedesktop.Sdk//25.08
```

**Build (copy once):**

```bash
cd "$DATAORG_REPO" && \
dotnet build/Publishing/bin-obj-clean.cs && \
pupnet build/app.pupnet.conf -r linux-x64 -k flatpak -y --app-version "$(dataorg_ver)[1]" && \
rm -rf artifacts/Artifacts.Flatpak.x86_64 && \
ls -la artifacts/*.flatpak
```

### Zip (.zip)

```bash
cd "$DATAORG_REPO" && \
dotnet build/Publishing/bin-obj-clean.cs && \
pupnet build/app.pupnet.conf -r linux-x64 -k zip -y --app-version "$(dataorg_ver)[1]" && \
rm -rf artifacts/Artifacts.Zip.x86_64 && \
ls -la artifacts/*.zip
```

---

## AppStream metainfo

PupNet expands the `${...}` macros of `build/app.metainfo.xml` at build time, so validate the expanded file of a build, not the source. After a change to it:

```bash
cd "$DATAORG_REPO" && \
dotnet build/Publishing/bin-obj-clean.cs && \
sudo apt install -y appstream && \
pupnet build/app.pupnet.conf -r linux-x64 -k deb -y --app-version "$(dataorg_ver)[1]" && \
appstreamcli validate artifacts/Artifacts.Deb.amd64/com.alexeyfala.dataorganizer.metainfo.xml && \
rm -rf artifacts/Artifacts.Deb.amd64
```

After a PupNet update, `pupnet --new conf` and `pupnet --new meta` run in an empty folder show its current templates, to compare with the files of `build`.
