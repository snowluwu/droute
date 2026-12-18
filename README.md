# Droute: Proxy Support for Discord on Windows

<p align="center">
  <img src="external/droute.svg" alt="Droute Logo" width="128">
</p>

<p align="center">
  <a href="https://github.com/snowluwu/droute/releases/tag/3.0.0-rc.2">
    <img src="https://img.shields.io/badge/Phoenix-v.%203.0.0-C83D32?style=for-the-badge&labelColor=3A3A3A" alt="Phoenix">
  </a>
</p>

**Droute** adds a proxy support to Discord on Windows.

- Inspired by [Force Proxy](https://github.com/runetfreedom/force-proxy)
- Powered by [Weave](https://github.com/snowluwu/weave)
- Uses [MinHook](https://github.com/tsudakageyu/minhook) for hooks

> [!NOTE]
> Requires a running SOCKS5 proxy. Voice calls and screen sharing also need UDP support. A local proxy from v2rayN, Clash Verge or NekoBox works too.

## Features

- **Discord Phoenix support:** Works with Stable, Canary and custom installations.
- **Full traffic proxying:** Routes all Discord traffic through SOCKS5, including voice calls and screen sharing.
- **Automatic reconnection:** Restores UDP proxy connections after interruptions.
- **Update support:** No need to reinstall Droute after compatible Discord updates.
- **No file modifications:** Keeps Discord's original installation files untouched.
- **Installer and CLI:** Easily configure, install and uninstall Droute using the GUI or command line.
- **Sunbird support:** Optional integration with [Sunbird](https://github.com/sunbird-tools/sunbird).

---

## Installation

### Installer

1. Download and extract the [Droute 3.x release archive](https://github.com/snowluwu/droute/releases).
2. Open `droute.exe`. On the **Proxy** tab, enter your proxy address and port, add credentials if required, and click **Apply changes**.
3. Select **Stable** or **Canary** on the **Discord** tab. For a custom installation, select **Custom path** and choose its root folder.
4. On the **Integration** tab, choose whether to create **Discord Droute** shortcuts or replace existing Discord shortcuts. Click **Install**.
5. Open **Discord Droute** from the desktop or Start menu, or use your usual Discord shortcut if you chose to replace it.

With **Close Discord during installation or removal** enabled, the installer closes the selected Discord client before either operation. After a successful install, it reopens Discord through Droute if it was running beforehand. **Uninstall** leaves Discord closed. With the option off, close Discord yourself before installing or uninstalling.

### Command line

Close Discord before installing or removing Droute. The CLI does not close it automatically.

Install or update the shared files, select Stable and save the proxy address.

```console
.\droute.exe --install --target stable --host 127.0.0.1 --port 1080
```

Replace `127.0.0.1:1080` with your proxy address. Use `--target canary` for Discord Canary. The older `--branch stable|canary` option still works. Add `--user` and `--password` if your proxy requires authentication.

Use `--sunbird` to enable Sunbird or `--no-sunbird` to disable it. The setting applies to every launch target.

The CLI creates both **Discord Droute** shortcuts by default. Use `--no-desktop-shortcut` or `--no-start-menu-shortcut` to skip either location.

For a custom Discord installation, use `--path` in place of `--target`. Select the Discord root folder.

```powershell
.\droute.exe --install --path "d:\apps\discord"
```

Omit `--install` to update launcher or proxy settings without replacing any files. Use `--install` alone to install or refresh the shared files with the existing settings. The launcher checks for the selected Discord executable at launch.

Remove the shared files while keeping the saved settings.

```console
.\droute.exe --uninstall
```

List available options:

```console
.\droute.exe --help
```

---

## How It Works

### Discord startup

The installer puts `drun.exe`, `droute.dll`, and `weave_proxy.dll` in `%LOCALAPPDATA%\droute`. On each launch, `drun.exe` finds the newest compatible Phoenix executable for the selected target and queues both required DLLs. If **Sunbird support** is enabled and `%LOCALAPPDATA%\sunbird\phoenix.dll` exists, `drun.exe` adds it to the same startup queue.

```mermaid
flowchart LR
    Launcher["drun.exe"] --> Droute
    Launcher --> Weave
    Launcher -.->|Sunbird Support?| Sunbird
    subgraph Phoenix["Discord Phoenix"]
        Droute["droute.dll"]
        Weave["weave_proxy.dll"]
        Sunbird["phoenix.dll"]
    end
```

Droute keeps its files in its own folder, so the launcher can pick up a supported Discord update on the next launch.

### Proxy routing

Inside Discord Phoenix, `droute.dll` reads the saved proxy settings and configures Weave. Weave then routes Discord's TCP and UDP traffic through your running SOCKS5 proxy.

```mermaid
flowchart LR
    Droute["droute.dll"] -->|Configures| Weave["weave_proxy.dll"]
    Discord["Discord Phoenix"] -->|TCP and UDP| Weave
    Weave --> Proxy["SOCKS5"]
```

### Shortcuts and startup

A **Discord Droute** shortcut opens the selected Discord client through the launcher with your saved proxy settings. It uses the client's icon and can be created on the desktop, in the Start menu, or in both places. Uninstalling Droute removes the shortcuts it created.

| Integration option | What it does |
| --- | --- |
| Create Discord Droute shortcuts | Gives you a dedicated way to open Discord with Droute. |
| Replace existing Discord shortcuts | Makes shortcuts for the selected client launch through Droute and saves the original settings for restoration. |
| Launch Droute at sign-in | Opens the selected Discord client through Droute when you sign in to Windows. Droute saves any matching Discord startup entries it replaces. |

Shortcut replacement and startup integration are optional. Uninstalling Droute restores the saved shortcut and startup entries.

## Troubleshooting

- If you changed the proxy settings while Discord was running, reopen it through **Discord Droute** to apply them. The installer can do this automatically when its proxy restart option is enabled.
- Find launcher logs in `%LOCALAPPDATA%\droute\logs\launcher\launcher-YYYY-MM-DD.log` and proxy logs in `%LOCALAPPDATA%\droute\logs\<branch>\droute-YYYY-MM-DD.log`.
- When reporting an issue, include the Droute version, Discord branch, proxy software, and the relevant log lines with a timestamp.

Set the `LogLevel` DWORD under `HKCU\Software\droute`.

| Value | Level |
| --- | --- |
| `0` | `TRACE` |
| `1` | `DEBUG` |
| `2` | `INFO` (default) |
| `3` | `WARN` |
| `4` | `ERROR` |

## Building

Clone with `--recurse-submodules`, or run `git submodule update --init --recursive` in an existing checkout. Weave is pinned at `external/weave`; builds use that revision rather than the latest remote branch.

Use Visual Studio 2022 with the C++ desktop workload, Windows SDK and .NET desktop tools:

```powershell
msbuild droute.sln /restore /p:Configuration=Release /p:Platform=x64
```

The installer embeds the launcher and both native DLLs. Releases include `droute_64.pdb` and `weave_proxy.pdb` from the same build as the installed DLLs; keep both for native debugging. The installed `droute.dll` is the build output `droute_64.dll` renamed by the installer.
