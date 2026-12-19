# Development Setup

Setting up Linux or macOS to build and run the app from source, F5 in VS Code included.

## Linux

Microsoft's install script puts the SDK of `global.json` into `~/.dotnet`, as a distro's feed can lag behind a new
.NET. It installs no dependencies; those of each distro, ICU among them, are on
[Install .NET on Linux](https://learn.microsoft.com/dotnet/core/install/linux). `~/.dotnet` goes first on `PATH`,
before the distro's `/usr/bin/dotnet`.

**Run these commands in the root folder of the repository:**

```bash
curl -fsSL -o /tmp/dotnet-install.sh https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh && \
bash /tmp/dotnet-install.sh --jsonfile global.json && \
rm /tmp/dotnet-install.sh
echo 'export DOTNET_ROOT="$HOME/.dotnet"' >> ~/.bashrc
echo 'export PATH="$DOTNET_ROOT:$DOTNET_ROOT/tools:$PATH"' >> ~/.bashrc
source ~/.bashrc
dotnet --version
```

Then quit VS Code, all its windows, and start it again: it keeps the environment it was started with.

### Updating the SDK

The profile lines are added only when missing, as on a machine whose .NET came from elsewhere. Once the SDK of
`global.json` is in place, the older SDKs of its .NET go, and of each runtime and host all but the newest patch
([How to remove the .NET Runtime and SDK](https://learn.microsoft.com/dotnet/core/install/remove-runtime-sdk-versions));
the SDKs of another .NET stay for other repositories.

**Run these commands in the root folder of the repository:**

```bash
curl -fsSL -o /tmp/dotnet-install.sh https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh && \
bash /tmp/dotnet-install.sh --jsonfile global.json && \
rm /tmp/dotnet-install.sh
grep -qsF 'export DOTNET_ROOT="$HOME/.dotnet"' ~/.bashrc || printf '%s\n' 'export DOTNET_ROOT="$HOME/.dotnet"' 'export PATH="$DOTNET_ROOT:$DOTNET_ROOT/tools:$PATH"' >> ~/.bashrc
source ~/.bashrc
SDK="$(sed -n 's/.*"version": *"\([^"]*\)".*/\1/p' global.json)"
if [ -d ~/.dotnet/sdk/"$SDK" ]; then
  for v in $(command ls ~/.dotnet/sdk | awk -F. -v sdk="$SDK" 'BEGIN { split(sdk, s, ".") } $1 == s[1] && $2 == s[2] && $3 + 0 < s[3] + 0'); do rm -rf ~/.dotnet/sdk/"$v"; done
  for dir in ~/.dotnet/shared/*/ ~/.dotnet/host/fxr/; do
    for v in $(command ls "$dir" | sort -t. -k1,1n -k2,2n -k3,3n | awk -F. '($1 FS $2) == group { print previous } { group = $1 FS $2; previous = $0 }'); do rm -rf "$dir$v"; done
  done
fi
dotnet --list-sdks
dotnet --version
dotnet --list-runtimes
```

Then quit VS Code, all its windows, and start it again.

## macOS

As on Linux, the SDK goes into `~/.dotnet`, first on `PATH`, before a `.pkg` install in `/usr/local/share/dotnet`.
The `macos` workload must match the installed Xcode (`xcodebuild -version`): the recipes install the workload set of
the `MacOSWorkloadSet` property of the macOS project, whose comment names its Xcode. On an Intel Mac see
[MacOS_Intel_Build.md](MacOS_Intel_Build.md). The `cp` line is there because the script rewrites `dotnet` in place,
and macOS kills a signed program changed in place (`zsh: killed`).

**Run these commands in the root folder of the repository:**

```bash
curl -fsSL -o /tmp/dotnet-install.sh https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh && \
bash /tmp/dotnet-install.sh --jsonfile global.json && \
rm /tmp/dotnet-install.sh
cp ~/.dotnet/dotnet ~/.dotnet/dotnet.new && mv -f ~/.dotnet/dotnet.new ~/.dotnet/dotnet
echo 'export DOTNET_ROOT="$HOME/.dotnet"' >> ~/.zshrc
echo 'export PATH="$DOTNET_ROOT:$DOTNET_ROOT/tools:$PATH"' >> ~/.zshrc
source ~/.zshrc
xcodebuild -version
dotnet workload install macos --version "$(sed -n 's/.*<MacOSWorkloadSet>\(.*\)<\/MacOSWorkloadSet>.*/\1/p' src/DataOrganizer.MacOS/DataOrganizer.MacOS.csproj)"
dotnet --version
```

Then quit VS Code with Cmd+Q and start it again: it keeps the environment it was started with.

### Updating the SDK

As on Linux ([Updating the SDK](#updating-the-sdk)); `dotnet workload clean` deletes the workload packs of the
deleted SDKs. The deletion also runs in `/usr/local/share/dotnet` of a `.pkg`, through `sudo`, which asks for the
password only when there is something to delete; the newest runtime of each .NET stays there for the apps that use it.
The `cp` line also revives a `dotnet` killed by an earlier update.

**Run these commands in the root folder of the repository:**

```bash
curl -fsSL -o /tmp/dotnet-install.sh https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh && \
bash /tmp/dotnet-install.sh --jsonfile global.json && \
rm /tmp/dotnet-install.sh
cp ~/.dotnet/dotnet ~/.dotnet/dotnet.new && mv -f ~/.dotnet/dotnet.new ~/.dotnet/dotnet
grep -qsF 'export DOTNET_ROOT="$HOME/.dotnet"' ~/.zshrc || printf '%s\n' 'export DOTNET_ROOT="$HOME/.dotnet"' 'export PATH="$DOTNET_ROOT:$DOTNET_ROOT/tools:$PATH"' >> ~/.zshrc
source ~/.zshrc
xcodebuild -version
dotnet workload install macos --version "$(sed -n 's/.*<MacOSWorkloadSet>\(.*\)<\/MacOSWorkloadSet>.*/\1/p' src/DataOrganizer.MacOS/DataOrganizer.MacOS.csproj)"
SDK="$(sed -n 's/.*"version": *"\([^"]*\)".*/\1/p' global.json)"
if [ -d ~/.dotnet/sdk/"$SDK" ]; then
  for root in ~/.dotnet /usr/local/share/dotnet; do
    [ -d "$root" ] || continue
    [ -w "$root" ] && del=(rm) || del=(sudo rm)
    for v in $(command ls "$root/sdk" | awk -F. -v sdk="$SDK" 'BEGIN { split(sdk, s, ".") } $1 == s[1] && $2 == s[2] && $3 + 0 < s[3] + 0'); do "${del[@]}" -rf "$root/sdk/$v"; done
    for dir in "$root"/shared/*/ "$root"/host/fxr/; do
      for v in $(command ls "$dir" | sort -t. -k1,1n -k2,2n -k3,3n | awk -F. '($1 FS $2) == group { print previous } { group = $1 FS $2; previous = $0 }'); do "${del[@]}" -rf "$dir$v"; done
    done
  done
  dotnet workload clean
fi
dotnet workload list
dotnet --list-sdks
dotnet --version
dotnet --list-runtimes
if [ -x /usr/local/share/dotnet/dotnet ]; then /usr/local/share/dotnet/dotnet --list-sdks; /usr/local/share/dotnet/dotnet --list-runtimes; fi
```

Then quit VS Code with Cmd+Q and start it again.
