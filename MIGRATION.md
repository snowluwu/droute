# Droute: 2.3.x to 3.x

[🇷🇺 Читать на русском](MIGRATION.ru.md)

**Droute 3.x is for Discord Phoenix.** If you still use Discord on Electron, stay on 2.3.x until you switch to Phoenix.

## What changes?

| | Droute 2.3.x | Droute 3.x |
| --- | --- | --- |
| Discord client | Electron | Phoenix |
| What the installer changes | Droute modifies files in the Discord folder | Droute installs its launcher in `%LOCALAPPDATA%\droute` and leaves the Discord folder untouched. |
| How to open Discord | Open Discord as usual | Use the **Discord Droute** shortcut or update your existing desktop and Start menu shortcuts. Enable shortcut replacement on the installer's **Integration** tab or manually set each shortcut's **Target** to `%LOCALAPPDATA%\droute\drun.exe`. |

## Before you upgrade...

> **Save your proxy settings before opening the 3.x installer.** It moves them to a new registry key as soon as it opens. If you switch back to 2.3.x, you may need to enter them again.

- **Preferences.** If the installer finds your 2.3.1 settings, it imports your restart preferences and Discord channel or custom folder. The installer uses your Windows display language.
- **Existing patch.** The 3.x installer leaves the 2.3.x patch in your Discord folder.

## First launch

Fully quit Discord, then choose how you want to open it.

- **New shortcut.** Open **Discord Droute** from the desktop or Start menu.
- **Existing Discord shortcut.** If you enabled shortcut replacement on the installer's **Integration** tab, you can open Discord as usual using your desktop or Start menu shortcut.
- **Manual shortcut setup.** Open the Discord shortcut's properties, set **Target** to `%LOCALAPPDATA%\droute\drun.exe`, and click **OK**. Repeat for each shortcut you use.