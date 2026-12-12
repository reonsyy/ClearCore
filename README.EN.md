<div align="center">

![ClearCore Banner](assets/banner.webp)

# ClearCore — Game Saves, App Settings & Registry Backup Manager

[![Release](https://img.shields.io/github/v/release/reonsyy/ClearCore?style=flat-square&color=6366f1&label=Release)](https://github.com/reonsyy/ClearCore/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/reonsyy/ClearCore/total?style=flat-square&color=0ea5e9&label=Downloads)](https://github.com/reonsyy/ClearCore/releases)
[![Stars](https://img.shields.io/github/stars/reonsyy/ClearCore?style=flat-square&color=f59e0b)](https://github.com/reonsyy/ClearCore/stargazers)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6?style=flat-square&logo=windows&logoColor=white)](https://github.com/reonsyy/ClearCore/releases/latest)
[![License](https://img.shields.io/github/license/reonsyy/ClearCore?style=flat-square&color=10b981)](LICENSE)
[![Open Source](https://img.shields.io/badge/Open%20Source-%E2%9D%A4-ef4444?style=flat-square)](https://github.com/reonsyy/ClearCore)

[![Download ClearCore.exe](https://img.shields.io/badge/Download-ClearCore.exe-6366f1?style=for-the-badge&logo=github&logoColor=white)](https://github.com/reonsyy/ClearCore/releases/latest)

<p><a href="https://t.me/clear_hub"><img src="assets/telegram-banner-en.svg?v=3" alt="Telegram — Нужность и полезность" width="100%" /></a></p>

**🌐 Language: [English](README.EN.md) | 🌐 Язык: [Русский](README.md)**

</div>

---

**ClearCore** is a lightweight, standalone portable Windows utility (pure C# / WPF on .NET Framework 4.x, zero external runtime dependencies) designed to back up and restore game saves, application configurations, and Windows registry keys.

---

<h2><code> KEY FEATURES </code></h2>

- **🎮 Game Save Scanner:** Automatically detects installed games and their saves across custom folders using the [PCGamingWiki](https://www.pcgamingwiki.com/) database.
- **🚀 Universal App Discovery:** Drag & drop any `.lnk` shortcut or `.exe` — ClearCore automatically locates settings across `AppData`, `ProgramData`, `Documents`, portable folders, Windows Store packages, and Registry keys with zero file size limits.
- **🧹 Smart Filtering & Light Mods Mode:** Automatically skips temporary caches, logs, and crash dumps while keeping important configs, databases, and mods. Optional light mod backup mode re-downloads mods on restore.
- **📦 Folders + ZIP Archives:** Mirrors active items into `Storage\Games` and `Storage\Apps`, and creates compressed snapshots in `Storage\Archives\Backup_*.zip` with automatic rotation.
- **🛡️ Safe "Constructive" Mode:** Protects existing backups from being overwritten if source files on disk are accidentally deleted, with retry and zero-byte protection.
- **🔄 Smart Restore:** Automatically adapts `%USERPROFILE%`, `%APPDATA%`, `%LOCALAPPDATA%`, `%PROGRAMDATA%`, drive letters, and path redirects on a fresh Windows install, safely handles related Windows services, and generates `RESTORE_MANUALLY.bat` for manual recovery.
- **☁️ Cloud Sync & OTA Updates:** Built-in cloud sync support and automatic over-the-air updates right from the app.
- **🎨 Modern UI:** Dark, Light, and Glass themes, custom color palette, animated constellation background, and full English / Russian localization.

---

<h2><code> QUICK START </code></h2>

1. Download **`ClearCore.exe`** from the **[Releases](https://github.com/reonsyy/ClearCore/releases/latest)** page.
2. Place it in any folder (completely portable — creates `config.json` and `Storage\` next to itself).
3. Run **`ClearCore.exe`**.
   > Run **as Administrator** if backing up or restoring paths inside `C:\Program Files\` or `HKLM` registry keys.

---

<h2><code> BUILD FROM SOURCE </code></h2>

<details>
<summary><em><code> Click to expand build instructions and repository layout </code></em></summary>

### Build without Visual Studio
ClearCore compiles using the built-in Windows C# compiler (`csc.exe` from `.NET Framework 4.0`):

```bat
_source\build_csc.bat
```

Or via PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File _source\build.ps1
```

### Repository Layout
- `_source/` — C# / WPF source files, localization (`RU` / `EN`), icons, and build scripts
- `_source/Install_Auto_Tasks.bat` — Windows Task Scheduler setup for automated startup/shutdown backups
- `assets/` — Repository cover banner and graphics

</details>

---

<div align="center">
  <sub>Built with pure C# / WPF • <a href="LICENSE">MIT License</a></sub>
</div>
