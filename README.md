# WinZ Archiver

Phần mềm nén và giải nén miễn phí, mã nguồn mở cho Windows sử dụng **lõi 7-Zip (LGPL)** kết hợp **giao diện phong cách WinRAR cổ điển**, đi kèm bộ **22 biểu tượng `.ico` đa độ phân giải**, **tùy chỉnh menu chuột phải Windows 10 & Windows 11**, và **16 ngôn ngữ phổ biến**.

## Tính năng nổi bật
- **Giao diện phong cách WinRAR**: Thanh công cụ biểu tượng lớn (`Nén`, `Giải nén`, `Kiểm tra`, `Xem tệp`, `Xóa`, `Tìm kiếm`, `Wizard`, `Thông tin`, `Cài đặt`), cây thư mục, danh sách chi tiết, kéo thả (Drag & Drop), phím tắt quen thuộc (`Alt+A`, `Alt+E`, `Alt+T`, `Alt+I`, `F3`, `F5`, `Del`, `Backspace`).
- **Lõi mã nguồn mở 7-Zip**:
  - **Tạo tệp nén**: `.7z`, `.zip`, `.tar`, `.gz`, `.bz2`, `.xz`, `.wim` (hỗ trợ mức nén `Store` → `Ultra`, chia nhỏ tệp, nén khối Solid, mật khẩu AES-256 & mã hóa tên tệp).
  - **Mở & giải nén**: `.zip`, `.rar`, `.7z`, `.tar`, `.gz`, `.gzip`, `.bz2`, `.xz`, `.tgz`, `.tbz2`, `.txz`, `.iso`, `.cab`, `.wim`, `.zst`, `.lzma`, `.arj`, `.lzh`, `.jar`, `.apk`, `.dmg`, `.deb`, `.rpm`.
- **22 Icon đa độ phân giải (16px–256px) & Tự động đặt lại Icon khi cài đặt**:
  - Icon riêng sắc nét cho từng định dạng tệp nén (`zip.ico`, `rar.ico`, `7z.ico`, `tar.ico`, `gz.ico`, `bz2.ico`, `xz.ico`, `iso.ico`, `cab.ico`, `wim.ico`, `zst.ico`, `apk.ico`, `jar.ico`, ...).
  - Tự động đăng ký liên kết định dạng và làm mới Windows Explorer (`SHChangeNotify`) ngay khi cài đặt.
- **Tùy chỉnh Menu chuột phải Windows 10 & Windows 11**:
  - **Menu truyền thống Windows 10**: Hỗ trợ gộp gọn thành menu con `WinZ ►` (giống WinRAR) hoặc hiển thị trực tiếp các lệnh.
  - **Menu kiểu mới Windows 11**: Hỗ trợ giữ menu hiện đại mặc định của Windows 11 hoặc bật chế độ menu đầy đủ trực tiếp khi chuột phải (kèm nút khởi động lại Explorer ngay trong cài đặt).
- **Hỗ trợ 16 ngôn ngữ phổ biến**:
  - Tiếng Việt, English, 中文 (简体), 中文 (繁體), 日本語, 한국어, Français, Deutsch, Español, Português, Русский, Italiano, ภาษาไทย, Bahasa Indonesia, العربية, हिन्दी.

## Tải về & Cài đặt
- Tải file cài đặt **`WinZ-Setup.exe`** tại trang [GitHub Releases](https://github.com/phuonglam505/WinZ/releases/latest) hoặc [phuonglam505.github.io/winz.html](https://phuonglam505.github.io/winz.html).
- Chạy `WinZ-Setup.exe` để cài đặt tự động (hỗ trợ chọn ngôn ngữ, đặt lại icon tệp nén, tùy chọn menu chuột phải Windows 10 / Windows 11).

## Tự biên dịch từ mã nguồn (.NET 9 SDK)
```powershell
.\build.ps1
```
Kết quả biên dịch:
- `dist\WinZ\WinZ.exe` (bản portable)
- `dist\WinZ-Setup.exe` (file cài đặt đồ họa trọn gói)
