#define UNICODE
#define _UNICODE
#define NOMINMAX

#include <windows.h>
#include <commctrl.h>
#include <shlobj.h>
#include <shobjidl.h>
#include <shldisp.h>
#include <shellapi.h>
#include <oleauto.h>
#include <string>
#include <vector>
#include <thread>
#include <fstream>
#include <filesystem>

#include "i18n.h"
#include "shell_reg.h"

#pragma comment(lib, "user32.lib")
#pragma comment(lib, "gdi32.lib")
#pragma comment(lib, "comctl32.lib")
#pragma comment(lib, "shell32.lib")
#pragma comment(lib, "ole32.lib")
#pragma comment(lib, "oleaut32.lib")
#pragma comment(lib, "advapi32.lib")

using namespace winz;

enum {
    IDC_LANG = 101,
    IDC_DIR,
    IDC_BROWSE,
    IDC_CHK_ICONS,
    IDC_CHK_MENU,
    IDC_CHK_WIN11,
    IDC_CHK_SHORTCUTS,
    IDC_CHK_LAUNCH,
    IDC_PROG,
    IDC_STATUS,
    IDC_BTN_ACTION,
    IDC_BTN_CANCEL,
};

#define WM_SETUP_PROG (WM_APP + 1)
#define WM_SETUP_DONE (WM_APP + 2)

static bool g_isUninstall = false;
static std::wstring g_lang = L"en"; // Default: English!
static HFONT g_font = nullptr, g_fontBold = nullptr, g_fontTitle = nullptr;
static HWND g_hTitle, g_hSub, g_hLblLang, g_hComboLang, g_hLblDir, g_hEditDir, g_hBrowse;
static HWND g_hChkIcons, g_hChkMenu, g_hChkWin11, g_hChkShort, g_hChkLaunch;
static HWND g_hDescUn, g_hProg, g_hStatus, g_hBtnAction, g_hBtnCancel;

static HFONT MkFont(int pt, bool bold = false) {
    HDC hdc = GetDC(nullptr);
    int h = -MulDiv(pt, GetDeviceCaps(hdc, LOGPIXELSY), 72);
    ReleaseDC(nullptr, hdc);
    return CreateFontW(h, 0, 0, 0, bold ? FW_SEMIBOLD : FW_NORMAL, FALSE, FALSE, FALSE,
        DEFAULT_CHARSET, OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY, DEFAULT_PITCH | FF_SWISS, L"Segoe UI");
}

static void RefreshSetupLanguage(HWND hwnd) {
    if (!g_isUninstall) {
        SetWindowTextW(hwnd, Tr(g_lang, "setup_title").c_str());
        SetWindowTextW(g_hTitle, Tr(g_lang, "setup_title").c_str());
        SetWindowTextW(g_hSub, Tr(g_lang, "setup_sub").c_str());
        SetWindowTextW(g_hLblLang, Tr(g_lang, "setup_lang").c_str());
        SetWindowTextW(g_hLblDir, Tr(g_lang, "setup_dir").c_str());
        SetWindowTextW(g_hBrowse, Tr(g_lang, "btn_browse").c_str());
        SetWindowTextW(g_hChkIcons, Tr(g_lang, "setup_opt_icons").c_str());
        SetWindowTextW(g_hChkMenu, Tr(g_lang, "setup_opt_menu").c_str());
        SetWindowTextW(g_hChkWin11, Tr(g_lang, "setup_opt_win11").c_str());
        SetWindowTextW(g_hChkShort, Tr(g_lang, "setup_opt_short").c_str());
        SetWindowTextW(g_hChkLaunch, Tr(g_lang, "setup_opt_launch").c_str());
        SetWindowTextW(g_hBtnAction, Tr(g_lang, "setup_btn_in").c_str());
    } else {
        SetWindowTextW(hwnd, Tr(g_lang, "uninst_title").c_str());
        SetWindowTextW(g_hTitle, Tr(g_lang, "uninst_title").c_str());
        SetWindowTextW(g_hSub, Tr(g_lang, "uninst_sub").c_str());
        SetWindowTextW(g_hLblLang, Tr(g_lang, "setup_lang").c_str());
        SetWindowTextW(g_hDescUn, Tr(g_lang, "uninst_desc").c_str());
        SetWindowTextW(g_hBtnAction, Tr(g_lang, "uninst_btn").c_str());
    }
    SetWindowTextW(g_hBtnCancel, Tr(g_lang, "btn_cancel").c_str());
}

// Gracefully close any running WinZ window without spawning taskkill
static void CloseRunningWinZ() {
    for (int tries = 0; tries < 5; ++tries) {
        HWND h = FindWindowW(L"WinZMainWindowClass", nullptr);
        if (!h) break;
        PostMessageW(h, WM_CLOSE, 0, 0);
        Sleep(250);
    }
}

// Pure Win32 COM Shell.Application ZIP extraction (zero child processes!)
static bool ExtractZipViaShellCom(const std::wstring& zipPath, const std::wstring& destDir) {
    IShellDispatch* pShell = nullptr;
    if (FAILED(CoCreateInstance(CLSID_Shell, nullptr, CLSCTX_INPROC_SERVER, IID_PPV_ARGS(&pShell))) || !pShell)
        return false;

    VARIANT vZip{}, vDest{}, vItems{}, vOpt{};
    vZip.vt = VT_BSTR;
    vZip.bstrVal = SysAllocString(zipPath.c_str());
    vDest.vt = VT_BSTR;
    vDest.bstrVal = SysAllocString(destDir.c_str());

    Folder* pZipFolder = nullptr;
    Folder* pDestFolder = nullptr;
    bool ok = false;

    if (SUCCEEDED(pShell->NameSpace(vZip, &pZipFolder)) && pZipFolder &&
        SUCCEEDED(pShell->NameSpace(vDest, &pDestFolder)) && pDestFolder)
    {
        FolderItems* pItems = nullptr;
        if (SUCCEEDED(pZipFolder->Items(&pItems)) && pItems) {
            vItems.vt = VT_DISPATCH;
            vItems.pdispVal = pItems;
            vOpt.vt = VT_I4;
            // FOF_SILENT | FOF_NOCONFIRMATION | FOF_NOERRORUI | FOF_NOCONFIRMMKDIR
            vOpt.lVal = 4 | 16 | 1024 | 512;
            if (SUCCEEDED(pDestFolder->CopyHere(vItems, vOpt))) {
                ok = true;
            }
            pItems->Release();
        }
    }

    if (pZipFolder) pZipFolder->Release();
    if (pDestFolder) pDestFolder->Release();
    VariantClear(&vZip);
    VariantClear(&vDest);
    pShell->Release();
    return ok;
}

static bool ExtractEmbeddedPayload(const std::wstring& destDir) {
    HRSRC hRes = FindResourceW(nullptr, MAKEINTRESOURCEW(101), RT_RCDATA);
    if (!hRes) return false;
    HGLOBAL hMem = LoadResource(nullptr, hRes);
    if (!hMem) return false;
    DWORD sz = SizeofResource(nullptr, hRes);
    const void* ptr = LockResource(hMem);
    if (!ptr || sz == 0) return false;

    wchar_t tmp[MAX_PATH]{};
    GetTempPathW(MAX_PATH, tmp);
    std::wstring zipPath = std::wstring(tmp) + L"WinZPayload_411.zip";
    {
        std::ofstream ofs(zipPath, std::ios::binary);
        ofs.write(reinterpret_cast<const char*>(ptr), sz);
    }

    std::error_code ec;
    std::filesystem::create_directories(destDir, ec);
    bool extracted = ExtractZipViaShellCom(zipPath, destDir);

    // Wait briefly if Shell CopyHere finishes flushing on background thread
    std::wstring exePath = destDir + L"\\WinZ.exe";
    for (int i = 0; i < 40; ++i) {
        if (GetFileAttributesW(exePath.c_str()) != INVALID_FILE_ATTRIBUTES) break;
        Sleep(100);
    }
    DeleteFileW(zipPath.c_str());
    return extracted && GetFileAttributesW(exePath.c_str()) != INVALID_FILE_ATTRIBUTES;
}

// Pure Win32 COM IShellLinkW shortcut creator (zero powershell.exe!)
static bool CreateShortcutLnk(const std::wstring& lnkPath, const std::wstring& target,
                              const std::wstring& args, const std::wstring& workDir,
                              const std::wstring& iconPath)
{
    IShellLinkW* psl = nullptr;
    if (FAILED(CoCreateInstance(CLSID_ShellLink, nullptr, CLSCTX_INPROC_SERVER, IID_PPV_ARGS(&psl))) || !psl)
        return false;

    psl->SetPath(target.c_str());
    if (!args.empty()) psl->SetArguments(args.c_str());
    if (!workDir.empty()) psl->SetWorkingDirectory(workDir.c_str());
    if (!iconPath.empty()) psl->SetIconLocation(iconPath.c_str(), 0);

    IPersistFile* ppf = nullptr;
    bool ok = false;
    if (SUCCEEDED(psl->QueryInterface(IID_PPV_ARGS(&ppf))) && ppf) {
        ok = SUCCEEDED(ppf->Save(lnkPath.c_str(), TRUE));
        ppf->Release();
    }
    psl->Release();
    return ok;
}

static LRESULT CALLBACK SetupWndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    switch (msg) {
    case WM_CREATE: {
        g_font = MkFont(9, false);
        g_fontBold = MkFont(9, true);
        g_fontTitle = MkFont(15, true);

        g_hTitle = CreateWindowW(L"STATIC", L"", WS_CHILD | WS_VISIBLE, 20, 12, 500, 28, hwnd, nullptr, nullptr, nullptr);
        g_hSub   = CreateWindowW(L"STATIC", L"", WS_CHILD | WS_VISIBLE | SS_NOPREFIX, 20, 42, 500, 20, hwnd, nullptr, nullptr, nullptr);
        SendMessageW(g_hTitle, WM_SETFONT, (WPARAM)g_fontTitle, TRUE);
        SendMessageW(g_hSub, WM_SETFONT, (WPARAM)g_font, TRUE);

        g_hLblLang = CreateWindowW(L"STATIC", L"", WS_CHILD | WS_VISIBLE | SS_NOPREFIX, 20, 78, 190, 22, hwnd, nullptr, nullptr, nullptr);
        g_hComboLang = CreateWindowW(L"COMBOBOX", nullptr, WS_CHILD | WS_VISIBLE | CBS_DROPDOWNLIST | WS_VSCROLL, 214, 74, 310, 260, hwnd, (HMENU)IDC_LANG, nullptr, nullptr);
        SendMessageW(g_hLblLang, WM_SETFONT, (WPARAM)g_fontBold, TRUE);
        SendMessageW(g_hComboLang, WM_SETFONT, (WPARAM)g_font, TRUE);
        for (const auto& l : GetSupportedLanguages()) SendMessageW(g_hComboLang, CB_ADDSTRING, 0, (LPARAM)l.display);
        SendMessageW(g_hComboLang, CB_SETCURSEL, 0, 0);

        if (!g_isUninstall) {
            wchar_t localApp[MAX_PATH]{};
            SHGetFolderPathW(nullptr, CSIDL_LOCAL_APPDATA, nullptr, 0, localApp);
            std::wstring defDir = std::wstring(localApp) + L"\\Programs\\WinZ";

            g_hLblDir  = CreateWindowW(L"STATIC", L"", WS_CHILD | WS_VISIBLE, 20, 112, 500, 20, hwnd, nullptr, nullptr, nullptr);
            g_hEditDir = CreateWindowExW(WS_EX_CLIENTEDGE, L"EDIT", defDir.c_str(), WS_CHILD | WS_VISIBLE | ES_AUTOHSCROLL, 20, 134, 418, 25, hwnd, (HMENU)IDC_DIR, nullptr, nullptr);
            g_hBrowse  = CreateWindowW(L"BUTTON", L"", WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 444, 133, 80, 27, hwnd, (HMENU)IDC_BROWSE, nullptr, nullptr);
            SendMessageW(g_hLblDir, WM_SETFONT, (WPARAM)g_font, TRUE);
            SendMessageW(g_hEditDir, WM_SETFONT, (WPARAM)g_font, TRUE);
            SendMessageW(g_hBrowse, WM_SETFONT, (WPARAM)g_font, TRUE);

            auto mkChk = [&](int id, int y, bool checked) {
                HWND c = CreateWindowW(L"BUTTON", L"", WS_CHILD | WS_VISIBLE | BS_AUTOCHECKBOX, 20, y, 505, 22, hwnd, (HMENU)(INT_PTR)id, nullptr, nullptr);
                SendMessageW(c, WM_SETFONT, (WPARAM)g_font, TRUE);
                SendMessageW(c, BM_SETCHECK, checked ? BST_CHECKED : BST_UNCHECKED, 0);
                return c;
            };
            g_hChkIcons  = mkChk(IDC_CHK_ICONS,     172, true);
            g_hChkMenu   = mkChk(IDC_CHK_MENU,      198, true);
            g_hChkWin11  = mkChk(IDC_CHK_WIN11,     224, false);
            g_hChkShort  = mkChk(IDC_CHK_SHORTCUTS, 250, true);
            g_hChkLaunch = mkChk(IDC_CHK_LAUNCH,    276, true);

            g_hStatus = CreateWindowW(L"STATIC", L"", WS_CHILD | WS_VISIBLE, 20, 310, 505, 20, hwnd, (HMENU)IDC_STATUS, nullptr, nullptr);
            g_hProg   = CreateWindowW(PROGRESS_CLASSW, nullptr, WS_CHILD | WS_VISIBLE | PBS_SMOOTH, 20, 334, 505, 18, hwnd, (HMENU)IDC_PROG, nullptr, nullptr);
            g_hBtnAction = CreateWindowW(L"BUTTON", L"", WS_CHILD | WS_VISIBLE | BS_DEFPUSHBUTTON, 310, 366, 120, 32, hwnd, (HMENU)IDC_BTN_ACTION, nullptr, nullptr);
            g_hBtnCancel = CreateWindowW(L"BUTTON", L"", WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 438, 366, 86, 32, hwnd, (HMENU)IDC_BTN_CANCEL, nullptr, nullptr);
        } else {
            g_hDescUn = CreateWindowW(L"STATIC", L"", WS_CHILD | WS_VISIBLE, 20, 114, 480, 40, hwnd, nullptr, nullptr, nullptr);
            SendMessageW(g_hDescUn, WM_SETFONT, (WPARAM)g_font, TRUE);
            g_hStatus = CreateWindowW(L"STATIC", L"", WS_CHILD | WS_VISIBLE, 20, 162, 480, 20, hwnd, (HMENU)IDC_STATUS, nullptr, nullptr);
            g_hProg   = CreateWindowW(PROGRESS_CLASSW, nullptr, WS_CHILD | WS_VISIBLE | PBS_SMOOTH, 20, 186, 480, 18, hwnd, (HMENU)IDC_PROG, nullptr, nullptr);
            g_hBtnAction = CreateWindowW(L"BUTTON", L"", WS_CHILD | WS_VISIBLE | BS_DEFPUSHBUTTON, 286, 218, 120, 32, hwnd, (HMENU)IDC_BTN_ACTION, nullptr, nullptr);
            g_hBtnCancel = CreateWindowW(L"BUTTON", L"", WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 414, 218, 86, 32, hwnd, (HMENU)IDC_BTN_CANCEL, nullptr, nullptr);
        }

        SendMessageW(g_hStatus, WM_SETFONT, (WPARAM)g_font, TRUE);
        SendMessageW(g_hBtnAction, WM_SETFONT, (WPARAM)g_fontBold, TRUE);
        SendMessageW(g_hBtnCancel, WM_SETFONT, (WPARAM)g_font, TRUE);
        SendMessageW(g_hProg, PBM_SETRANGE32, 0, 100);
        RefreshSetupLanguage(hwnd);
        return 0;
    }
    case WM_COMMAND: {
        int id = LOWORD(wp);
        if (id == IDC_LANG && HIWORD(wp) == CBN_SELCHANGE) {
            int idx = (int)SendMessageW(g_hComboLang, CB_GETCURSEL, 0, 0);
            const auto& langs = GetSupportedLanguages();
            if (idx >= 0 && idx < (int)langs.size()) {
                g_lang = langs[idx].code;
                RefreshSetupLanguage(hwnd);
            }
        } else if (id == IDC_BROWSE) {
            BROWSEINFOW bi{ hwnd, nullptr, nullptr, L"Select install folder", BIF_NEWDIALOGSTYLE | BIF_RETURNONLYFSDIRS };
            if (auto* pidl = SHBrowseForFolderW(&bi)) {
                wchar_t p[MAX_PATH]{};
                if (SHGetPathFromIDListW(pidl, p)) SetWindowTextW(g_hEditDir, p);
                CoTaskMemFree(pidl);
            }
        } else if (id == IDC_BTN_CANCEL) {
            DestroyWindow(hwnd);
        } else if (id == IDC_BTN_ACTION) {
            EnableWindow(g_hBtnAction, FALSE);
            EnableWindow(g_hBtnCancel, FALSE);
            EnableWindow(g_hComboLang, FALSE);

            if (!g_isUninstall) {
                wchar_t dirBuf[MAX_PATH]{};
                GetWindowTextW(g_hEditDir, dirBuf, MAX_PATH);
                std::wstring dir = dirBuf;
                bool icons = SendMessageW(g_hChkIcons, BM_GETCHECK, 0, 0) == BST_CHECKED;
                bool menu = SendMessageW(g_hChkMenu, BM_GETCHECK, 0, 0) == BST_CHECKED;
                bool win11 = SendMessageW(g_hChkWin11, BM_GETCHECK, 0, 0) == BST_CHECKED;
                bool shorts = SendMessageW(g_hChkShort, BM_GETCHECK, 0, 0) == BST_CHECKED;
                bool launch = SendMessageW(g_hChkLaunch, BM_GETCHECK, 0, 0) == BST_CHECKED;
                std::wstring lang = g_lang;

                std::thread([hwnd, dir, icons, menu, win11, shorts, launch, lang]() {
                    CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);
                    CloseRunningWinZ();
                    PostMessageW(hwnd, WM_SETUP_PROG, 25, 0);

                    if (!ExtractEmbeddedPayload(dir)) {
                        CoUninitialize();
                        PostMessageW(hwnd, WM_SETUP_DONE, 0, 0);
                        return;
                    }

                    std::wstring self = GetExePath();
                    std::wstring uninstExe = dir + L"\\Uninstall-WinZ.exe";
                    CopyFileW(self.c_str(), uninstExe.c_str(), FALSE);

                    PostMessageW(hwnd, WM_SETUP_PROG, 65, 0);
                    std::wstring exe = dir + L"\\WinZ.exe";
                    std::wstring ico = dir + L"\\Icons\\WinZ.ico";
                    if (icons || menu) {
                        RegisterShellIntegration(lang, menu, false, win11 ? 1 : 0, exe);
                    } else {
                        SaveLanguageSetting(lang);
                    }

                    PostMessageW(hwnd, WM_SETUP_PROG, 85, 0);
                    if (shorts) {
                        wchar_t desk[MAX_PATH]{}, progs[MAX_PATH]{};
                        SHGetFolderPathW(nullptr, CSIDL_DESKTOPDIRECTORY, nullptr, 0, desk);
                        SHGetFolderPathW(nullptr, CSIDL_PROGRAMS, nullptr, 0, progs);
                        CreateShortcutLnk(std::wstring(desk) + L"\\WinZ.lnk", exe, L"", dir, ico);

                        std::wstring smDir = std::wstring(progs) + L"\\WinZ";
                        std::error_code ec;
                        std::filesystem::create_directories(smDir, ec);
                        CreateShortcutLnk(smDir + L"\\WinZ.lnk", exe, L"", dir, ico);
                        CreateShortcutLnk(smDir + L"\\Uninstall WinZ.lnk", uninstExe, L"--uninstall", dir, ico);
                    }

                    std::wstring uk = L"Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\WinZ";
                    RegSetSz(uk, L"DisplayName", L"WinZ");
                    RegSetSz(uk, L"DisplayVersion", L"5.1.0");
                    RegSetSz(uk, L"Publisher", L"phuonglam.io.vn (WinZ Open Source)");
                    RegSetSz(uk, L"DisplayIcon", ico);
                    RegSetSz(uk, L"InstallLocation", dir);
                    RegSetSz(uk, L"UninstallString", L"\"" + uninstExe + L"\" --uninstall");

                    PostMessageW(hwnd, WM_SETUP_PROG, 100, 0);
                    if (launch) ShellExecuteW(nullptr, L"open", exe.c_str(), nullptr, dir.c_str(), SW_SHOWNORMAL);
                    CoUninitialize();
                    PostMessageW(hwnd, WM_SETUP_DONE, 1, 0);
                }).detach();
            } else {
                std::thread([hwnd]() {
                    CloseRunningWinZ();
                    PostMessageW(hwnd, WM_SETUP_PROG, 35, 0);
                    UnregisterAllShell();
                    std::wstring dir = RegGetSz(L"Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\WinZ", L"InstallLocation");
                    RegDeleteTreeW(HKEY_CURRENT_USER, L"Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\WinZ");

                    wchar_t desk[MAX_PATH]{}, progs[MAX_PATH]{};
                    SHGetFolderPathW(nullptr, CSIDL_DESKTOPDIRECTORY, nullptr, 0, desk);
                    SHGetFolderPathW(nullptr, CSIDL_PROGRAMS, nullptr, 0, progs);
                    DeleteFileW((std::wstring(desk) + L"\\WinZ.lnk").c_str());
                    std::error_code ec;
                    std::filesystem::remove_all(std::wstring(progs) + L"\\WinZ", ec);

                    if (!dir.empty()) {
                        std::wstring self = GetExePath();
                        for (const auto& entry : std::filesystem::directory_iterator(dir, ec)) {
                            if (_wcsicmp(entry.path().wstring().c_str(), self.c_str()) != 0) {
                                std::filesystem::remove_all(entry.path(), ec);
                            }
                        }
                        MoveFileExW(self.c_str(), nullptr, MOVEFILE_DELAY_UNTIL_REBOOT);
                        MoveFileExW(dir.c_str(), nullptr, MOVEFILE_DELAY_UNTIL_REBOOT);
                    }

                    PostMessageW(hwnd, WM_SETUP_PROG, 100, 0);
                    PostMessageW(hwnd, WM_SETUP_DONE, 1, 0);
                }).detach();
            }
        }
        return 0;
    }
    case WM_SETUP_PROG:
        SendMessageW(g_hProg, PBM_SETRANGE32, 0, 100);
        SendMessageW(g_hProg, PBM_SETPOS, wp, 0);
        return 0;
    case WM_SETUP_DONE:
        if (wp == 1)
            MessageBoxW(hwnd, Tr(g_lang, g_isUninstall ? "uninst_done" : "setup_done_in").c_str(), L"WinZ", MB_OK | MB_ICONINFORMATION);
        else
            MessageBoxW(hwnd, L"Extraction failed.", L"WinZ Setup", MB_OK | MB_ICONERROR);
        DestroyWindow(hwnd);
        return 0;
    case WM_DESTROY:
        PostQuitMessage(0);
        return 0;
    }
    return DefWindowProcW(hwnd, msg, wp, lp);
}

int WINAPI wWinMain(HINSTANCE hInst, HINSTANCE, LPWSTR cmdLine, int nCmdShow) {
    INITCOMMONCONTROLSEX icc{ sizeof(icc), ICC_PROGRESS_CLASS };
    InitCommonControlsEx(&icc);
    CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);

    std::wstring cl = cmdLine ? cmdLine : L"";
    std::transform(cl.begin(), cl.end(), cl.begin(), ::towlower);
    g_isUninstall = (cl.find(L"--uninstall") != std::wstring::npos);

    WNDCLASSW wc{};
    wc.lpfnWndProc = SetupWndProc;
    wc.hInstance = hInst;
    wc.lpszClassName = L"WinZSetupCppClass";
    wc.hbrBackground = CreateSolidBrush(RGB(246, 248, 252));
    wc.hCursor = LoadCursorW(nullptr, IDC_ARROW);
    wc.hIcon = LoadIconW(hInst, MAKEINTRESOURCEW(1));
    RegisterClassW(&wc);

    int w = g_isUninstall ? 536 : 560;
    int h = g_isUninstall ? 302 : 450;
    int x = (GetSystemMetrics(SM_CXSCREEN) - w) / 2;
    int y = (GetSystemMetrics(SM_CYSCREEN) - h) / 2;
    HWND hwnd = CreateWindowExW(0, L"WinZSetupCppClass", L"WinZ Setup",
        WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU, x, y, w, h, nullptr, nullptr, hInst, nullptr);
    ShowWindow(hwnd, nCmdShow);
    UpdateWindow(hwnd);

    MSG m;
    while (GetMessageW(&m, nullptr, 0, 0)) {
        TranslateMessage(&m);
        DispatchMessageW(&m);
    }
    CoUninitialize();
    return 0;
}
