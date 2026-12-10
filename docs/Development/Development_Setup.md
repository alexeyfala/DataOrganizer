# Development Setup

What a Linux or macOS machine needs to build and run the app from source, F5 in VS Code included. Set it up
once per machine and again after each move to a new .NET.

## Linux

Install the SDK that `global.json` of the repository names, with Microsoft's install script: a distro's feed can
lag behind a new .NET. The script installs no dependencies; those of each distro, ICU among them, are listed on
[Install .NET on Linux](https://learn.microsoft.com/dotnet/core/install/linux). `~/.dotnet` goes first on `PATH`,
as a .NET installed from the distro's packages (`/usr/bin/dotnet`) would win otherwise. The last command shows
the SDK version of `global.json` when the install works.

**Run these commands in the root folder of the repository, where `global.json` lies; the script reads the SDK
version from it:**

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

When `global.json` names a newer SDK, only the install script runs again: the profile already holds
`DOTNET_ROOT` and `PATH`, and the lines above would add them twice. The older SDK stays next to the new one. The
last command shows the SDK version of `global.json` when the install works.

**Run these commands in the root folder of the repository:**

```bash
curl -fsSL -o /tmp/dotnet-install.sh https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh && \
bash /tmp/dotnet-install.sh --jsonfile global.json && \
rm /tmp/dotnet-install.sh
dotnet --version
```

Then quit VS Code, all its windows, and start it again.

## macOS

Install the SDK that `global.json` of the repository names, with Microsoft's install script, and the `macos`
workload, which belongs to one SDK. `~/.dotnet` goes first on `PATH`, as a .NET installed from a `.pkg` sits in
`/usr/local/share/dotnet` and would win otherwise. The workload may ask for a newer Xcode; its error names the
version. On an Intel Mac, which cannot run that Xcode, see [MacOS_Intel_Build.md](MacOS_Intel_Build.md). The
line after the script gives `~/.dotnet/dotnet` a fresh copy: over an existing `~/.dotnet` the script writes the
new `dotnet` into the old file, and macOS kills a signed program changed in place (`zsh: killed`). The last
command shows the SDK version of `global.json` when the install works.

**Run these commands in the root folder of the repository, where `global.json` lies; the script reads the SDK
version from it:**

```bash
curl -fsSL -o /tmp/dotnet-install.sh https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh && \
bash /tmp/dotnet-install.sh --jsonfile global.json && \
rm /tmp/dotnet-install.sh
cp ~/.dotnet/dotnet ~/.dotnet/dotnet.new && mv -f ~/.dotnet/dotnet.new ~/.dotnet/dotnet
echo 'export DOTNET_ROOT="$HOME/.dotnet"' >> ~/.zshrc
echo 'export PATH="$DOTNET_ROOT:$DOTNET_ROOT/tools:$PATH"' >> ~/.zshrc
source ~/.zshrc
dotnet workload install macos
dotnet --version
```

Then quit VS Code with Cmd+Q and start it again: it keeps the environment it was started with.

### Updating the SDK

When `global.json` names a newer SDK, only the install script runs again: the profile already holds
`DOTNET_ROOT` and `PATH`, and the lines above would add them twice. The older SDK stays next to the new one. An
SDK of the same feature band, as `11.0.1xx`, keeps the installed `macos` workload, and `dotnet workload list`
shows it; `dotnet workload install macos` there may bring a newer workload that asks for a newer Xcode. An SDK of
a new band needs the workload installed again, as above. The line after the script renews `~/.dotnet/dotnet`, as
in the first install; it also brings back a `dotnet` killed after an update without it. The last command shows
the SDK version of `global.json` when the install works.

**Run these commands in the root folder of the repository:**

```bash
curl -fsSL -o /tmp/dotnet-install.sh https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh && \
bash /tmp/dotnet-install.sh --jsonfile global.json && \
rm /tmp/dotnet-install.sh
cp ~/.dotnet/dotnet ~/.dotnet/dotnet.new && mv -f ~/.dotnet/dotnet.new ~/.dotnet/dotnet
dotnet workload list
dotnet --version
```

Then quit VS Code with Cmd+Q and start it again.
