# Stage 1 — Prepare the Linux build environment (WSL)

**1) Check whether WSL/Ubuntu is already installed** — in Windows PowerShell:

```powershell
wsl -l -v
```

- A line with `Ubuntu` (or any apt-based distro) → already installed, **skip step 2**.
- Empty list / no distros → go to step 2.
- `wsl` not recognized → WSL itself is missing, go to step 2.

A distro with another name (e.g. `Debian`) takes the same steps; enter it with `wsl -d <DistroName>`.

**2) Install WSL with Ubuntu** (skip if step 1 found it) — in Windows PowerShell (Admin):

```powershell
wsl --install -d Ubuntu
```

Reboot if asked, then open the **Ubuntu** terminal and create a user when prompted.

With several distros, enter Ubuntu explicitly, and optionally make it the default:

```powershell
wsl.exe -d Ubuntu
wsl --set-default Ubuntu
```

**3) Enable `metadata` on the Windows drive mount.** Builds run from `/mnt/c`, which WSL mounts as `uid=0` without `metadata`: the files belong to `root`, and the build cannot set their timestamps (`MSB3374: ... last write time ... cannot be set. Access to the path ... is denied`). `umask=022` shows the files of Windows as `0755` instead of `0777`, so the licenses and icons in the packages do not install writable by every user. Append the options to `/etc/wsl.conf` (inside Ubuntu):

```bash
sudo tee -a /etc/wsl.conf >/dev/null <<'CONF'

[automount]
options = "metadata,umask=022"
CONF
```

On a WSL set up with `options = "metadata"` alone, change that line instead of appending a second section:

```bash
sudo sed -i 's/^options = "metadata"$/options = "metadata,umask=022"/' /etc/wsl.conf
```

Restart WSL from **Windows PowerShell** so `/mnt/c` remounts:

```powershell
wsl --shutdown
```

Re-open Ubuntu and confirm the mount now reports `uid=1000`, `gid=1000`, `metadata` and `umask=22`:

```bash
mount | grep ' /mnt/c '
```

**4) Update the package list** (inside Ubuntu):

```bash
sudo apt update && sudo apt upgrade -y
```

> **WSL1:** run only `sudo apt update`. The setup script of the new `systemd` cannot open `/etc/machine-id` there (`Bad file descriptor`), the upgrade stops with half-configured packages, and every later `apt install` fails on them. The build needs only the fresh package list.

**5) Define the repository path and the version helper** that step 7 and the recipes of Stage 2 use: `$DATAORG_REPO`, and the function `$(dataorg_ver)`, which reads `<AppVersion>` from `Directory.Build.props` on every call. Replace `<user-name>` with the Windows user name (drive `C:` is `/mnt/c` in WSL), and keep the `&&`: with a wrong folder nothing is appended to `~/.bashrc`:

```bash
cd /mnt/c/Users/<user-name>/source/repos/DataOrganizerAvaloniaApp && echo "export DATAORG_REPO=\"$PWD\"" >> ~/.bashrc
echo "dataorg_ver() { grep -oP '(?<=<AppVersion>)[^<]+' \"\$DATAORG_REPO/Directory.Build.props\"; }" >> ~/.bashrc
source ~/.bashrc
```

Confirm both resolve (expect the path, then the current `<AppVersion>`):

```bash
echo "$DATAORG_REPO" && dataorg_ver
```

**6) WSL1 only: put the `tar` of Ubuntu 24.04 first on `PATH`.** The `tar` of Ubuntu 26.04 calls `openat2`, which WSL1 lacks, and cannot unpack nested folders (`Cannot mkdir: Function not implemented`); that breaks the SDK install of step 8 and `dpkg-deb`. The `tar` 1.35 of Ubuntu 24.04 does not call it. Skip this step on WSL2 (`wsl -l -v` in Windows PowerShell shows the version):

```bash
mkdir -p ~/.local/tar-noble/bin && \
curl -fsSL -o /tmp/tar-noble.deb \
  https://archive.ubuntu.com/ubuntu/pool/main/t/tar/tar_1.35+dfsg-3build1_amd64.deb && \
dpkg-deb --fsys-tarfile /tmp/tar-noble.deb | tar -xO ./usr/bin/tar > ~/.local/tar-noble/bin/tar && \
chmod +x ~/.local/tar-noble/bin/tar && \
rm /tmp/tar-noble.deb
echo 'export PATH="$HOME/.local/tar-noble/bin:$PATH"' >> ~/.bashrc
source ~/.bashrc
```

**7) Install ICU and go to the repository root.** ICU is the only dependency of the .NET SDK that the WSL image of Ubuntu 26.04 lacks (`libicu78`; other releases name their own, see [Install .NET on Ubuntu](https://learn.microsoft.com/dotnet/core/install/linux-ubuntu-install)); step 8 runs from the repository root:

```bash
sudo apt install -y libicu78
cd "$DATAORG_REPO"
```

**8) Install the .NET SDK** the repository needs: in the same terminal, run the commands of the Linux section of [Development_Setup.md](../../Development/Development_Setup.md#linux).

**9) Verify the Debian packaging tool** is present (ships with Ubuntu by default):

```bash
dpkg-deb --version
```

**10) Install the PupNet tool**, a global dotnet tool in `~/.dotnet/tools`, which step 8 put on `PATH`, and check that `kuiperzone.pupnet` is listed:

```bash
dotnet tool install -g KuiperZone.PupNet
dotnet tool list -g
```

**11) Install PowerShell** (`pwsh`), which runs `build/bin-obj-clean.ps1` at the start of every recipe, from the Debian package of its GitHub release, as in Microsoft's [Install PowerShell on Ubuntu](https://learn.microsoft.com/powershell/scripting/install/install-ubuntu); a newer release from [its releases page](https://github.com/PowerShell/PowerShell/releases) works the same. The .NET tool of PowerShell 7.7.0 does not start on Linux:

```bash
curl -fsSL -o /tmp/powershell.deb \
  https://github.com/PowerShell/PowerShell/releases/download/v7.7.0/powershell_7.7.0-1.deb_amd64.deb && \
sudo dpkg -i /tmp/powershell.deb && \
sudo apt-get install -f -y && \
rm /tmp/powershell.deb
```

**12) Verify PupNet and PowerShell work:**

```bash
pupnet --version
pwsh --version
```
