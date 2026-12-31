#pragma once
#include <string>
#include <vector>
#include <algorithm>
#include <windows.h>

namespace winz {

struct LangInfo {
    const wchar_t* code;
    const wchar_t* display;
};

inline const std::vector<LangInfo>& GetSupportedLanguages() {
    static const std::vector<LangInfo> langs = {
        { L"en",    L"English (Default)" },
        { L"vi",    L"Ti\u1EBFng Vi\u1EC7t (Vietnamese)" },
        { L"zh-CN", L"\u4E2D\u6587 (\u7B80\u4F53) \u2014 Chinese (Simplified)" },
        { L"zh-TW", L"\u4E2D\u6587 (\u7E41\u9AD4) \u2014 Chinese (Traditional)" },
        { L"ja",    L"\u65E5\u672C\u8A9E \u2014 Japanese" },
        { L"ko",    L"\uD55C\uAD6D\uC5B4 \u2014 Korean" },
        { L"th",    L"\u0E20\u0E32\u0E29\u0E32\u0E44\u0E17\u0E22 \u2014 Thai" },
        { L"hi",    L"\u0939\u093F\u0928\u094D\u0926\u0940 \u2014 Hindi" },
        { L"fr",    L"Fran\u00E7ais \u2014 French" },
        { L"de",    L"Deutsch \u2014 German" },
        { L"es",    L"Espa\u00F1ol \u2014 Spanish" },
        { L"pt",    L"Portugu\u00EAs \u2014 Portuguese" },
        { L"ru",    L"\u0420\u0443\u0441\u0441\u043A\u0438\u0439 \u2014 Russian" },
        { L"it",    L"Italiano \u2014 Italian" },
        { L"id",    L"Bahasa Indonesia \u2014 Indonesian" },
        { L"ar",    L"\u0627\u0644\u0639\u0631\u0628\u064A\u0629 \u2014 Arabic" },
    };
    return langs;
}

inline std::wstring Utf8ToWide(const std::string& s) {
    if (s.empty()) return {};
    int len = MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), nullptr, 0);
    std::wstring out(len, L'\0');
    MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), out.data(), len);
    return out;
}

inline std::string WideToUtf8(const std::wstring& s) {
    if (s.empty()) return {};
    int len = WideCharToMultiByte(CP_UTF8, 0, s.data(), (int)s.size(), nullptr, 0, nullptr, nullptr);
    std::string out(len, '\0');
    WideCharToMultiByte(CP_UTF8, 0, s.data(), (int)s.size(), out.data(), len, nullptr, nullptr);
    return out;
}

inline std::wstring Tr(const std::wstring& lang, const char* key) {
    std::wstring l = lang;
    std::transform(l.begin(), l.end(), l.begin(), ::towlower);
    std::string k(key);

    auto en = [&]() -> const wchar_t* {
        if (k == "app_title")            return L"WinZ \u2014 Archive Manager";
        if (k == "btn_open")             return L"Open";
        if (k == "tb_add")               return L"Add";
        if (k == "tb_extract")           return L"Extract";
        if (k == "tb_test")              return L"Test";
        if (k == "tb_delete")            return L"Delete";
        if (k == "tb_info")              return L"Info";
        if (k == "tb_settings")          return L"Settings";
        if (k == "tb_about")             return L"About";
        if (k == "tb_update")            return L"Update";
        if (k == "btn_up")               return L"\u2191 Up";
        if (k == "filter_cue")           return L"Filter files...";
        if (k == "col_name")             return L"Name";
        if (k == "col_size")             return L"Size";
        if (k == "col_packed")           return L"Packed";
        if (k == "col_ratio")            return L"Ratio";
        if (k == "col_type")             return L"Type";
        if (k == "col_modified")         return L"Modified";
        if (k == "parent_folder")        return L"Parent folder";
        if (k == "folder")               return L"Folder";
        if (k == "file")                 return L"File";
        if (k == "ctx_open")             return L"Open with WinZ";
        if (k == "ctx_extract_here")     return L"Extract Here";
        if (k == "ctx_extract_dir")      return L"Extract to folder\\";
        if (k == "ctx_extract")          return L"Extract files...";
        if (k == "ctx_test")             return L"Test archive";
        if (k == "ctx_add")              return L"Add to archive...";
        if (k == "ctx_quick_7z")         return L"Quick compress to .7z";
        if (k == "ctx_quick_zip")        return L"Quick compress to .zip";
        if (k == "btn_browse")           return L"Browse...";
        if (k == "btn_ok")               return L"OK";
        if (k == "btn_cancel")           return L"Cancel";
        if (k == "btn_close")            return L"Close";
        if (k == "btn_pause")            return L"Pause";
        if (k == "btn_resume")           return L"Resume";
        if (k == "btn_bg")               return L"Background";
        if (k == "lbl_speed")            return L"Speed:";
        if (k == "lbl_eta")              return L"ETA:";
        if (k == "setup_title")          return L"WinZ v5.0.1 Setup";
        if (k == "setup_sub")            return L"Ultra-light Pure C++ Win32 \u2022 libarchive Core \u2022 60 Icons \u2022 16 Languages";
        if (k == "setup_lang")           return L"Setup & App Language:";
        if (k == "setup_dir")            return L"Destination folder:";
        if (k == "setup_opt_icons")      return L"Reset 60 archive && disk image icons (.zip, .rar, .7z, .iso, .wim...)";
        if (k == "setup_opt_menu")       return L"Add unified 'WinZ \u25BA' context menu (Extract && Compress, 0ms)";
        if (k == "setup_opt_win11")      return L"Windows 11: Show full classic context menu directly on right-click";
        if (k == "setup_opt_short")      return L"Create Desktop and Start Menu shortcuts";
        if (k == "setup_opt_launch")     return L"Launch WinZ after installation completes";
        if (k == "setup_btn_in")         return L"Install";
        if (k == "setup_done_in")        return L"WinZ v5.0.1 has been installed successfully!";
        if (k == "uninst_title")         return L"Uninstall WinZ v5.0.1";
        if (k == "uninst_sub")           return L"Completely remove WinZ, file associations, and context menus";
        if (k == "uninst_desc")          return L"Click 'Uninstall' to cleanly remove WinZ and restore default Windows icons.";
        if (k == "uninst_btn")           return L"Uninstall";
        if (k == "uninst_done")          return L"WinZ has been completely uninstalled!";
        if (k == "set_title")            return L"WinZ Settings \u2014 Language, Context Menu & Icons";
        if (k == "set_apply")            return L"Apply && Reset Icons";
        if (k == "set_unreg")            return L"Unregister All";
        if (k == "set_restart_exp")      return L"Restart Explorer (Win 11 Menu)";
        if (k == "msg_applied")          return L"Settings saved, context menu updated, and 60 icons refreshed!";
        if (k == "about_title")          return L"About WinZ & Software Update";
        if (k == "about_desc")           return L"Ultra-lightweight Pure C++ Win32 archive manager powered by libarchive.";
        if (k == "about_website")        return L"Website:";
        if (k == "about_email")          return L"Email:";
        if (k == "about_github")         return L"Source Code:";
        if (k == "about_os_hdr")         return L"Open-Source Libraries & Credits";
        if (k == "about_os_body")        return L"\u2022 libarchive 3.7.7 (BSD-2-Clause) + zlib + liblzma (xz) + zstd\r\n\u2022 Win32 API, Common Controls v6, WinHTTP & CNG/bcrypt \u2014 Microsoft\r\n\u2022 WinZ Native Archiver & 60 Custom Icons \u2014 phuonglam505";
        if (k == "about_upd_hdr")        return L"Software Update";
        if (k == "about_checking")       return L"Checking GitHub for updates...";
        if (k == "about_uptodate")       return L"You are using the latest version (v5.0.1).";
        if (k == "about_new_ver")        return L"New version available: ";
        if (k == "about_check_err")      return L"Could not connect to GitHub to check for updates.";
        if (k == "about_btn_check")      return L"Check Now";
        if (k == "about_btn_download")   return L"Download && Install";
        if (k == "about_downloading")    return L"Downloading update...";
        if (k == "about_dl_err")         return L"Download failed. Opening GitHub release page...";
        if (k == "del_confirm")          return L"Move selected item(s) to Recycle Bin / Delete from archive?";
        return L"";
    };

    if (l == L"vi") {
        if (k == "app_title")            return L"WinZ \u2014 Tr\u00ECnh qu\u1EA3n l\u00FD t\u1EC7p n\u00E9n";
        if (k == "btn_open")             return L"M\u1EDF t\u1EC7p";
        if (k == "tb_add")               return L"N\u00E9n";
        if (k == "tb_extract")           return L"Gi\u1EA3i n\u00E9n";
        if (k == "tb_test")              return L"Ki\u1EC3m tra";
        if (k == "tb_delete")            return L"X\u00F3a";
        if (k == "tb_info")              return L"Th\u00F4ng tin";
        if (k == "tb_settings")          return L"C\u00E0i \u0111\u1EB7t";
        if (k == "tb_about")             return L"Gi\u1EDBi thi\u1EC7u";
        if (k == "tb_update")            return L"C\u1EADp nh\u1EADt";
        if (k == "btn_up")               return L"\u2191 L\u00EAn";
        if (k == "filter_cue")           return L"L\u1ECDc nhanh t\u1EC7p...";
        if (k == "col_name")             return L"T\u00EAn";
        if (k == "col_size")             return L"K\u00EDch th\u01B0\u1EDBc";
        if (k == "col_packed")           return L"\u0110\u00E3 n\u00E9n";
        if (k == "col_ratio")            return L"T\u1EF7 l\u1EC7";
        if (k == "col_type")             return L"Lo\u1EA1i";
        if (k == "col_modified")         return L"Ng\u00E0y s\u1EEDa \u0111\u1ED5i";
        if (k == "parent_folder")        return L"Th\u01B0 m\u1EE5c cha";
        if (k == "folder")               return L"Th\u01B0 m\u1EE5c";
        if (k == "file")                 return L"T\u1EC7p tin";
        if (k == "ctx_open")             return L"M\u1EDF b\u1EB1ng WinZ";
        if (k == "ctx_extract_here")     return L"Gi\u1EA3i n\u00E9n t\u1EA1i \u0111\u00E2y";
        if (k == "ctx_extract_dir")      return L"Gi\u1EA3i n\u00E9n v\u00E0o th\u01B0 m\u1EE5c ri\u00EAng";
        if (k == "ctx_extract")          return L"Gi\u1EA3i n\u00E9n \u0111\u1EBFn th\u01B0 m\u1EE5c...";
        if (k == "ctx_test")             return L"Ki\u1EC3m tra";
        if (k == "ctx_add")              return L"Th\u00EAm v\u00E0o t\u1EC7p n\u00E9n...";
        if (k == "ctx_quick_7z")         return L"N\u00E9n nhanh th\u00E0nh .7z";
        if (k == "ctx_quick_zip")        return L"N\u00E9n nhanh th\u00E0nh .zip";
        if (k == "btn_browse")           return L"Duy\u1EC7t...";
        if (k == "btn_ok")               return L"\u0110\u1ED3ng \u00FD";
        if (k == "btn_cancel")           return L"H\u1EE7y b\u1ECF";
        if (k == "btn_close")            return L"\u0110\u00F3ng";
        if (k == "btn_pause")            return L"T\u1EA1m d\u1EEBng";
        if (k == "btn_resume")           return L"Ti\u1EBFp t\u1EE5c";
        if (k == "btn_bg")               return L"Ch\u1EA1y n\u1EC1n";
        if (k == "lbl_speed")            return L"T\u1ED1c \u0111\u1ED9:";
        if (k == "lbl_eta")              return L"C\u00F2n l\u1EA1i:";
        if (k == "setup_title")          return L"C\u00E0i \u0111\u1EB7t WinZ v5.0.1";
        if (k == "setup_sub")            return L"C++ Win32 si\u00EAu nh\u1EB9 \u2022 L\u00F5i libarchive \u2022 60 Bi\u1EC3u t\u01B0\u1EE3ng \u2022 16 Ng\u00F4n ng\u1EEF";
        if (k == "setup_lang")           return L"Ng\u00F4n ng\u1EEF c\u00E0i \u0111\u1EB7t & \u1EE9ng d\u1EE5ng:";
        if (k == "setup_dir")            return L"Th\u01B0 m\u1EE5c c\u00E0i \u0111\u1EB7t:";
        if (k == "setup_opt_icons")      return L"\u0110\u1EB7t l\u1EA1i 60 bi\u1EC3u t\u01B0\u1EE3ng t\u1EC7p n\u00E9n && \u1EA3nh \u0111\u0129a (.zip, .rar, .7z, .iso...)";
        if (k == "setup_opt_menu")       return L"Th\u00EAm tr\u00ECnh \u0111\u01A1n chu\u1ED9t ph\u1EA3i h\u1EE3p nh\u1EA5t 'WinZ \u25BA' (0ms)";
        if (k == "setup_opt_win11")      return L"Windows 11: Hi\u1EC3n th\u1ECB tr\u1EF1c ti\u1EBFp tr\u00ECnh \u0111\u01A1n \u0111\u1EA7y \u0111\u1EE7 khi nh\u1EA5p ph\u1EA3i";
        if (k == "setup_opt_short")      return L"T\u1EA1o l\u1ED1i t\u1EAFt tr\u00EAn M\u00E0n h\u00ECnh ch\u00EDnh v\u00E0 Tr\u00ECnh \u0111\u01A1n B\u1EAFt \u0111\u1EA7u";
        if (k == "setup_opt_launch")     return L"M\u1EDF WinZ ngay sau khi c\u00E0i \u0111\u1EB7t ho\u00E0n t\u1EA5t";
        if (k == "setup_btn_in")         return L"C\u00E0i \u0111\u1EB7t ngay";
        if (k == "setup_done_in")        return L"C\u00E0i \u0111\u1EB7t WinZ v5.0.1 th\u00E0nh c\u00F4ng!";
        if (k == "uninst_title")         return L"G\u1EE1 c\u00E0i \u0111\u1EB7t WinZ v5.0.1";
        if (k == "uninst_sub")           return L"G\u1EE1 b\u1ECF ho\u00E0n to\u00E0n WinZ, li\u00EAn k\u1EBFt t\u1EC7p n\u00E9n v\u00E0 tr\u00ECnh \u0111\u01A1n chu\u1ED9t ph\u1EA3i";
        if (k == "uninst_desc")          return L"Nh\u1EA5n 'G\u1EE1 c\u00E0i \u0111\u1EB7t' \u0111\u1EC3 x\u00F3a s\u1EA1ch WinZ v\u00E0 kh\u00F4i ph\u1EE5c bi\u1EC3u t\u01B0\u1EE3ng m\u1EB7c \u0111\u1ECBnh.";
        if (k == "uninst_btn")           return L"G\u1EE1 c\u00E0i \u0111\u1EB7t";
        if (k == "uninst_done")          return L"\u0110\u00E3 g\u1EE1 c\u00E0i \u0111\u1EB7t WinZ ho\u00E0n to\u00E0n!";
        if (k == "set_title")            return L"C\u00E0i \u0111\u1EB7t WinZ \u2014 Ng\u00F4n ng\u1EEF, Chu\u1ED9t ph\u1EA3i & Bi\u1EC3u t\u01B0\u1EE3ng";
        if (k == "set_apply")            return L"\u00C1p d\u1EE5ng && \u0110\u1EB7t l\u1EA1i bi\u1EC3u t\u01B0\u1EE3ng";
        if (k == "set_unreg")            return L"G\u1EE1 li\u00EAn k\u1EBFt";
        if (k == "set_restart_exp")      return L"Kh\u1EDFi \u0111\u1ED9ng l\u1EA1i Explorer (Win 11)";
        if (k == "msg_applied")          return L"\u0110\u00E3 l\u01B0u c\u00E0i \u0111\u1EB7t, c\u1EADp nh\u1EADt chu\u1ED9t ph\u1EA3i v\u00E0 \u0111\u1EB7t l\u1EA1i 60 bi\u1EC3u t\u01B0\u1EE3ng!";
        if (k == "about_title")          return L"Gi\u1EDBi thi\u1EC7u WinZ & C\u1EADp nh\u1EADt ph\u1EA7n m\u1EC1m";
        if (k == "about_desc")           return L"Tr\u00ECnh qu\u1EA3n l\u00FD t\u1EC7p n\u00E9n C++ Win32 si\u00EAu nh\u1EB9 s\u1EED d\u1EE5ng l\u00F5i m\u00E3 ngu\u1ED3n m\u1EDF libarchive.";
        if (k == "about_website")        return L"Trang web:";
        if (k == "about_email")          return L"Email:";
        if (k == "about_github")         return L"M\u00E3 ngu\u1ED3n:";
        if (k == "about_os_hdr")         return L"M\u00E3 ngu\u1ED3n m\u1EDF & C\u00F4ng ngh\u1EC7 \u0111\u00E3 d\u00F9ng";
        if (k == "about_os_body")        return L"\u2022 L\u00F5i libarchive 3.7.7 (BSD-2-Clause) + zlib + liblzma (xz) + zstd\r\n\u2022 Win32 API, Common Controls v6, WinHTTP & CNG/bcrypt \u2014 Microsoft\r\n\u2022 Giao di\u1EC7n WinZ & 60 bi\u1EC3u t\u01B0\u1EE3ng \u0111\u1ECBnh d\u1EA1ng \u2014 phuonglam505";
        if (k == "about_upd_hdr")        return L"C\u1EADp nh\u1EADt ph\u1EA7n m\u1EC1m";
        if (k == "about_checking")       return L"\u0110ang ki\u1EC3m tra phi\u00EAn b\u1EA3n m\u1EDBi tr\u00EAn GitHub...";
        if (k == "about_uptodate")       return L"B\u1EA1n \u0111ang s\u1EED d\u1EE5ng phi\u00EAn b\u1EA3n m\u1EDBi nh\u1EA5t (v5.0.1).";
        if (k == "about_new_ver")        return L"\u0110\u00E3 c\u00F3 phi\u00EAn b\u1EA3n m\u1EDBi: ";
        if (k == "about_check_err")      return L"Kh\u00F4ng th\u1EC3 k\u1EBFt n\u1ED1i GitHub \u0111\u1EC3 ki\u1EC3m tra c\u1EADp nh\u1EADt.";
        if (k == "about_btn_check")      return L"Ki\u1EC3m tra";
        if (k == "about_btn_download")   return L"T\u1EA3i && C\u00E0i \u0111\u1EB7t";
        if (k == "about_downloading")    return L"\u0110ang t\u1EA3i b\u1EA3n c\u1EADp nh\u1EADt...";
        if (k == "about_dl_err")         return L"T\u1EA3i th\u1EA5t b\u1EA1i. \u0110ang m\u1EDF trang GitHub...";
        if (k == "del_confirm")          return L"X\u00E1c nh\u1EADn x\u00F3a c\u00E1c m\u1EE5c \u0111\u00E3 ch\u1ECDn?";
    } else if (l == L"zh-cn") {
        if (k == "app_title")        return L"WinZ \u2014 \u538B\u7F29\u6587\u4EF6\u7BA1\u7406\u5668";
        if (k == "btn_open")         return L"\u6253\u5F00";
        if (k == "tb_add")           return L"\u6DFB\u52A0";
        if (k == "tb_extract")       return L"\u89E3\u538B";
        if (k == "tb_test")          return L"\u6D4B\u8BD5";
        if (k == "tb_delete")        return L"\u5220\u9664";
        if (k == "tb_info")          return L"\u4FE1\u606F";
        if (k == "tb_settings")      return L"\u8BBE\u7F6E";
        if (k == "tb_about")         return L"\u5173\u4E8E";
        if (k == "tb_update")        return L"\u66F4\u65B0";
        if (k == "btn_up")           return L"\u2191 \u4E0A\u7EA7";
        if (k == "col_name")         return L"\u540D\u79F0";
        if (k == "col_size")         return L"\u5927\u5C0F";
        if (k == "col_packed")       return L"\u538B\u7F29\u540E";
        if (k == "col_ratio")        return L"\u6BD4\u7387";
        if (k == "col_type")         return L"\u7C7B\u578B";
        if (k == "col_modified")     return L"\u4FEE\u6539\u65E5\u671F";
        if (k == "setup_title")      return L"\u5B89\u88C5 WinZ v5.0.1";
        if (k == "setup_btn_in")     return L"\u7ACB\u5373\u5B89\u88C5";
        if (k == "uninst_title")     return L"\u5378\u8F7D WinZ v5.0.1";
        if (k == "uninst_btn")       return L"\u5378\u8F7D";
        if (k == "btn_cancel")       return L"\u53D6\u6D88";
        if (k == "btn_close")        return L"\u5173\u95ED";
    } else if (l == L"zh-tw") {
        if (k == "app_title")        return L"WinZ \u2014 \u58D3\u7E2E\u6A94\u7BA1\u7406\u54E1";
        if (k == "btn_open")         return L"\u958B\u555F";
        if (k == "tb_add")           return L"\u58D3\u7E2E";
        if (k == "tb_extract")       return L"\u89E3\u58D3\u7E2E";
        if (k == "tb_test")          return L"\u6E2C\u8A66";
        if (k == "tb_delete")        return L"\u522A\u9664";
        if (k == "tb_info")          return L"\u8CC7\u8A0A";
        if (k == "tb_settings")      return L"\u8A2D\u5B9A";
        if (k == "tb_about")         return L"\u95DC\u65BC";
        if (k == "tb_update")        return L"\u66F4\u65B0";
        if (k == "col_name")         return L"\u540D\u7A31";
        if (k == "col_size")         return L"\u5927\u5C0F";
        if (k == "setup_title")      return L"\u5B89\u88DD WinZ v5.0.1";
        if (k == "setup_btn_in")     return L"\u7ACB\u5373\u5B89\u88DD";
        if (k == "uninst_title")     return L"\u89E3\u9664\u5B89\u88DD WinZ v5.0.1";
        if (k == "uninst_btn")       return L"\u89E3\u9664\u5B89\u88DD";
    } else if (l == L"ja") {
        if (k == "app_title")        return L"WinZ \u2014 \u66F8\u5EAB\u30DE\u30CD\u30FC\u30B8\u30E3\u30FC";
        if (k == "btn_open")         return L"\u958B\u304F";
        if (k == "tb_add")           return L"\u5727\u7E2E";
        if (k == "tb_extract")       return L"\u89E3\u51CD";
        if (k == "tb_test")          return L"\u30C6\u30B9\u30C8";
        if (k == "tb_delete")        return L"\u524A\u9664";
        if (k == "tb_info")          return L"\u60C5\u5831";
        if (k == "tb_settings")      return L"\u8A2D\u5B9A";
        if (k == "tb_about")         return L"\u30D0\u30FC\u30B8\u30E7\u30F3";
        if (k == "tb_update")        return L"\u66F4\u65B0";
        if (k == "btn_up")           return L"\u2191 \u4E0A\u3078";
        if (k == "col_name")         return L"\u540D\u524D";
        if (k == "col_size")         return L"\u30B5\u30A4\u30BA";
        if (k == "col_packed")       return L"\u5727\u7E2E\u5F8C";
        if (k == "col_ratio")        return L"\u5727\u7E2E\u7387";
        if (k == "col_type")         return L"\u7A2E\u985E";
        if (k == "col_modified")     return L"\u66F4\u65B0\u65E5\u6642";
        if (k == "setup_title")      return L"WinZ v5.0.1 \u30BB\u30C3\u30C8\u30A2\u30C3\u30D7";
        if (k == "setup_btn_in")     return L"\u30A4\u30F3\u30B9\u30C8\u30FC\u30EB";
        if (k == "uninst_title")     return L"WinZ v5.0.1 \u30A2\u30F3\u30A4\u30F3\u30B9\u30C8\u30FC\u30EB";
        if (k == "uninst_btn")       return L"\u30A2\u30F3\u30A4\u30F3\u30B9\u30C8\u30FC\u30EB";
        if (k == "btn_cancel")       return L"\u30AD\u30E3\u30F3\u30BB\u30EB";
        if (k == "btn_close")        return L"\u9589\u3058\u308B";
    } else if (l == L"ko") {
        if (k == "app_title")        return L"WinZ \u2014 \uC555\uCD95 \uAD00\uB9AC\uC790";
        if (k == "btn_open")         return L"\uC5F4\uAE30";
        if (k == "tb_add")           return L"\uC555\uCD95";
        if (k == "tb_extract")       return L"\uD480\uAE30";
        if (k == "tb_test")          return L"\uAC80\uC0AC";
        if (k == "tb_delete")        return L"\uC0AD\uC81C";
        if (k == "tb_info")          return L"\uC815\uBCF4";
        if (k == "tb_settings")      return L"\uC124\uC815";
        if (k == "tb_about")         return L"\uC815\uBCF4";
        if (k == "tb_update")        return L"\uC5C5\uB370\uC774\uD2B8";
        if (k == "col_name")         return L"\uC774\uB984";
        if (k == "col_size")         return L"\uD06C\uAE30";
        if (k == "setup_title")      return L"WinZ v5.0.1 \uC124\uCE58";
        if (k == "setup_btn_in")     return L"\uC124\uCE58";
        if (k == "uninst_title")     return L"WinZ v5.0.1 \uC81C\uAC70";
        if (k == "uninst_btn")       return L"\uC81C\uAC70";
    } else if (l == L"th") {
        if (k == "app_title")        return L"WinZ \u2014 \u0E42\u0E1B\u0E23\u0E41\u0E01\u0E23\u0E21\u0E1A\u0E35\u0E1A\u0E2D\u0E31\u0E14\u0E44\u0E1F\u0E25\u0E4C";
        if (k == "btn_open")         return L"\u0E40\u0E1B\u0E34\u0E14";
        if (k == "tb_add")           return L"\u0E1A\u0E35\u0E1A\u0E2D\u0E31\u0E14";
        if (k == "tb_extract")       return L"\u0E41\u0E15\u0E01\u0E44\u0E1F\u0E25\u0E4C";
        if (k == "tb_test")          return L"\u0E17\u0E14\u0E2A\u0E2D\u0E1A";
        if (k == "tb_delete")        return L"\u0E25\u0E1A";
        if (k == "tb_info")          return L"\u0E02\u0E49\u0E2D\u0E21\u0E39\u0E25";
        if (k == "tb_settings")      return L"\u0E15\u0E31\u0E49\u0E07\u0E04\u0E48\u0E32";
        if (k == "tb_about")         return L"\u0E40\u0E01\u0E35\u0E48\u0E22\u0E27\u0E01\u0E31\u0E1A";
        if (k == "tb_update")        return L"\u0E2D\u0E31\u0E1B\u0E40\u0E14\u0E15";
        if (k == "btn_up")           return L"\u2191 \u0E02\u0E36\u0E49\u0E19";
        if (k == "col_name")         return L"\u0E0A\u0E37\u0E48\u0E2D";
        if (k == "col_size")         return L"\u0E02\u0E19\u0E32\u0E14";
        if (k == "col_packed")       return L"\u0E2B\u0E25\u0E31\u0E07\u0E1A\u0E35\u0E1A\u0E2D\u0E31\u0E14";
        if (k == "col_ratio")        return L"\u0E2D\u0E31\u0E15\u0E23\u0E32\u0E2A\u0E48\u0E27\u0E19";
        if (k == "col_type")         return L"\u0E0A\u0E19\u0E34\u0E14";
        if (k == "col_modified")     return L"\u0E41\u0E01\u0E49\u0E44\u0E02\u0E25\u0E48\u0E32\u0E2A\u0E38\u0E14";
        if (k == "setup_title")      return L"\u0E15\u0E34\u0E14\u0E15\u0E31\u0E49\u0E07 WinZ v5.0.1";
        if (k == "setup_btn_in")     return L"\u0E15\u0E34\u0E14\u0E15\u0E31\u0E49\u0E07\u0E17\u0E31\u0E19\u0E17\u0E35";
        if (k == "uninst_title")     return L"\u0E16\u0E2D\u0E19\u0E01\u0E32\u0E23\u0E15\u0E34\u0E14\u0E15\u0E31\u0E49\u0E07 WinZ v5.0.1";
        if (k == "uninst_btn")       return L"\u0E16\u0E2D\u0E19\u0E01\u0E32\u0E23\u0E15\u0E34\u0E14\u0E15\u0E31\u0E49\u0E07";
        if (k == "btn_cancel")       return L"\u0E22\u0E01\u0E40\u0E25\u0E34\u0E01";
        if (k == "btn_close")        return L"\u0E1B\u0E34\u0E14";
    } else if (l == L"hi") {
        if (k == "app_title")        return L"WinZ \u2014 \u0906\u0930\u094D\u0915\u093E\u0907\u0935 \u092E\u0948\u0928\u0947\u091C\u0930";
        if (k == "btn_open")         return L"\u0916\u094B\u0932\u0947\u0902";
        if (k == "tb_add")           return L"\u0938\u0902\u092A\u0940\u0921\u093C\u093F\u0924";
        if (k == "tb_extract")       return L"\u0928\u093F\u0915\u093E\u0932\u0947\u0902";
        if (k == "tb_test")          return L"\u091C\u093E\u0902\u091A\u0947\u0902";
        if (k == "tb_delete")        return L"\u0939\u091F\u093E\u090F\u0902";
        if (k == "tb_info")          return L"\u091C\u093E\u0928\u0915\u093E\u0930\u0940";
        if (k == "tb_settings")      return L"\u0938\u0947\u091F\u093F\u0902\u0917\u094D\u0938";
        if (k == "tb_about")         return L"\u092A\u0930\u093F\u091A\u092F";
        if (k == "tb_update")        return L"\u0905\u092A\u0921\u0947\u091F";
        if (k == "btn_up")           return L"\u2191 \u090A\u092A\u0930";
        if (k == "col_name")         return L"\u0928\u093E\u092E";
        if (k == "col_size")         return L"\u0906\u0915\u093E\u0930";
        if (k == "col_packed")       return L"\u0938\u0902\u0915\u0941\u091A\u093F\u0924";
        if (k == "col_ratio")        return L"\u0905\u0928\u0941\u092A\u093E\u0924";
        if (k == "col_type")         return L"\u092A\u094D\u0930\u0915\u093E\u0930";
        if (k == "col_modified")     return L"\u0938\u0902\u0936\u094B\u0927\u093F\u0924";
        if (k == "setup_title")      return L"WinZ v5.0.1 \u0907\u0902\u0938\u094D\u091F\u0949\u0932\u0930";
        if (k == "setup_btn_in")     return L"\u0907\u0902\u0938\u094D\u091F\u0949\u0932 \u0915\u0930\u0947\u0902";
        if (k == "uninst_title")     return L"WinZ v5.0.1 \u0905\u0928\u0907\u0902\u0938\u094D\u091F\u0949\u0932";
        if (k == "uninst_btn")       return L"\u0905\u0928\u0907\u0902\u0938\u094D\u091F\u0949\u0932 \u0915\u0930\u0947\u0902";
        if (k == "btn_cancel")       return L"\u0930\u0926\u094D\u0926 \u0915\u0930\u0947\u0902";
        if (k == "btn_close")        return L"\u092C\u0902\u0926 \u0915\u0930\u0947\u0902";
    } else if (l == L"fr") {
        if (k == "btn_open") return L"Ouvrir"; if (k == "tb_add") return L"Ajouter"; if (k == "tb_extract") return L"Extraire";
        if (k == "tb_test") return L"Tester"; if (k == "tb_delete") return L"Supprimer"; if (k == "tb_settings") return L"Param\u00E8tres";
        if (k == "tb_about") return L"\u00C0 propos"; if (k == "setup_btn_in") return L"Installer"; if (k == "uninst_btn") return L"D\u00E9sinstaller";
    } else if (l == L"de") {
        if (k == "btn_open") return L"\u00D6ffnen"; if (k == "tb_add") return L"Hinzuf\u00FCgen"; if (k == "tb_extract") return L"Entpacken";
        if (k == "tb_test") return L"Testen"; if (k == "tb_delete") return L"L\u00F6schen"; if (k == "tb_settings") return L"Einstellungen";
        if (k == "tb_about") return L"\u00DCber"; if (k == "setup_btn_in") return L"Installieren"; if (k == "uninst_btn") return L"Deinstallieren";
    } else if (l == L"es") {
        if (k == "btn_open") return L"Abrir"; if (k == "tb_add") return L"A\u00F1adir"; if (k == "tb_extract") return L"Extraer";
        if (k == "tb_test") return L"Probar"; if (k == "tb_delete") return L"Eliminar"; if (k == "tb_settings") return L"Ajustes";
        if (k == "tb_about") return L"Acerca de"; if (k == "setup_btn_in") return L"Instalar"; if (k == "uninst_btn") return L"Desinstalar";
    } else if (l == L"ru") {
        if (k == "btn_open") return L"\u041E\u0442\u043A\u0440\u044B\u0442\u044C"; if (k == "tb_add") return L"\u0414\u043E\u0431\u0430\u0432\u0438\u0442\u044C";
        if (k == "tb_extract") return L"\u0418\u0437\u0432\u043B\u0435\u0447\u044C"; if (k == "tb_settings") return L"\u041D\u0430\u0441\u0442\u0440\u043E\u0439\u043A\u0438";
        if (k == "tb_about") return L"\u041E \u043F\u0440\u043E\u0433\u0440\u0430\u043C\u043C\u0435";
        if (k == "setup_btn_in") return L"\u0423\u0441\u0442\u0430\u043D\u043E\u0432\u0438\u0442\u044C"; if (k == "uninst_btn") return L"\u0423\u0434\u0430\u043B\u0438\u0442\u044C";
    } else if (l == L"ar") {
        if (k == "btn_open") return L"\u0641\u062A\u062D"; if (k == "tb_add") return L"\u0636\u063A\u0637";
        if (k == "tb_extract") return L"\u0627\u0633\u062A\u062E\u0631\u0627\u062C"; if (k == "tb_settings") return L"\u0627\u0644\u0625\u0639\u062F\u0627\u062F\u0627\u062A";
        if (k == "tb_about") return L"\u062D\u0648\u0644";
        if (k == "setup_btn_in") return L"\u062A\u062B\u0628\u064A\u062A"; if (k == "uninst_btn") return L"\u0625\u0632\u0627\u0644\u0629";
    }

    return en();
}

} // namespace winz
