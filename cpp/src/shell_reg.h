#pragma once
#include <windows.h>
#include <shlobj.h>
#include <string>
#include <vector>
#include "formats.h"
#include "i18n.h"

namespace winz {

inline std::wstring GetExePath() {
    wchar_t buf[MAX_PATH]{};
    GetModuleFileNameW(nullptr, buf, MAX_PATH);
    return buf;
}

inline std::wstring GetExeDir() {
    std::wstring p = GetExePath();
    auto pos = p.find_last_of(L"\\/");
    return pos != std::wstring::npos ? p.substr(0, pos) : L".";
}

inline void RegSetSz(const std::wstring& subkey, const std::wstring& name, const std::wstring& val) {
    HKEY hKey = nullptr;
    if (RegCreateKeyExW(HKEY_CURRENT_USER, subkey.c_str(), 0, nullptr, 0, KEY_WRITE, nullptr, &hKey, nullptr) == ERROR_SUCCESS) {
        RegSetValueExW(hKey, name.c_str(), 0, REG_SZ,
            reinterpret_cast<const BYTE*>(val.c_str()),
            static_cast<DWORD>((val.size() + 1) * sizeof(wchar_t)));
        RegCloseKey(hKey);
    }
}

inline void RegSetDword(const std::wstring& subkey, const std::wstring& name, DWORD val) {
    HKEY hKey = nullptr;
    if (RegCreateKeyExW(HKEY_CURRENT_USER, subkey.c_str(), 0, nullptr, 0, KEY_WRITE, nullptr, &hKey, nullptr) == ERROR_SUCCESS) {
        RegSetValueExW(hKey, name.c_str(), 0, REG_DWORD, reinterpret_cast<const BYTE*>(&val), sizeof(DWORD));
        RegCloseKey(hKey);
    }
}

inline std::wstring RegGetSz(const std::wstring& subkey, const std::wstring& name, const std::wstring& fallback = L"") {
    HKEY hKey = nullptr;
    if (RegOpenKeyExW(HKEY_CURRENT_USER, subkey.c_str(), 0, KEY_READ, &hKey) == ERROR_SUCCESS) {
        wchar_t buf[512]{};
        DWORD sz = sizeof(buf);
        DWORD type = 0;
        if (RegQueryValueExW(hKey, name.c_str(), nullptr, &type, reinterpret_cast<BYTE*>(buf), &sz) == ERROR_SUCCESS && type == REG_SZ) {
            RegCloseKey(hKey);
            return buf;
        }
        RegCloseKey(hKey);
    }
    return fallback;
}

inline bool RegKeyExists(const std::wstring& subkey) {
    HKEY hKey = nullptr;
    if (RegOpenKeyExW(HKEY_CURRENT_USER, subkey.c_str(), 0, KEY_READ, &hKey) == ERROR_SUCCESS) {
        RegCloseKey(hKey);
        return true;
    }
    return false;
}

inline std::wstring LoadLanguageSetting() {
    return RegGetSz(L"Software\\WinZ", L"Language", L"en"); // Default: English!
}

inline void SaveLanguageSetting(const std::wstring& lang) {
    RegSetSz(L"Software\\WinZ", L"Language", lang);
}

inline bool IsWin11ClassicMenuActive() {
    return RegKeyExists(L"Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32");
}

inline void SetWin11ClassicMenu(bool enable) {
    if (enable) {
        RegSetSz(L"Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32", L"", L"");
    } else {
        RegDeleteTreeW(HKEY_CURRENT_USER, L"Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}");
    }
}

inline void RefreshShellIcons() {
    SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, nullptr, nullptr);
}

inline void AddSubCmd(const std::wstring& root, const std::wstring& key, const std::wstring& label, const std::wstring& ico, const std::wstring& cmd, bool sepBefore = false) {
    std::wstring sub = root + L"\\shell\\" + key;
    RegSetSz(sub, L"MUIVerb", label);
    RegSetSz(sub, L"Icon", L"\"" + ico + L"\",0");
    if (sepBefore) RegSetDword(sub, L"CommandFlags", 0x20);
    RegSetSz(sub + L"\\command", L"", cmd);
}

inline void UnregisterContextMenus() {
    const wchar_t* targets[] = { L"Software\\Classes\\*\\shell", L"Software\\Classes\\Directory\\shell" };
    const wchar_t* verbs[] = { L"WinZ_Menu", L"WinZ_ExtractMenu", L"WinZ_ExtractHere", L"WinZ_ExtractFolder", L"WinZ_ExtractFiles", L"WinZ_AddArchive", L"WinZ_Quick7z", L"WinZ_QuickZip" };
    for (auto t : targets)
        for (auto v : verbs)
            RegDeleteTreeW(HKEY_CURRENT_USER, (std::wstring(t) + L"\\" + v).c_str());
    const wchar_t* builtins[] = { L"CompressedFolder", L"ArchiveFolder", L"Windows.IsoFile" };
    for (auto b : builtins)
        for (auto v : verbs)
            RegDeleteTreeW(HKEY_CURRENT_USER, (std::wstring(L"Software\\Classes\\") + b + L"\\shell\\" + v).c_str());
}

inline int RegisterShellIntegration(const std::wstring& lang, bool enableMenu, bool flatStyle, int win11Classic /* -1=keep, 0=modern, 1=classic */, const std::wstring& customExe = L"") {
    std::wstring exe = customExe.empty() ? GetExePath() : customExe;
    std::wstring dir = exe.substr(0, exe.find_last_of(L"\\/"));
    std::wstring iconsDir = dir + L"\\Icons";
    std::wstring appIco = iconsDir + L"\\WinZ.ico";
    if (GetFileAttributesW(appIco.c_str()) == INVALID_FILE_ATTRIBUTES) appIco = exe;

    SaveLanguageSetting(lang);
    RegSetSz(L"Software\\WinZ\\Capabilities", L"ApplicationName", L"WinZ");
    RegSetSz(L"Software\\WinZ\\Capabilities", L"ApplicationDescription", L"WinZ Archiver (Pure C++ Win32 + 7-Zip)");
    RegSetSz(L"Software\\RegisteredApplications", L"WinZ", L"Software\\WinZ\\Capabilities");

    RegSetSz(L"Software\\Classes\\Applications\\WinZ.exe", L"FriendlyAppName", L"WinZ");
    RegSetSz(L"Software\\Classes\\Applications\\WinZ.exe\\DefaultIcon", L"", L"\"" + appIco + L"\",0");
    RegSetSz(L"Software\\Classes\\Applications\\WinZ.exe\\shell\\open\\command", L"", L"\"" + exe + L"\" \"%1\"");

    int count = 0;
    for (const auto& f : GetAllFormats()) {
        std::wstring ext = f.ext;
        std::wstring progId = L"WinZ.Archive." + ext.substr(1);
        if (f.default_assoc) {
            std::wstring ico = iconsDir + L"\\" + f.icon;
            if (GetFileAttributesW(ico.c_str()) == INVALID_FILE_ATTRIBUTES) ico = appIco;
            RegDeleteTreeW(HKEY_CURRENT_USER, (L"Software\\Classes\\" + progId + L"\\shell").c_str());
            RegSetSz(L"Software\\Classes\\" + progId, L"", f.desc);
            RegSetSz(L"Software\\Classes\\" + progId + L"\\DefaultIcon", L"", L"\"" + ico + L"\",0");
            RegSetSz(L"Software\\Classes\\" + progId + L"\\shell\\open\\command", L"", L"\"" + exe + L"\" \"%1\"");
            RegSetSz(L"Software\\Classes\\" + ext, L"", progId);
            RegSetSz(L"Software\\Classes\\" + ext + L"\\OpenWithProgids", progId, L"");
            RegSetSz(L"Software\\WinZ\\Capabilities\\FileAssociations", ext, progId);
            count++;
        }
    }

    UnregisterContextMenus();
    if (enableMenu) {
        if (!flatStyle) {
            std::wstring fr = L"Software\\Classes\\*\\shell\\WinZ_Menu";
            RegSetSz(fr, L"MUIVerb", L"WinZ");
            RegSetSz(fr, L"Icon", L"\"" + appIco + L"\",0");
            RegSetSz(fr, L"SubCommands", L"");
            AddSubCmd(fr, L"01_Open",          Tr(lang, "ctx_open"),         appIco, L"\"" + exe + L"\" \"%1\"");
            AddSubCmd(fr, L"02_ExtractHere",   Tr(lang, "ctx_extract_here"), appIco, L"\"" + exe + L"\" --extract-here \"%1\"");
            AddSubCmd(fr, L"03_ExtractFolder", Tr(lang, "ctx_extract_dir"),  appIco, L"\"" + exe + L"\" --extract-folder \"%1\"");
            AddSubCmd(fr, L"04_ExtractFiles",  Tr(lang, "ctx_extract"),      appIco, L"\"" + exe + L"\" --extract \"%1\"");
            AddSubCmd(fr, L"05_Test",          Tr(lang, "ctx_test"),         appIco, L"\"" + exe + L"\" --test \"%1\"");
            AddSubCmd(fr, L"06_AddArchive",    Tr(lang, "ctx_add"),          appIco, L"\"" + exe + L"\" --add \"%1\"", true);
            AddSubCmd(fr, L"07_Quick7z",       Tr(lang, "ctx_quick_7z"),     appIco, L"\"" + exe + L"\" --quick-7z \"%1\"");
            AddSubCmd(fr, L"08_QuickZip",      Tr(lang, "ctx_quick_zip"),    appIco, L"\"" + exe + L"\" --quick-zip \"%1\"");

            std::wstring dr = L"Software\\Classes\\Directory\\shell\\WinZ_Menu";
            RegSetSz(dr, L"MUIVerb", L"WinZ");
            RegSetSz(dr, L"Icon", L"\"" + appIco + L"\",0");
            RegSetSz(dr, L"SubCommands", L"");
            AddSubCmd(dr, L"01_AddArchive", Tr(lang, "ctx_add"),       appIco, L"\"" + exe + L"\" --add \"%1\"");
            AddSubCmd(dr, L"02_Quick7z",    Tr(lang, "ctx_quick_7z"),  appIco, L"\"" + exe + L"\" --quick-7z \"%1\"");
            AddSubCmd(dr, L"03_QuickZip",   Tr(lang, "ctx_quick_zip"), appIco, L"\"" + exe + L"\" --quick-zip \"%1\"");
        } else {
            auto addFlat = [&](const std::wstring& root, const std::wstring& k, const std::wstring& lbl, const std::wstring& arg) {
                std::wstring p = root + L"\\" + k;
                RegSetSz(p, L"", L"WinZ: " + lbl);
                RegSetSz(p, L"Icon", L"\"" + appIco + L"\",0");
                RegSetSz(p + L"\\command", L"", L"\"" + exe + L"\" " + arg + L" \"%1\"");
            };
            addFlat(L"Software\\Classes\\*\\shell", L"WinZ_ExtractHere",   Tr(lang, "ctx_extract_here"), L"--extract-here");
            addFlat(L"Software\\Classes\\*\\shell", L"WinZ_ExtractFolder", Tr(lang, "ctx_extract_dir"),  L"--extract-folder");
            addFlat(L"Software\\Classes\\*\\shell", L"WinZ_AddArchive",    Tr(lang, "ctx_add"),          L"--add");
            addFlat(L"Software\\Classes\\*\\shell", L"WinZ_Quick7z",       Tr(lang, "ctx_quick_7z"),     L"--quick-7z");
            addFlat(L"Software\\Classes\\Directory\\shell", L"WinZ_AddArchive", Tr(lang, "ctx_add"),      L"--add");
            addFlat(L"Software\\Classes\\Directory\\shell", L"WinZ_Quick7z",    Tr(lang, "ctx_quick_7z"), L"--quick-7z");
        }
    }

    if (win11Classic >= 0) SetWin11ClassicMenu(win11Classic == 1);
    RefreshShellIcons();
    return count;
}

inline void UnregisterAllShell() {
    for (const auto& f : GetAllFormats()) {
        std::wstring progId = L"WinZ.Archive." + std::wstring(f.ext).substr(1);
        RegDeleteTreeW(HKEY_CURRENT_USER, (L"Software\\Classes\\" + progId).c_str());
    }
    UnregisterContextMenus();
    RegDeleteTreeW(HKEY_CURRENT_USER, L"Software\\Classes\\Applications\\WinZ.exe");
    RegDeleteTreeW(HKEY_CURRENT_USER, L"Software\\WinZ");
    RefreshShellIcons();
}

} // namespace winz
