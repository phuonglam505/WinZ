using WinZ.Core.Settings;

namespace WinZ.Core.Localization;

public sealed record LanguageOption(string Code, string NativeName, string EnglishName);

public static class LocalizationService
{
    public static readonly IReadOnlyList<LanguageOption> SupportedLanguages =
    [
        new("vi",    "Tiếng Việt",        "Vietnamese"),
        new("en",    "English",           "English"),
        new("zh-CN", "中文 (简体)",        "Chinese (Simplified)"),
        new("zh-TW", "中文 (繁體)",        "Chinese (Traditional)"),
        new("ja",    "日本語",             "Japanese"),
        new("ko",    "한국어",             "Korean"),
        new("fr",    "Français",          "French"),
        new("de",    "Deutsch",           "German"),
        new("es",    "Español",           "Spanish"),
        new("pt",    "Português",         "Portuguese"),
        new("ru",    "Русский",           "Russian"),
        new("it",    "Italiano",          "Italian"),
        new("th",    "ภาษาไทย",           "Thai"),
        new("id",    "Bahasa Indonesia",  "Indonesian"),
        new("ar",    "العربية",           "Arabic"),
        new("hi",    "हिन्दी",              "Hindi"),
    ];

    public static string CurrentLanguage { get; private set; } = AppSettings.Current.LanguageCode;
    public static event Action? LanguageChanged;

    public static void SetLanguage(string code)
    {
        if (!Dict.ContainsKey(code)) code = "en";
        CurrentLanguage = code;
        AppSettings.Current.LanguageCode = code;
        AppSettings.Current.Save();
        LanguageChanged?.Invoke();
    }

    public static string T(string key)
    {
        if (Dict.TryGetValue(CurrentLanguage, out var map) && map.TryGetValue(key, out string? v)) return v;
        if (Dict["vi"].TryGetValue(key, out string? vi)) return vi;
        return key;
    }

    private static readonly Dictionary<string, Dictionary<string, string>> Dict = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vi"] = new()
        {
            ["AppTitle"] = "WinZ - Trình quản lý tệp nén",
            ["TbAdd"] = "Nén", ["TbExtract"] = "Giải nén", ["TbTest"] = "Kiểm tra",
            ["TbDelete"] = "Xóa", ["TbInfo"] = "Thông tin", ["TbPassword"] = "Mật khẩu",
            ["TbSettings"] = "Cài đặt", ["BtnUp"] = "↑ Lên", ["BtnPreview"] = "Xem nhanh",
            ["ColName"] = "Tên", ["ColSize"] = "Kích thước", ["ColPacked"] = "Đã nén",
            ["ColRatio"] = "Tỷ lệ", ["ColType"] = "Loại", ["ColModified"] = "Ngày sửa đổi", ["ColCrc"] = "CRC32",
            ["CtxOpen"] = "Mở bằng WinZ",
            ["CtxAdd"] = "Thêm vào tệp nén...",
            ["CtxQuick7z"] = "Nén nhanh thành .7z",
            ["CtxQuickZip"] = "Nén nhanh thành .zip",
            ["CtxExtractGroup"] = "WinZ - Giải nén",
            ["CtxExtract"] = "Giải nén đến thư mục...",
            ["CtxExtractHere"] = "Giải nén tại đây",
            ["CtxExtractFolder"] = "Giải nén vào thư mục riêng",
            ["EngineReady"] = "Lõi 7-Zip: Sẵn sàng",
            ["EngineMissing"] = "Lõi 7-Zip: Chưa tìm thấy!",
            ["MsgApplied"] = "Đã lưu cài đặt, cập nhật trình đơn chuột phải và đặt lại biểu tượng WinZ cho {0} định dạng tệp nén!",
            ["MsgUnregistered"] = "Đã gỡ toàn bộ liên kết tệp nén và trình đơn chuột phải của WinZ.",
        },
        ["en"] = new()
        {
            ["AppTitle"] = "WinZ - Archive Manager",
            ["TbAdd"] = "Add", ["TbExtract"] = "Extract", ["TbTest"] = "Test",
            ["TbDelete"] = "Delete", ["TbInfo"] = "Info", ["TbPassword"] = "Password",
            ["TbSettings"] = "Settings", ["BtnUp"] = "↑ Up", ["BtnPreview"] = "Preview",
            ["ColName"] = "Name", ["ColSize"] = "Size", ["ColPacked"] = "Packed",
            ["ColRatio"] = "Ratio", ["ColType"] = "Type", ["ColModified"] = "Modified", ["ColCrc"] = "CRC32",
            ["CtxOpen"] = "Open with WinZ",
            ["CtxAdd"] = "Add to archive...",
            ["CtxQuick7z"] = "Quick compress to .7z",
            ["CtxQuickZip"] = "Quick compress to .zip",
            ["CtxExtractGroup"] = "WinZ - Extract",
            ["CtxExtract"] = "Extract files...",
            ["CtxExtractHere"] = "Extract Here",
            ["CtxExtractFolder"] = "Extract to folder\\",
            ["EngineReady"] = "7-Zip Core: Ready",
            ["EngineMissing"] = "7-Zip Core: Not found!",
            ["MsgApplied"] = "Settings saved, context menu updated, and WinZ icons reset for {0} archive formats!",
            ["MsgUnregistered"] = "All WinZ file associations and context menus have been removed.",
        },
        ["zh-CN"] = new() { ["TbAdd"] = "添加", ["TbExtract"] = "解压", ["TbTest"] = "测试", ["TbDelete"] = "删除", ["TbInfo"] = "信息", ["TbPassword"] = "密码", ["TbSettings"] = "设置", ["BtnUp"] = "↑ 上级", ["BtnPreview"] = "预览", ["ColName"] = "名称", ["ColSize"] = "大小", ["ColPacked"] = "压缩后", ["ColRatio"] = "比率", ["ColType"] = "类型", ["ColModified"] = "修改日期" },
        ["zh-TW"] = new() { ["TbAdd"] = "壓縮", ["TbExtract"] = "解壓", ["TbTest"] = "測試", ["TbDelete"] = "刪除", ["TbInfo"] = "資訊", ["TbPassword"] = "密碼", ["TbSettings"] = "設定", ["BtnUp"] = "↑ 上層", ["BtnPreview"] = "預覽", ["ColName"] = "名稱", ["ColSize"] = "大小", ["ColPacked"] = "壓縮後", ["ColRatio"] = "比率", ["ColType"] = "類型", ["ColModified"] = "修改日期" },
        ["ja"]    = new() { ["TbAdd"] = "圧縮", ["TbExtract"] = "解凍", ["TbTest"] = "テスト", ["TbDelete"] = "削除", ["TbInfo"] = "情報", ["TbPassword"] = "パスワード", ["TbSettings"] = "設定", ["BtnUp"] = "↑ 上へ", ["BtnPreview"] = "プレビュー", ["ColName"] = "名前", ["ColSize"] = "サイズ", ["ColPacked"] = "圧縮後", ["ColRatio"] = "圧縮率", ["ColType"] = "種類", ["ColModified"] = "更新日時" },
        ["ko"]    = new() { ["TbAdd"] = "압축", ["TbExtract"] = "풀기", ["TbTest"] = "검사", ["TbDelete"] = "삭제", ["TbInfo"] = "정보", ["TbPassword"] = "암호", ["TbSettings"] = "설정", ["BtnUp"] = "↑ 상위", ["BtnPreview"] = "미리보기", ["ColName"] = "이름", ["ColSize"] = "크기", ["ColPacked"] = "압축크기", ["ColRatio"] = "비율", ["ColType"] = "유형", ["ColModified"] = "수정한 날짜" },
        ["fr"]    = new() { ["TbAdd"] = "Ajouter", ["TbExtract"] = "Extraire", ["TbTest"] = "Tester", ["TbDelete"] = "Supprimer", ["TbInfo"] = "Infos", ["TbPassword"] = "Mot de passe", ["TbSettings"] = "Paramètres", ["BtnUp"] = "↑ Haut", ["BtnPreview"] = "Aperçu", ["ColName"] = "Nom", ["ColSize"] = "Taille", ["ColPacked"] = "Compressé", ["ColRatio"] = "Taux", ["ColType"] = "Type", ["ColModified"] = "Modifié" },
        ["de"]    = new() { ["TbAdd"] = "Hinzufügen", ["TbExtract"] = "Entpacken", ["TbTest"] = "Testen", ["TbDelete"] = "Löschen", ["TbInfo"] = "Info", ["TbPassword"] = "Passwort", ["TbSettings"] = "Einstellungen", ["BtnUp"] = "↑ Hoch", ["BtnPreview"] = "Vorschau", ["ColName"] = "Name", ["ColSize"] = "Größe", ["ColPacked"] = "Gepackt", ["ColRatio"] = "Rate", ["ColType"] = "Typ", ["ColModified"] = "Geändert" },
        ["es"]    = new() { ["TbAdd"] = "Añadir", ["TbExtract"] = "Extraer", ["TbTest"] = "Probar", ["TbDelete"] = "Eliminar", ["TbInfo"] = "Info", ["TbPassword"] = "Contraseña", ["TbSettings"] = "Ajustes", ["BtnUp"] = "↑ Subir", ["BtnPreview"] = "Vista previa", ["ColName"] = "Nombre", ["ColSize"] = "Tamaño", ["ColPacked"] = "Comprimido", ["ColRatio"] = "Ratio", ["ColType"] = "Tipo", ["ColModified"] = "Modificado" },
        ["pt"]    = new() { ["TbAdd"] = "Adicionar", ["TbExtract"] = "Extrair", ["TbTest"] = "Testar", ["TbDelete"] = "Excluir", ["TbInfo"] = "Info", ["TbPassword"] = "Senha", ["TbSettings"] = "Ajustes", ["BtnUp"] = "↑ Acima", ["BtnPreview"] = "Prévia", ["ColName"] = "Nome", ["ColSize"] = "Tamanho", ["ColPacked"] = "Compactado", ["ColRatio"] = "Taxa", ["ColType"] = "Tipo", ["ColModified"] = "Modificado" },
        ["ru"]    = new() { ["TbAdd"] = "Добавить", ["TbExtract"] = "Извлечь", ["TbTest"] = "Тест", ["TbDelete"] = "Удалить", ["TbInfo"] = "Инфо", ["TbPassword"] = "Пароль", ["TbSettings"] = "Настройки", ["BtnUp"] = "↑ Вверх", ["BtnPreview"] = "Просмотр", ["ColName"] = "Имя", ["ColSize"] = "Размер", ["ColPacked"] = "Сжатый", ["ColRatio"] = "Сжатие", ["ColType"] = "Тип", ["ColModified"] = "Изменён" },
        ["it"]    = new() { ["TbAdd"] = "Aggiungi", ["TbExtract"] = "Estrai", ["TbTest"] = "Test", ["TbDelete"] = "Elimina", ["TbInfo"] = "Info", ["TbPassword"] = "Password", ["TbSettings"] = "Impostazioni", ["BtnUp"] = "↑ Su", ["BtnPreview"] = "Anteprima", ["ColName"] = "Nome", ["ColSize"] = "Dimensione", ["ColPacked"] = "Compresso", ["ColRatio"] = "Rapporto", ["ColType"] = "Tipo", ["ColModified"] = "Modificato" },
        ["th"]    = new() { ["TbAdd"] = "บีบอัด", ["TbExtract"] = "แตกไฟล์", ["TbTest"] = "ทดสอบ", ["TbDelete"] = "ลบ", ["TbInfo"] = "ข้อมูล", ["TbPassword"] = "รหัสผ่าน", ["TbSettings"] = "ตั้งค่า", ["BtnUp"] = "↑ ขึ้น", ["BtnPreview"] = "ดูตัวอย่าง", ["ColName"] = "ชื่อ", ["ColSize"] = "ขนาด", ["ColPacked"] = "หลังบีบอัด", ["ColRatio"] = "อัตราส่วน", ["ColType"] = "ชนิด", ["ColModified"] = "แก้ไขล่าสุด" },
        ["id"]    = new() { ["TbAdd"] = "Kompres", ["TbExtract"] = "Ekstrak", ["TbTest"] = "Uji", ["TbDelete"] = "Hapus", ["TbInfo"] = "Info", ["TbPassword"] = "Sandi", ["TbSettings"] = "Setelan", ["BtnUp"] = "↑ Naik", ["BtnPreview"] = "Pratinjau", ["ColName"] = "Nama", ["ColSize"] = "Ukuran", ["ColPacked"] = "Terkompresi", ["ColRatio"] = "Rasio", ["ColType"] = "Tipe", ["ColModified"] = "Diubah" },
        ["ar"]    = new() { ["TbAdd"] = "ضغط", ["TbExtract"] = "استخراج", ["TbTest"] = "فحص", ["TbDelete"] = "حذف", ["TbInfo"] = "معلومات", ["TbPassword"] = "كلمة المرور", ["TbSettings"] = "الإعدادات", ["BtnUp"] = "↑ أعلى", ["BtnPreview"] = "معاينة", ["ColName"] = "الاسم", ["ColSize"] = "الحجم", ["ColPacked"] = "المضغوط", ["ColRatio"] = "النسبة", ["ColType"] = "النوع", ["ColModified"] = "تاريخ التعديل" },
        ["hi"]    = new() { ["TbAdd"] = "जोड़ें", ["TbExtract"] = "निकालें", ["TbTest"] = "जांचें", ["TbDelete"] = "हटाएं", ["TbInfo"] = "जानकारी", ["TbPassword"] = "पासवर्ड", ["TbSettings"] = "सेटिंग्स", ["BtnUp"] = "↑ ऊपर", ["BtnPreview"] = "पूर्वावलोकन", ["ColName"] = "नाम", ["ColSize"] = "आकार", ["ColPacked"] = "संकुचित", ["ColRatio"] = "अनुपात", ["ColType"] = "प्रकार", ["ColModified"] = "संशोधित" },
    };
}
