<div align="center">

![ClearCore Banner](assets/banner.webp)

# ClearCore — Резервные копии игр, программ и реестра

[![Release](https://img.shields.io/github/v/release/reonsyy/ClearCore?style=flat-square&color=6366f1&label=Release)](https://github.com/reonsyy/ClearCore/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/reonsyy/ClearCore/total?style=flat-square&color=0ea5e9&label=Downloads)](https://github.com/reonsyy/ClearCore/releases)
[![Stars](https://img.shields.io/github/stars/reonsyy/ClearCore?style=flat-square&color=f59e0b)](https://github.com/reonsyy/ClearCore/stargazers)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6?style=flat-square&logo=windows&logoColor=white)](https://github.com/reonsyy/ClearCore/releases/latest)
[![License](https://img.shields.io/github/license/reonsyy/ClearCore?style=flat-square&color=10b981)](LICENSE)
[![Open Source](https://img.shields.io/badge/Open%20Source-%E2%9D%A4-ef4444?style=flat-square)](https://github.com/reonsyy/ClearCore)

[![Скачать ClearCore.exe](https://img.shields.io/badge/Download-ClearCore.exe-6366f1?style=for-the-badge&logo=github&logoColor=white)](https://github.com/reonsyy/ClearCore/releases/latest)
[![Telegram — Нужность и полезность](https://img.shields.io/badge/Telegram-%D0%9D%D1%83%D0%B6%D0%BD%D0%BE%D1%81%D1%82%D1%8C%20%D0%B8%20%D0%BF%D0%BE%D0%BB%D0%B5%D0%B7%D0%BD%D0%BE%D1%81%D1%82%D1%8C-26A5E4?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/nypole)

**🌐 Язык: [Русский](README.md) | 🌐 Language: [English](README.EN.md)**

</div>

---

**ClearCore** — лёгкая, полностью портативная утилита для Windows (нативный C# / WPF на .NET Framework 4.x, без установки и сторонних зависимостей), созданная для быстрого резервного копирования и умного восстановления сохранений игр, настроек программ и веток реестра.

---

<h2><code> ЧТО УМЕЕТ CLEARCORE </code></h2>

- **🎮 Автосканер игр:** сам находит установленные игры (Steam, Epic Games, GOG, Microsoft Store и пользовательские папки) с помощью обновляемой базы [PCGamingWiki](https://www.pcgamingwiki.com/).
- **🚀 Автопоиск настроек программ:** просто перетащите ярлык `.lnk` или `.exe` файл — ClearCore сам определит папки настроек в `AppData`, `Документах` и нужные ветки реестра.
- **📦 Папки + ZIP-архивы:** копирует актуальное состояние в `Storage\Games` и `Storage\Apps`, а также упаковывает снимки в `Storage\Archives\Backup_*.zip` с автоочисткой старых архивов.
- **🛡️ Безопасный режим (`Only Constructive`):** не перезатирает уже существующий бэкап, если исходные файлы на диске были случайно удалены.
- **🔄 Умное восстановление:** при переносе на чистую Windows автоматически подстраивает `%USERPROFILE%`, `%APPDATA%`, `%LOCALAPPDATA%`, буквы дисков и перенаправления, а также генерирует `ВОССТАНОВИТЬ_ВРУЧНУЮ.bat` и `ИНСТРУКЦИЯ_КУДА_КИДАТЬ.txt` в каждом бэкапе.
- **☁️ Облачная синхронизация:** встроенная поддержка **Rclone** для автоматической выгрузки бэкапов в Google Drive, OneDrive, MEGA, S3 и другие облака.
- **🎨 Современный интерфейс:** тёмная и светлая темы, анимированный фон созвездий, русский и английский языки.

---

<h2><code> БЫСТРЫЙ СТАРТ </code></h2>

1. Скачайте готовый **`ClearCore.exe`** со страницы **[Releases](https://github.com/reonsyy/ClearCore/releases/latest)**.
2. Положите его в любую папку (программа портативная — рядом автоматически появятся `config.json` и папка `Storage\`).
3. Запустите **`ClearCore.exe`**.
   > Для резервного копирования или восстановления путей внутри `C:\Program Files\` и системных веток реестра `HKLM` запускайте программу **от имени администратора**.

---

<h2><code> ПОДРОБНОСТИ И СБОРКА ИЗ ИСХОДНИКОВ </code></h2>

<details>
<summary><em><code> Нажмите, чтобы раскрыть инструкцию по сборке и структуре проекта </code></em></summary>

### Сборка без Visual Studio
Проект собирается встроенным в любую Windows 10/11 компилятором C# (`csc.exe` из `.NET Framework 4.0`):

```bat
_source\build_csc.bat
```

Либо через PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File _source\build.ps1
```

### Структура репозитория
- `_source/` — весь исходный код на C# / WPF, локализация (`RU` / `EN`), иконки и скрипты сборки
- `_source/Install_Auto_Tasks.bat` — настройка автозапуска бэкапов через Планировщик задач Windows
- `assets/` — графика и баннер репозитория

</details>

---

<div align="center">
  <sub>Сделано на чистом C# / WPF • <a href="LICENSE">MIT License</a></sub>
</div>
