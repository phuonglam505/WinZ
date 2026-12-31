<div align="center">

# WinZ — Ultra-Light Native Archive Manager for Windows 10 & 11
### Trình quản lý tệp nén siêu nhẹ chuẩn Windows 10 & 11 (Thuần C++20 Win32 + libarchive)

[![Version](https://img.shields.io/badge/Version-v5.1.0-2563eb?style=flat-square)](https://github.com/phuonglam505/WinZ/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20x64-0ea5e9?style=flat-square)](https://github.com/phuonglam505/WinZ/releases/latest)
[![Core](https://img.shields.io/badge/Core-libarchive%203.7.7%20(BSD--2)-10b981?style=flat-square)](https://libarchive.org/)
[![Languages](https://img.shields.io/badge/Languages-72%20Official%20Languages-6366f1?style=flat-square)](#english)

**Language / Ngôn ngữ:** [English](#english) · [Tiếng Việt](#tiếng-việt)

**Website:** https://www.phuonglam.github.io/winz.html (`https://phuonglam.io.vn/winz.html`) · **Email:** hophuonglam@outlook.com

</div>

---

<a id="english"></a>
## English

**WinZ v5.1.0** is a fast, free, open-source archive manager for Windows written in **Pure C++20 Win32 API** and statically linked with **libarchive 3.7.7** (`zlib`, `liblzma/xz`, `zstd`, and Windows CNG/bcrypt).

### Highlights
- **Single Self-Contained Native Binary**: `WinZ.exe` is only **1.89 MB** (~19 MB RAM), with **zero** `.NET` runtime and **zero** external `7z.exe` or `.dll` dependencies.
- **In-Process libarchive 3.7.7 Core (BSD-2-Clause)**:
  - **Read & Extract**: `.zip`, `.rar` (RAR4/RAR5), `.7z`, `.tar`, `.gz`/`.tgz`, `.xz`/`.txz`, `.zst`/`.tzst`, `.lzma`, `.cab`, `.iso`, `.lha`, `.deb`, `.rpm`, `.cpio`, `.jar`, `.apk`, and more.
  - **Create**: `.7z` (LZMA2), `.zip`, `.tar.gz`, `.tar.xz`, `.tar.zst`.
  - Byte-accurate live progress (`%`, `MB/s`, `ETA`), instant Pause/Cancel, Zip Slip & symlink protection, and `\\?\` Long Path support.
- **60 Custom Multi-Resolution Icons (16px–256px)**: Automatically associated with 65+ archive, ISO, and virtual disk formats.
- **Unified 0ms Context Menu (`WinZ ►`)**: Instant right-click menu on Windows 10 & Windows 11 (including optional Windows 11 Classic Menu toggle).
- **72 Official National Languages**: English (default), Vietnamese, Chinese (SC/TC), Japanese, Korean, Thai, Hindi, French, German, Spanish, Portuguese, Russian, Italian, Indonesian, Arabic, Turkish, Polish, Dutch, Ukrainian, Czech, Slovak, Hungarian, Romanian, Bulgarian, Greek, Swedish, Norwegian, Danish, Finnish, Icelandic, Estonian, Latvian, Lithuanian, Croatian, Serbian, Slovenian, Bosnian, Macedonian, Albanian, Belarusian, Georgian, Armenian, Azerbaijani, Kazakh, Uzbek, Turkmen, Kyrgyz, Tajik, Mongolian, Malay, Filipino, Burmese, Khmer, Lao, Bengali, Urdu, Nepali, Sinhala, Tamil, Persian, Pashto, Hebrew, Swahili, Amharic, Somali, Afrikaans, Maltese, Irish, Luxembourgish, Catalan, and Haitian Creole.
- **Built-in About & Auto-Update**: Silently checks GitHub Releases on startup and downloads/installs updates directly inside the About dialog.

### Download (v5.1.0)
- **Portable ZIP (Recommended — 1.98 MB)**: [WinZ-v5.1.0-Portable.zip](https://github.com/phuonglam505/WinZ/releases/download/v5.1.0/WinZ-v5.1.0-Portable.zip)
- **Single-File Installer (2.42 MB)**: [WinZ-Setup.exe](https://github.com/phuonglam505/WinZ/releases/download/v5.1.0/WinZ-Setup.exe)
- **Checksums**: [SHA256SUMS.txt](https://github.com/phuonglam505/WinZ/releases/download/v5.1.0/SHA256SUMS.txt)

### Repository Structure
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
│   │   ├── i18n.h                 # 72 official national languages table
│   │   └── updater.h              # WinHTTP GitHub release checker & downloader
│   └── res/
│       ├── winz.rc / setup.rc     # Embedded icons, manifest, and VS_VERSION_INFO
│       └── winz.manifest          # Common Controls v6, PerMonitorV2 DPI, longPathAware
├── assets/icons/                  # 60 bespoke multi-resolution .ico files
└── src/WinZ.IconGen/              # Icon generator tool
```

### Build from Source (Windows x64)
Requires **Visual Studio 2022 Build Tools** (MSVC x64 + CMake + Ninja):
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

### Open-Source Credits
- **libarchive** (BSD-2-Clause), **zlib** (zlib License), **XZ Utils / liblzma** (0BSD), **Zstandard** (BSD-3-Clause)
- **Win32 API, Common Controls v6, WinHTTP & CNG/bcrypt** — Microsoft

---

<a id="tiếng-việt"></a>
## Tiếng Việt

**WinZ v5.1.0** là phần mềm nén và giải nén miễn phí, mã nguồn mở dành cho Windows 10 & Windows 11, viết thuần **C++20 Win32 API** và liên kết tĩnh lõi **libarchive 3.7.7** (`zlib`, `liblzma/xz`, `zstd`, và Windows CNG/bcrypt).

### Tính năng nổi bật
- **Một tệp thực thi duy nhất, siêu nhẹ**: `WinZ.exe` chỉ **1.89 MB** (~19 MB RAM), **không cần `.NET Runtime`**, **không cần `7z.exe` hay `.dll` bên ngoài**.
- **Lõi libarchive 3.7.7 tích hợp trực tiếp (BSD-2-Clause)**:
  - **Mở & Giải nén**: `.zip`, `.rar` (RAR4/RAR5), `.7z`, `.tar`, `.gz`/`.tgz`, `.xz`/`.txz`, `.zst`/`.tzst`, `.lzma`, `.cab`, `.iso`, `.lha`, `.deb`, `.rpm`, `.cpio`, `.jar`, `.apk`...
  - **Tạo tệp nén**: `.7z` (LZMA2), `.zip`, `.tar.gz`, `.tar.xz`, `.tar.zst`.
  - Hiển thị tiến trình mượt theo từng byte (`%`, tốc độ `MB/s`, thời gian còn lại `ETA`), Tạm dừng/Hủy tức thì, chống Zip Slip/Symlink độc hại và hỗ trợ đường dẫn dài `\\?\`.
- **60 Biểu tượng `.ico` đa độ phân giải (16px–256px)**: Tự động đặt lại biểu tượng cho hơn 65 định dạng tệp nén, ảnh đĩa ISO và đĩa máy ảo khi cài đặt hoặc nhấn 1 chạm trong Cài đặt.
- **Trình đơn chuột phải hợp nhất `WinZ ►` (0ms)**: Hiện tức thì không trễ kể cả với file ISO lớn, gộp Giải nén & Nén nhanh trong một menu duy nhất, kèm tùy chọn bật menu đầy đủ trên Windows 11.
- **Hỗ trợ 72 ngôn ngữ chính thức các quốc gia**: Mặc định Tiếng Anh (đồng bộ giữa bộ cài và ứng dụng), hỗ trợ đầy đủ Tiếng Việt và 70 ngôn ngữ chính thức khác trên toàn thế giới (Châu Á, Châu Âu, Trung Đông, Châu Phi, Châu Mỹ).
- **Form Giới thiệu & Tự động cập nhật**: Tự động kiểm tra bản phát hành mới trên GitHub khi khởi động, cho phép tải và cài đặt bản mới trực tiếp ngay trong hộp thoại Giới thiệu.

### Tải về & Cài đặt (v5.1.0)
- **Bản Portable ZIP (Khuyên dùng — 1.98 MB)**: [WinZ-v5.1.0-Portable.zip](https://github.com/phuonglam505/WinZ/releases/download/v5.1.0/WinZ-v5.1.0-Portable.zip)
  *(Giải nén rồi mở `WinZ.exe` dùng ngay; vào **Cài đặt → Áp dụng & Đặt lại biểu tượng** để gắn 60 icon & menu chuột phải 1 chạm.)*
- **Bộ cài đơn tệp Win32 COM (2.42 MB)**: [WinZ-Setup.exe](https://github.com/phuonglam505/WinZ/releases/download/v5.1.0/WinZ-Setup.exe)
- **Mã kiểm tra toàn vẹn**: [SHA256SUMS.txt](https://github.com/phuonglam505/WinZ/releases/download/v5.1.0/SHA256SUMS.txt)

### Tự biên dịch từ mã nguồn (Windows x64)
Yêu cầu **Visual Studio 2022 Build Tools** (MSVC x64 + CMake + Ninja):
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
Kết quả đầu ra nằm trong thư mục `dist\`: `WinZ.exe`, `WinZ-v5.1.0-Portable.zip`, `WinZ-Setup.exe` và `SHA256SUMS.txt`.

### Liên hệ & Mã nguồn mở
- **Website**: https://www.phuonglam.github.io/winz.html (`https://phuonglam.io.vn/winz.html`)
- **Email**: hophuonglam@outlook.com
- **Mã nguồn đã dùng**: `libarchive 3.7.7` (BSD-2-Clause), `zlib`, `liblzma (xz)`, `zstd`, `Win32 API / WinHTTP / CNG`.
