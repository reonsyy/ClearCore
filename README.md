# SAVERO — Game Saves & App Settings Backup Manager

[English](#english) | [Русский](#русский)

---

## English

**Savero** is a lightweight, standalone Windows utility (pure C# / WPF on .NET Framework 4.x, zero external runtime dependencies) for backing up and restoring game saves, application configs, and Windows registry keys.

### Key Features
- **Game Save Scanner:** Automatically detects installed games across Steam, Epic, GOG, Microsoft Store, and custom folders using the [Ludusavi / PCGamingWiki](https://github.com/mtkennerly/ludusavi-manifest) manifest database.
- **App Auto-Discovery:** Drag & drop any `.exe` or `.lnk` shortcut to automatically locate its `AppData`, `Documents`, and Registry settings.
- **1-Click & Automated Backups:** Back up to folders (`Storage\Games`, `Storage\Apps`) and compressed `.zip` archives (`Storage\Archives`) with configurable retention.
- **Safe "Constructive" Mode:** Prevents overwriting an existing backup if the source files on disk were accidentally deleted.
- **Smart Restore:** Automatically adapts `%USERPROFILE%`, `%APPDATA%`, `%LOCALAPPDATA%`, drive letters, and path redirects when restoring on a fresh Windows installation — plus generates `ВОССТАНОВИТЬ_ВРУЧНУЮ.bat` for manual recovery.
- **Cloud Sync (Optional):** Built-in **Rclone** integration for syncing backups to Google Drive, OneDrive, MEGA, S3, etc.
- **Bilingual UI & Themes:** Full **English / Russian** localization and Dark / Light themes.

### Quick Start
1. Download `Savero.exe` from the [Releases](../../releases) page.
2. Place it in any folder (portable — creates `config.json` and `Storage\` next to itself).
3. Run `Savero.exe` (run **as Administrator** when backing up or restoring paths inside `C:\Program Files\` or `HKLM`).

### Build from Source
No Visual Studio required — uses the built-in Windows C# compiler (`csc.exe`):
```bat
_source\build_csc.bat
```
or with PowerShell:
```powershell
powershell -ExecutionPolicy Bypass -File _source\build.ps1
```

---

## Русский

**Savero** — лёгкая портативная утилита для Windows (нативный C# / WPF на .NET Framework 4.x, без установки и сторонних библиотек) для резервного копирования и восстановления сохранений игр, настроек программ и веток реестра.

### Основные возможности
- **Сканер игр:** автоматически находит установленные игры (Steam, Epic, GOG, Microsoft Store и пользовательские папки) по базе [Ludusavi / PCGamingWiki](https://github.com/mtkennerly/ludusavi-manifest).
- **Автопоиск программ:** перетащите ярлык `.lnk` или `.exe` — Savero сам найдёт папки настроек в `AppData`, `Документах` и ветки реестра.
- **Локальные бэкапы и ZIP-архивы:** копирование в `Storage\Games` / `Storage\Apps` и упаковка в `Storage\Archives\Backup_*.zip` с автоочисткой старых архивов.
- **Защита от случайного удаления (`onlyConstructive`):** сохраняет существующий бэкап, если исходные файлы на диске пропали.
- **Умное восстановление:** при переносе на новую Windows автоматически подстраивает `%USERPROFILE%`, `%APPDATA%`, `%LOCALAPPDATA%`, буквы дисков и перенаправления, а также создаёт `.bat`-скрипт для ручного восстановления.
- **Облачная синхронизация:** поддержка **Rclone** для выгрузки бэкапов в облако.
- **Два языка и две темы:** интерфейс на русском и английском, тёмная и светлая темы.

### Быстрый старт
1. Скачайте `Savero.exe` из раздела [Releases](../../releases).
2. Положите в любую удобную папку (программа портативная — сама создаст `config.json` и `Storage\`).
3. Запускайте `Savero.exe` (для бэкапа и восстановления путей в `C:\Program Files\` запускайте **от имени администратора**).

### Сборка из исходников
Visual Studio не требуется — используется встроенный в Windows компилятор `csc.exe`:
```bat
_source\build_csc.bat
```
или через PowerShell:
```powershell
powershell -ExecutionPolicy Bypass -File _source\build.ps1
```
