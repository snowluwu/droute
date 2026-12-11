# Droute: Proxy Support for Discord on Windows

<p align="center">
  <img src="external/droute.svg" alt="Droute Logo" width="128">
</p>

<p align="center">
  <a href="https://github.com/snowluwu/droute/releases"><img src="https://img.shields.io/github/v/release/snowluwu/droute?style=for-the-badge&label=Release&labelColor=3A3A3A&color=5662f6" alt="Release"></a>
</p>

**Droute** adds SOCKS5 proxy support to the Discord Desktop Client on Windows for chat, media, voice calls and screen sharing.

- Inspired by [force-proxy;](https://github.com/runetfreedom/force-proxy)
- Uses [Weave;](https://github.com/snowluwu/weave)
- Weave and Droute use [MinHook](https://github.com/tsudakageyu/minhook) for hooks.

> [!NOTE]
> Requires a running SOCKS5 proxy. Voice calls and screen sharing also need UDP support. A local proxy from v2rayN, Clash Verge or NekoBox works too.

## Screenshots

<details>
<summary>Installer previews</summary>
<br>
<img width="451" height="415" alt="image" src="https://github.com/user-attachments/assets/11509cf4-1a11-4744-92e6-d340c49de6cd" />
<br>
<img width="581" height="449" alt="image" src="https://github.com/user-attachments/assets/9cc70f54-c621-4ebd-8931-15ec48f4d8ea" />
</details>

<details>
<summary>CLI Previews</summary>
<br>
<img width="1113" height="626" alt="image" src="https://github.com/user-attachments/assets/3fa1e04f-7364-4a81-9a38-c653502fac12" />
<br>
<img width="1113" height="721" alt="image" src="https://github.com/user-attachments/assets/ef23cfba-913a-4e82-85b0-7c15139aff55" />
</details>

---

## Features

- **TCP and UDP proxying:** Routes chat, media, voice calls and screen sharing through SOCKS5.
- **Automatic reconnection:** Restores UDP proxy connections after the proxy disconnects or restarts.
- **Update recovery:** Restores Droute after supported Discord updates. See [How It Works](#how-it-works) for details and current limitations.
- **Installer and CLI:** Configure the proxy and install or remove Droute through the installer or command line.
- **Discord builds:** Supports Stable, Canary and PTB on Windows x64.
- **Native client:** `droute.dll` can be injected instead of imported, and it carries the integration into child processes.

---

## Installation

### Installer

1. Download and extract `droute.zip` from the [latest release](https://github.com/snowluwu/droute/releases/latest).
2. Open `droute.exe`, enter the proxy address and port, and click **Apply**. Enter credentials if your proxy requires them.
3. Select Stable, Canary, or PTB. For a custom installation, click **Choose folder…** and select the Discord root containing the `app-*` folders.
4. Click **Install**. If automatic restart is disabled, close Discord before installing and start it again afterward. If enabled, close the installation log window to let the installer restart Discord.

To remove Droute, close Discord, select the same branch or folder, and click **Remove**.

### Command line

Close Discord before installing or removing Droute. The CLI does not close it automatically.

Install for Stable and save the proxy address:

```console
.\droute.exe --install --branch stable --host 127.0.0.1 --port 1080
```

Replace `127.0.0.1:1080` with your proxy address. Use `--branch canary` or `--branch ptb` for other builds. Add `--user` and `--password` if your proxy requires authentication.

For a custom Discord installation, use `--path` in place of `--branch`. Select the root folder containing the `app-*` folders.

```powershell
.\droute.exe --install --path "d:\apps\discord"
.\droute.exe --uninstall --path "d:\apps\discord"
```

Remove Droute from Stable:

```console
.\droute.exe --uninstall --branch stable
```

List available options:

```console
.\droute.exe --help
```

---

## How It Works

The installer adds a copy of the system `version.dll` to Discord's current `app-*` folder and adds an import for `droute.dll` to that copy. When Discord starts, Droute reads its proxy settings and starts Weave before handing control back to the executable's entry point. Weave handles Winsock calls and SOCKS5 routing.

Droute installs a Squirrel hook when `Update.exe` is present. It restores the patch after Squirrel-managed updates. Discord's new updater is not hooked, so Droute is not automatically restored after updates handled by it.

The native client ships as a flat directory with no `app-*` folders and no `Update.exe`, and it sets `DependentLoadFlags`, so it never loads a library from its own directory. `droute.dll` is injected there instead. `DllMain` handles `lpvReserved == nullptr` by starting initialization on its own thread and returning immediately, which releases the loader lock before Weave starts, and the payload signals `Local\droute.ready.<pid>` once it is live. `DiscordDevelopment.exe` and `discord_media.exe` started through `CreateProcessW` are created suspended, injected through a remote `LoadLibraryW`, and resumed once the payload is ready. The native client resolves `WSASendMsg` and `WSARecvMsg` through `WSAIoctl`, which Weave answers on its own SOCKS5 path.

### Troubleshooting

- Proxy settings live in `HKCU\Software\droute`. Restart Discord after changing them.
- Logs are in `%LOCALAPPDATA%\droute\logs\<branch>\droute-YYYY-MM-DD.log`.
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

The solution builds weave, droute, the Squirrel updater hook and installer. Both native DLLs are embedded in the installer and Squirrel updater hook. Releases include `droute_64.pdb` and `weave_proxy.pdb` from the same build as the installed DLLs; keep both for native debugging. The installed `droute.dll` is the build output `droute_64.dll` renamed by the installer.
