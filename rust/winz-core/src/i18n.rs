#[derive(Debug, Clone, Copy)]
pub struct LangOption {
    pub code: &'static str,
    pub native: &'static str,
    pub english: &'static str,
}

pub const SUPPORTED_LANGUAGES: &[LangOption] = &[
    LangOption { code: "vi",    native: "Tiếng Việt",       english: "Vietnamese" },
    LangOption { code: "en",    native: "English",          english: "English" },
    LangOption { code: "zh-CN", native: "中文 (简体)",       english: "Chinese (Simplified)" },
    LangOption { code: "zh-TW", native: "中文 (繁體)",       english: "Chinese (Traditional)" },
    LangOption { code: "ja",    native: "日本語",            english: "Japanese" },
    LangOption { code: "ko",    native: "한국어",            english: "Korean" },
    LangOption { code: "fr",    native: "Français",         english: "French" },
    LangOption { code: "de",    native: "Deutsch",          english: "German" },
    LangOption { code: "es",    native: "Español",          english: "Spanish" },
    LangOption { code: "pt",    native: "Português",        english: "Portuguese" },
    LangOption { code: "ru",    native: "Русский",          english: "Russian" },
    LangOption { code: "it",    native: "Italiano",         english: "Italian" },
    LangOption { code: "th",    native: "ภาษาไทย",          english: "Thai" },
    LangOption { code: "id",    native: "Bahasa Indonesia", english: "Indonesian" },
    LangOption { code: "ar",    native: "العربية",          english: "Arabic" },
    LangOption { code: "hi",    native: "हिन्दी",             english: "Hindi" },
];

pub fn tr(lang: &str, key: &str) -> &'static str {
    let vi = lang.eq_ignore_ascii_case("vi");
    match key {
        "app_title"        => if vi { "WinZ — Trình quản lý tệp nén" } else { "WinZ — Archive Manager" },
        "tb_add"           => if vi { "Nén" } else { "Add" },
        "tb_extract"       => if vi { "Giải nén" } else { "Extract" },
        "tb_test"          => if vi { "Kiểm tra" } else { "Test" },
        "tb_delete"        => if vi { "Xóa" } else { "Delete" },
        "tb_info"          => if vi { "Thông tin" } else { "Info" },
        "tb_password"      => if vi { "Mật khẩu" } else { "Password" },
        "tb_settings"      => if vi { "Cài đặt" } else { "Settings" },
        "tb_update"        => if vi { "Cập nhật" } else { "Update" },
        "btn_up"           => if vi { "↑ Lên" } else { "↑ Up" },
        "btn_open"         => if vi { "Mở tệp nén" } else { "Open Archive" },
        "btn_preview"      => if vi { "Xem nhanh" } else { "Preview" },
        "col_name"         => if vi { "Tên" } else { "Name" },
        "col_size"         => if vi { "Kích thước" } else { "Size" },
        "col_packed"       => if vi { "Đã nén" } else { "Packed" },
        "col_ratio"        => if vi { "Tỷ lệ" } else { "Ratio" },
        "col_type"         => if vi { "Loại" } else { "Type" },
        "col_modified"     => if vi { "Ngày sửa đổi" } else { "Modified" },
        "col_crc"          => if vi { "CRC32" } else { "CRC32" },
        "ctx_open"         => if vi { "Mở bằng WinZ" } else { "Open with WinZ" },
        "ctx_extract_here" => if vi { "Giải nén tại đây" } else { "Extract Here" },
        "ctx_extract_dir"  => if vi { "Giải nén vào thư mục riêng" } else { "Extract to folder\\" },
        "ctx_extract"      => if vi { "Giải nén đến thư mục..." } else { "Extract files..." },
        "ctx_test"         => if vi { "Kiểm tra" } else { "Test archive" },
        "ctx_add"          => if vi { "Thêm vào tệp nén..." } else { "Add to archive..." },
        "ctx_quick_7z"     => if vi { "Nén nhanh thành .7z" } else { "Quick compress to .7z" },
        "ctx_quick_zip"    => if vi { "Nén nhanh thành .zip" } else { "Quick compress to .zip" },
        "engine_ready"     => if vi { "Lõi 7-Zip: Sẵn sàng" } else { "7-Zip Core: Ready" },
        "engine_missing"   => if vi { "Lõi 7-Zip: Chưa tìm thấy!" } else { "7-Zip Core: Not found!" },
        _ => "",
    }
}
