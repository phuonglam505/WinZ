# WinZ — Ultra-Light Native Archive Manager for Windows 10 & 11

**WinZ v5.1.0** is a fast, free, open-source archive manager for Windows written in **Pure C++20 Win32 API** and statically linked with **libarchive 3.7.7** (`zlib`, `liblzma/xz`, `zstd`, and Windows CNG/bcrypt).

- **Website**: https://phuonglam505.github.io/winz.html (`phuonglam.io.vn`)
- **Email**: hophuonglam@outlook.com
- **Latest Release**: https://github.com/phuonglam505/WinZ/releases/latest

---

## Highlights
- **Single Self-Contained Native Binary**: `WinZ.exe` is only **~1.78 MB** (~19 MB RAM), zero `.NET` runtime, zero external `7z.exe` or `.dll` dependencies.
- **Native libarchive 3.7.7 Core (BSD-2-Clause)**:
  - **Read & Extract**: `.zip`, `.rar` (RAR4/RAR5), `.7z`, `.tar`, `.gz`/`.tgz`, `.xz`/`.txz`, `.zst`/`.tzst`, `.lzma`, `.cab`, `.iso`, `.lha`, `.deb`, `.rpm`, `.cpio`, `.jar`, `.apk`, and more.
  - **Create**: `.7z` (LZMA2), `.zip`, `.tar.gz`, `.tar.xz`, `.tar.zst`.
  - Byte-accurate live progress (`%`, `MB/s`, `ETA`), instant Pause/Cancel, Zip Slip & symlink protection, and `\\?\` Long Path support.
- **60 Custom Multi-Resolution Icons (16px–256px)**: Automatically associated with 65+ archive, ISO, and virtual disk formats.
- **Unified 0ms Context Menu**: Clean `WinZ ►` cascading menu on Windows 10 & Windows 11 (with optional Windows 11 Classic Menu toggle).
- **72 Official National Languages**: English (default), Vietnamese, Chinese (SC/TC), Japanese, Korean, Thai, Hindi, French, German, Spanish, Portuguese, Russian, Italian, Indonesian, Arabic, Turkish, Polish, Dutch, Ukrainian, Czech, Slovak, Hungarian, Romanian, Bulgarian, Greek, Swedish, Norwegian, Danish, Finnish, Icelandic, Estonian, Latvian, Lithuanian, Croatian, Serbian, Slovenian, Bosnian, Macedonian, Albanian, Belarusian, Georgian, Armenian, Azerbaijani, Kazakh, Uzbek, Turkmen, Kyrgyz, Tajik, Mongolian, Malay, Filipino, Burmese, Khmer, Lao, Bengali, Urdu, Nepali, Sinhala, Tamil, Persian, Pashto, Hebrew, Swahili, Amharic, Somali, Afrikaans, Maltese, Irish, Luxembourgish, Catalan, and Haitian Creole.
- **Built-in About & Auto-Update**: Automatically detects new GitHub releases on startup and downloads/installs updates directly inside the About dialog.

---

## Repository Structure
```text
WinZ/
├── build.ps1                      # One-command MSVC x64 /MT build (WinZ.exe + Portable ZIP + Setup EXE)
├── scripts/
│   └── build-libarchive.ps1       # Builds static zlib, xz (liblzma), zstd, and libarchive 3.7.7
├── cpp/
│   ├── src/
│   │   ├── main.cpp               # Native Win32 UI, Progress, Settings & About/Update dialogs
│   │   ├── setup_main.cpp         # Clean zero-shell Win32 COM installer & uninstaller
│   │   ├── archive_engine.h       # In-process libarchive reader/writer/tester/deleter
│   │   ├── shell_reg.h            # HKCU file associations (60 icons) & 0ms WinZ ► context menu
│   │   ├── formats.h              # 65+ archive & disk image format definitions
│   │   ├── i18n.h                 # 16-language localization table
│   │   └── updater.h              # WinHTTP GitHub release checker & downloader
│   └── res/
│       ├── winz.rc / setup.rc     # Embedded icons, manifest, and VS_VERSION_INFO
│       └── winz.manifest          # Common Controls v6, PerMonitorV2 DPI, longPathAware
├── assets/icons/                  # 60 bespoke multi-resolution .ico files
└── src/WinZ.IconGen/              # Icon generator tool
```

---

## Build from Source (Windows x64)
Requires **Visual Studio 2022 Build Tools** (MSVC x64 + CMake + Ninja).

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Outputs in `dist\`:
- `dist\WinZ\WinZ.exe` — self-contained executable
- `dist\WinZ-v5.1.0-Portable.zip` — portable package
- `dist\WinZ-Setup.exe` — single-file Win32 COM installer & uninstaller
- `dist\SHA256SUMS.txt` — SHA-256 verification hashes

---

## Open-Source Credits
- **libarchive** (BSD-2-Clause), **zlib** (zlib License), **XZ Utils / liblzma** (0BSD), **Zstandard** (BSD-3-Clause)
- **Win32 API, Common Controls v6, WinHTTP & CNG/bcrypt** — Microsoft
