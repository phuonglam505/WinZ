#define UNICODE
#define _UNICODE
#define NOMINMAX

#include <windows.h>
#include <commctrl.h>
#include <commdlg.h>
#include <shlobj.h>
#include <shellapi.h>
#include <uxtheme.h>
#include <dwmapi.h>
#include <string>
#include <vector>
#include <set>
#include <thread>
#include <mutex>
#include <atomic>
#include <memory>
#include <algorithm>
#include <filesystem>

#include "i18n.h"
#include "formats.h"
#include "shell_reg.h"
#include "sevenzip.h"
#include "updater.h"

#pragma comment(lib, "user32.lib")
#pragma comment(lib, "gdi32.lib")
#pragma comment(lib, "comctl32.lib")
#pragma comment(lib, "uxtheme.lib")
#pragma comment(lib, "dwmapi.lib")
#pragma comment(lib, "shell32.lib")
#pragma comment(lib, "ole32.lib")
#pragma comment(lib, "comdlg32.lib")
#pragma comment(lib, "advapi32.lib")

using namespace winz;

// Control IDs
enum {
    IDC_BTN_OPEN = 101,
    IDC_BTN_ADD,
    IDC_BTN_EXTRACT,
    IDC_BTN_TEST,
    IDC_BTN_DELETE,
    IDC_BTN_INFO,
    IDC_BTN_SETTINGS,
    IDC_BTN_ABOUT,
    IDC_BTN_UP,
    IDC_BTN_REFRESH,
    IDC_EDIT_ADDR,
    IDC_EDIT_FILTER,
    IDC_LISTVIEW,
    IDC_STATUSBAR,
    // Progress dialog
    IDC_PROG_BAR = 201,
    IDC_PROG_STATUS,
    IDC_PROG_SPEED,
    IDC_PROG_PAUSE,
    IDC_PROG_BG,
    IDC_PROG_CANCEL,
    // Settings dialog
    IDC_SET_LANG = 301,
    IDC_SET_MENU_CHK,
    IDC_SET_MENU_FLAT,
    IDC_SET_WIN11_CHK,
    IDC_SET_RESTART_EXP,
    IDC_SET_APPLY,
    IDC_SET_UNREG,
    IDC_SET_CLOSE,
    // About & Update dialog
    IDC_ABOUT_LINK_WEB = 401,
    IDC_ABOUT_LINK_EMAIL,
    IDC_ABOUT_LINK_GH,
    IDC_ABOUT_UPD_STATUS,
    IDC_ABOUT_UPD_BAR,
    IDC_ABOUT_BTN_CHECK,
    IDC_ABOUT_BTN_DOWNLOAD,
    IDC_ABOUT_BTN_CLOSE,
};

#define WM_PROG_UPDATE       (WM_APP + 10)
#define WM_PROG_DONE         (WM_APP + 11)
#define WM_UPDATE_AVAILABLE  (WM_APP + 12)
#define WM_ABOUT_CHECK_DONE  (WM_APP + 13)
#define WM_ABOUT_DL_PROG     (WM_APP + 14)
#define WM_ABOUT_DL_DONE     (WM_APP + 15)

struct ListRow {
    bool is_up = false;
    bool is_dir = false;
    std::wstring name;
    std::wstring full_path;
    uint64_t size = 0;
    uint64_t packed = 0;
    std::wstring type_str;
    std::wstring modified;
};

struct AppState {
    HWND hwnd = nullptr;
    HFONT hFont = nullptr;
    HFONT hFontBold = nullptr;
    HFONT hFontTitle = nullptr;
    HBRUSH hBrushBg = nullptr;
    HBRUSH hBrushWhite = nullptr;
    HIMAGELIST hImgList = nullptr;
    HWND hBtnOpen{}, hBtnAdd{}, hBtnExtract{}, hBtnTest{}, hBtnDelete{}, hBtnInfo{}, hBtnSettings{}, hBtnAbout{};
    HWND hBtnUp{}, hBtnRefresh{}, hEditAddr{}, hEditFilter{}, hList{}, hStatus{};

    std::wstring lang = L"en";
    std::wstring current_dir;
    std::wstring open_archive;
    std::wstring archive_subpath;
    std::wstring archive_password;
    std::vector<ArchiveEntry> archive_entries;
    ArchiveSummary archive_summary;
    std::vector<ListRow> rows;

    std::mutex upd_mtx;
    GitHubRelease latest_release;
    bool update_prompted = false;
};

static AppState g_app;

static HFONT CreateUiFont(int pt, bool bold = false) {
    HDC hdc = GetDC(nullptr);
    int h = -MulDiv(pt, GetDeviceCaps(hdc, LOGPIXELSY), 72);
    ReleaseDC(nullptr, hdc);
    return CreateFontW(h, 0, 0, 0, bold ? FW_SEMIBOLD : FW_NORMAL, FALSE, FALSE, FALSE,
        DEFAULT_CHARSET, OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY,
        DEFAULT_PITCH | FF_SWISS, L"Segoe UI");
}

static void ApplyModernCorners(HWND hwnd) {
    // Windows 11 rounded corners (safe no-op on Windows 10)
    DWORD pref = 2; // DWMWCP_ROUND
    DwmSetWindowAttribute(hwnd, 33 /* DWMWA_WINDOW_CORNER_PREFERENCE */, &pref, sizeof(pref));
}

static std::wstring BrowseFolder(HWND owner, const std::wstring& title) {
    BROWSEINFOW bi{};
    bi.hwndOwner = owner;
    bi.lpszTitle = title.c_str();
    bi.ulFlags = BIF_NEWDIALOGSTYLE | BIF_RETURNONLYFSDIRS;
    LPITEMIDLIST pidl = SHBrowseForFolderW(&bi);
    if (!pidl) return {};
    wchar_t path[MAX_PATH]{};
    SHGetPathFromIDListW(pidl, path);
    CoTaskMemFree(pidl);
    return path;
}

static std::wstring BrowseOpenArchive(HWND owner) {
    wchar_t file[MAX_PATH]{};
    OPENFILENAMEW ofn{ sizeof(ofn) };
    ofn.hwndOwner = owner;
    ofn.lpstrFilter = L"Archives & Disk Images (*.zip;*.rar;*.7z;*.tar;*.gz;*.xz;*.zst;*.iso;*.img;*.wim;*.esd;*.cab)\0*.zip;*.rar;*.7z;*.tar;*.gz;*.xz;*.zst;*.iso;*.img;*.wim;*.esd;*.cab\0All Files (*.*)\0*.*\0";
    ofn.lpstrFile = file;
    ofn.nMaxFile = MAX_PATH;
    ofn.Flags = OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST;
    return GetOpenFileNameW(&ofn) ? std::wstring(file) : std::wstring{};
}

// ==================== SMOOTH PROGRESS DIALOG (MB/s + ETA + PAUSE + CANCEL) ====================
struct ProgressDlgCtx {
    std::wstring title;
    std::wstring desc;
    std::wstring cmd;
    uint64_t total_bytes = 0;
    TaskCtrl ctrl;
    bool success = false;
    std::wstring error;
    std::mutex mtx;
    ProgressUpdate latest;
    HWND hBar{}, hStatus{}, hSpeed{}, hPause{}, hCancel{};
    bool done = false;
};

static LRESULT CALLBACK ProgressWndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    auto* ctx = reinterpret_cast<ProgressDlgCtx*>(GetWindowLongPtrW(hwnd, GWLP_USERDATA));
    switch (msg) {
    case WM_CREATE: {
        auto* cs = reinterpret_cast<CREATESTRUCTW*>(lp);
        ctx = reinterpret_cast<ProgressDlgCtx*>(cs->lpCreateParams);
        SetWindowLongPtrW(hwnd, GWLP_USERDATA, reinterpret_cast<LONG_PTR>(ctx));
        ApplyModernCorners(hwnd);

        HFONT f = g_app.hFont ? g_app.hFont : CreateUiFont(9);
        HFONT fb = g_app.hFontBold ? g_app.hFontBold : CreateUiFont(10, true);

        HWND hDesc = CreateWindowW(L"STATIC", ctx->desc.c_str(), WS_CHILD | WS_VISIBLE | SS_PATHELLIPSIS, 20, 16, 460, 22, hwnd, nullptr, nullptr, nullptr);
        SendMessageW(hDesc, WM_SETFONT, (WPARAM)fb, TRUE);

        ctx->hStatus = CreateWindowW(L"STATIC", L"Initializing 7-Zip core...", WS_CHILD | WS_VISIBLE | SS_PATHELLIPSIS, 20, 42, 460, 20, hwnd, (HMENU)IDC_PROG_STATUS, nullptr, nullptr);
        SendMessageW(ctx->hStatus, WM_SETFONT, (WPARAM)f, TRUE);

        ctx->hBar = CreateWindowW(PROGRESS_CLASSW, nullptr, WS_CHILD | WS_VISIBLE | PBS_SMOOTH, 20, 70, 460, 18, hwnd, (HMENU)IDC_PROG_BAR, nullptr, nullptr);
        SendMessageW(ctx->hBar, PBM_SETRANGE32, 0, 100);

        ctx->hSpeed = CreateWindowW(L"STATIC", L"0%", WS_CHILD | WS_VISIBLE, 20, 96, 460, 20, hwnd, (HMENU)IDC_PROG_SPEED, nullptr, nullptr);
        SendMessageW(ctx->hSpeed, WM_SETFONT, (WPARAM)f, TRUE);

        HWND hBg = CreateWindowW(L"BUTTON", Tr(g_app.lang, "btn_bg").c_str(), WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 20, 128, 105, 30, hwnd, (HMENU)IDC_PROG_BG, nullptr, nullptr);
        ctx->hPause = CreateWindowW(L"BUTTON", Tr(g_app.lang, "btn_pause").c_str(), WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 272, 128, 100, 30, hwnd, (HMENU)IDC_PROG_PAUSE, nullptr, nullptr);
        ctx->hCancel = CreateWindowW(L"BUTTON", Tr(g_app.lang, "btn_cancel").c_str(), WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 380, 128, 100, 30, hwnd, (HMENU)IDC_PROG_CANCEL, nullptr, nullptr);
        SendMessageW(hBg, WM_SETFONT, (WPARAM)f, TRUE);
        SendMessageW(ctx->hPause, WM_SETFONT, (WPARAM)f, TRUE);
        SendMessageW(ctx->hCancel, WM_SETFONT, (WPARAM)f, TRUE);

        std::thread([hwnd, ctx]() {
            ctx->success = Run7zWithProgress(ctx->cmd, ctx->total_bytes, ctx->ctrl,
                [hwnd, ctx](const ProgressUpdate& u) {
                    {
                        std::lock_guard<std::mutex> lk(ctx->mtx);
                        ctx->latest = u;
                    }
                    PostMessageW(hwnd, WM_PROG_UPDATE, 0, 0);
                }, ctx->error);
            PostMessageW(hwnd, WM_PROG_DONE, 0, 0);
        }).detach();
        return 0;
    }
    case WM_PROG_UPDATE:
        if (ctx) {
            ProgressUpdate u;
            { std::lock_guard<std::mutex> lk(ctx->mtx); u = ctx->latest; }
            if (u.percent >= 0) SendMessageW(ctx->hBar, PBM_SETPOS, u.percent, 0);
            if (!u.status.empty()) SetWindowTextW(ctx->hStatus, u.status.c_str());
            std::wstringstream ss;
            ss << (u.percent >= 0 ? u.percent : 0) << L"%   \u2022   " << Tr(g_app.lang, "lbl_speed") << L" ";
            if (u.speed_mbps > 0.01) ss << std::fixed << std::setprecision(1) << u.speed_mbps << L" MB/s";
            else ss << L"...";
            ss << L"   \u2022   " << Tr(g_app.lang, "lbl_eta") << L" ";
            if (u.eta_secs >= 0) ss << std::setw(2) << std::setfill(L'0') << (u.eta_secs / 60) << L":" << std::setw(2) << (u.eta_secs % 60);
            else ss << L"...";
            SetWindowTextW(ctx->hSpeed, ss.str().c_str());
        }
        return 0;
    case WM_PROG_DONE:
        if (ctx) { ctx->done = true; DestroyWindow(hwnd); }
        return 0;
    case WM_COMMAND:
        if (ctx) {
            int id = LOWORD(wp);
            if (id == IDC_PROG_BG) ShowWindow(hwnd, SW_MINIMIZE);
            else if (id == IDC_PROG_PAUSE) {
                bool paused = ctx->ctrl.TogglePause();
                SetWindowTextW(ctx->hPause, Tr(g_app.lang, paused ? "btn_resume" : "btn_pause").c_str());
            } else if (id == IDC_PROG_CANCEL) {
                EnableWindow(ctx->hCancel, FALSE);
                ctx->ctrl.Cancel();
            }
        }
        return 0;
    case WM_CLOSE:
        if (ctx && !ctx->done) { ctx->ctrl.Cancel(); return 0; }
        DestroyWindow(hwnd);
        return 0;
    case WM_CTLCOLORSTATIC:
        SetBkColor((HDC)wp, RGB(248, 250, 252));
        return (LRESULT)(g_app.hBrushBg ? g_app.hBrushBg : GetStockObject(WHITE_BRUSH));
    }
    return DefWindowProcW(hwnd, msg, wp, lp);
}

static bool RunModalProgress(HWND owner, const std::wstring& title, const std::wstring& desc, const std::wstring& cmd, uint64_t totalBytes, std::wstring& errOut) {
    static bool reg = false;
    if (!reg) {
        WNDCLASSW wc{};
        wc.lpfnWndProc = ProgressWndProc;
        wc.hInstance = GetModuleHandleW(nullptr);
        wc.lpszClassName = L"WinZProgressClass";
        wc.hbrBackground = CreateSolidBrush(RGB(248, 250, 252));
        wc.hCursor = LoadCursorW(nullptr, IDC_ARROW);
        wc.hIcon = LoadIconW(GetModuleHandleW(nullptr), MAKEINTRESOURCEW(1));
        RegisterClassW(&wc);
        reg = true;
    }

    ProgressDlgCtx ctx;
    ctx.title = title;
    ctx.desc = desc;
    ctx.cmd = cmd;
    ctx.total_bytes = totalBytes;

    int w = 516, h = 210;
    int x = (GetSystemMetrics(SM_CXSCREEN) - w) / 2;
    int y = (GetSystemMetrics(SM_CYSCREEN) - h) / 2;
    if (owner) EnableWindow(owner, FALSE);
    HWND hDlg = CreateWindowExW(WS_EX_DLGMODALFRAME, L"WinZProgressClass", title.c_str(),
        WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_VISIBLE, x, y, w, h, owner, nullptr, GetModuleHandleW(nullptr), &ctx);

    MSG m;
    while (IsWindow(hDlg) && GetMessageW(&m, nullptr, 0, 0)) {
        TranslateMessage(&m);
        DispatchMessageW(&m);
    }
    if (owner) { EnableWindow(owner, TRUE); SetForegroundWindow(owner); }
    errOut = ctx.error;
    return ctx.success;
}

// ==================== ABOUT & SOFTWARE UPDATE DIALOG ====================
struct AboutDlgState {
    std::atomic<bool> alive{ true };
    bool downloading = false;
    HWND hwnd = nullptr;
    HWND hUpdStatus = nullptr;
    HWND hUpdBar = nullptr;
    HWND hBtnCheck = nullptr;
    HWND hBtnDownload = nullptr;
    std::wstring dl_path;
    int dl_pct = 0;
    double dl_mbps = 0.0;
    std::mutex mtx;
};

static void UpdateMainAboutBadge();

static void RefreshAboutUpdateUI(AboutDlgState* st) {
    if (!st || !st->alive) return;
    GitHubRelease rel;
    {
        std::lock_guard<std::mutex> lk(g_app.upd_mtx);
        rel = g_app.latest_release;
    }
    EnableWindow(st->hBtnCheck, TRUE);
    if (!rel.checked) {
        SetWindowTextW(st->hUpdStatus, Tr(g_app.lang, "about_checking").c_str());
        EnableWindow(st->hBtnDownload, FALSE);
    } else if (!rel.ok) {
        SetWindowTextW(st->hUpdStatus, Tr(g_app.lang, "about_check_err").c_str());
        EnableWindow(st->hBtnDownload, FALSE);
    } else if (rel.is_newer) {
        std::wstring msg = Tr(g_app.lang, "about_new_ver") + rel.tag + L"  (Current: v" + WINZ_VERSION + L")";
        SetWindowTextW(st->hUpdStatus, msg.c_str());
        EnableWindow(st->hBtnDownload, TRUE);
    } else {
        SetWindowTextW(st->hUpdStatus, Tr(g_app.lang, "about_uptodate").c_str());
        EnableWindow(st->hBtnDownload, FALSE);
    }
    UpdateMainAboutBadge();
}

static void StartAsyncUpdateCheck(std::shared_ptr<AboutDlgState> st) {
    if (!st || !st->alive) return;
    EnableWindow(st->hBtnCheck, FALSE);
    EnableWindow(st->hBtnDownload, FALSE);
    SetWindowTextW(st->hUpdStatus, Tr(g_app.lang, "about_checking").c_str());

    std::thread([st]() {
        GitHubRelease rel;
        CheckGitHubUpdate(rel);
        {
            std::lock_guard<std::mutex> lk(g_app.upd_mtx);
            g_app.latest_release = rel;
        }
        if (st->alive && IsWindow(st->hwnd)) {
            PostMessageW(st->hwnd, WM_ABOUT_CHECK_DONE, 0, 0);
        }
    }).detach();
}

static LRESULT CALLBACK AboutWndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    auto* sp = reinterpret_cast<std::shared_ptr<AboutDlgState>*>(GetWindowLongPtrW(hwnd, GWLP_USERDATA));
    switch (msg) {
    case WM_CREATE: {
        auto* cs = reinterpret_cast<CREATESTRUCTW*>(lp);
        sp = reinterpret_cast<std::shared_ptr<AboutDlgState>*>(cs->lpCreateParams);
        SetWindowLongPtrW(hwnd, GWLP_USERDATA, reinterpret_cast<LONG_PTR>(sp));
        auto st = *sp;
        st->hwnd = hwnd;
        ApplyModernCorners(hwnd);

        HFONT f = g_app.hFont;
        HFONT fb = g_app.hFontBold;
        HFONT ft = g_app.hFontTitle;

        // Top Brand Header (y = 0..84, white background painted in WM_PAINT)
        HWND hIcon = CreateWindowW(L"STATIC", nullptr, WS_CHILD | WS_VISIBLE | SS_ICON | SS_REALSIZEIMAGE,
            20, 18, 48, 48, hwnd, nullptr, nullptr, nullptr);
        HICON hAppIco = (HICON)LoadImageW(GetModuleHandleW(nullptr), MAKEINTRESOURCEW(1), IMAGE_ICON, 48, 48, LR_DEFAULTCOLOR);
        SendMessageW(hIcon, STM_SETICON, (WPARAM)hAppIco, 0);

        std::wstring titleVer = std::wstring(L"WinZ  v") + WINZ_VERSION;
        HWND hBrand = CreateWindowW(L"STATIC", titleVer.c_str(), WS_CHILD | WS_VISIBLE, 82, 16, 400, 28, hwnd, nullptr, nullptr, nullptr);
        SendMessageW(hBrand, WM_SETFONT, (WPARAM)ft, TRUE);

        HWND hDesc = CreateWindowW(L"STATIC", Tr(g_app.lang, "about_desc").c_str(), WS_CHILD | WS_VISIBLE, 82, 46, 415, 24, hwnd, nullptr, nullptr, nullptr);
        SendMessageW(hDesc, WM_SETFONT, (WPARAM)f, TRUE);

        // Contact & Links Section (y = 98..182)
        auto mkLinkRow = [&](int y, const char* lblKey, int linkId, const wchar_t* linkMarkup) {
            HWND hL = CreateWindowW(L"STATIC", Tr(g_app.lang, lblKey).c_str(), WS_CHILD | WS_VISIBLE, 22, y, 100, 20, hwnd, nullptr, nullptr, nullptr);
            SendMessageW(hL, WM_SETFONT, (WPARAM)fb, TRUE);
            HWND hLink = CreateWindowW(WC_LINK, linkMarkup, WS_CHILD | WS_VISIBLE | WS_TABSTOP, 126, y, 360, 22, hwnd, (HMENU)(INT_PTR)linkId, nullptr, nullptr);
            SendMessageW(hLink, WM_SETFONT, (WPARAM)f, TRUE);
        };
        mkLinkRow(100, "about_website", IDC_ABOUT_LINK_WEB,   L"<a href=\"https://phuonglam505.github.io/winz.html\">https://phuonglam.io.vn  (winz.html)</a>");
        mkLinkRow(126, "about_email",   IDC_ABOUT_LINK_EMAIL, L"<a href=\"mailto:hophuonglam@outlook.com\">hophuonglam@outlook.com</a>");
        mkLinkRow(152, "about_github",  IDC_ABOUT_LINK_GH,    L"<a href=\"https://github.com/phuonglam505/WinZ\">https://github.com/phuonglam505/WinZ</a>");

        // Open-Source Libraries & Credits (y = 192..282)
        HWND hOsHdr = CreateWindowW(L"STATIC", Tr(g_app.lang, "about_os_hdr").c_str(), WS_CHILD | WS_VISIBLE, 22, 192, 460, 20, hwnd, nullptr, nullptr, nullptr);
        SendMessageW(hOsHdr, WM_SETFONT, (WPARAM)fb, TRUE);

        HWND hOsBody = CreateWindowExW(WS_EX_CLIENTEDGE, L"EDIT", Tr(g_app.lang, "about_os_body").c_str(),
            WS_CHILD | WS_VISIBLE | ES_MULTILINE | ES_READONLY, 22, 216, 464, 64, hwnd, nullptr, nullptr, nullptr);
        SendMessageW(hOsBody, WM_SETFONT, (WPARAM)f, TRUE);

        // Software Update Section (y = 296..406)
        HWND hUpdHdr = CreateWindowW(L"STATIC", Tr(g_app.lang, "about_upd_hdr").c_str(), WS_CHILD | WS_VISIBLE, 22, 296, 460, 20, hwnd, nullptr, nullptr, nullptr);
        SendMessageW(hUpdHdr, WM_SETFONT, (WPARAM)fb, TRUE);

        st->hUpdStatus = CreateWindowW(L"STATIC", Tr(g_app.lang, "about_checking").c_str(), WS_CHILD | WS_VISIBLE | SS_PATHELLIPSIS,
            22, 320, 464, 22, hwnd, (HMENU)IDC_ABOUT_UPD_STATUS, nullptr, nullptr);
        SendMessageW(st->hUpdStatus, WM_SETFONT, (WPARAM)f, TRUE);

        st->hUpdBar = CreateWindowW(PROGRESS_CLASSW, nullptr, WS_CHILD | WS_VISIBLE | PBS_SMOOTH,
            22, 346, 464, 14, hwnd, (HMENU)IDC_ABOUT_UPD_BAR, nullptr, nullptr);
        SendMessageW(st->hUpdBar, PBM_SETRANGE32, 0, 100);

        st->hBtnCheck = CreateWindowW(L"BUTTON", Tr(g_app.lang, "about_btn_check").c_str(),
            WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 22, 370, 130, 30, hwnd, (HMENU)IDC_ABOUT_BTN_CHECK, nullptr, nullptr);
        st->hBtnDownload = CreateWindowW(L"BUTTON", Tr(g_app.lang, "about_btn_download").c_str(),
            WS_CHILD | WS_VISIBLE | BS_DEFPUSHBUTTON | WS_DISABLED, 160, 370, 160, 30, hwnd, (HMENU)IDC_ABOUT_BTN_DOWNLOAD, nullptr, nullptr);
        HWND hClose = CreateWindowW(L"BUTTON", Tr(g_app.lang, "btn_close").c_str(),
            WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 402, 370, 84, 30, hwnd, (HMENU)IDC_ABOUT_BTN_CLOSE, nullptr, nullptr);
        SendMessageW(st->hBtnCheck, WM_SETFONT, (WPARAM)f, TRUE);
        SendMessageW(st->hBtnDownload, WM_SETFONT, (WPARAM)fb, TRUE);
        SendMessageW(hClose, WM_SETFONT, (WPARAM)f, TRUE);

        // If startup check already completed, show it; otherwise kick off async check now
        bool alreadyChecked = false;
        {
            std::lock_guard<std::mutex> lk(g_app.upd_mtx);
            alreadyChecked = g_app.latest_release.checked;
        }
        if (alreadyChecked) RefreshAboutUpdateUI(st.get());
        else StartAsyncUpdateCheck(st);
        return 0;
    }
    case WM_PAINT: {
        PAINTSTRUCT ps;
        HDC hdc = BeginPaint(hwnd, &ps);
        RECT rc;
        GetClientRect(hwnd, &rc);
        RECT topBand{ 0, 0, rc.right, 84 };
        FillRect(hdc, &topBand, g_app.hBrushWhite);
        HPEN hPen = CreatePen(PS_SOLID, 1, RGB(226, 232, 240));
        HPEN hOld = (HPEN)SelectObject(hdc, hPen);
        MoveToEx(hdc, 0, 84, nullptr); LineTo(hdc, rc.right, 84);
        MoveToEx(hdc, 22, 184, nullptr); LineTo(hdc, rc.right - 22, 184);
        MoveToEx(hdc, 22, 288, nullptr); LineTo(hdc, rc.right - 22, 288);
        SelectObject(hdc, hOld);
        DeleteObject(hPen);
        EndPaint(hwnd, &ps);
        return 0;
    }
    case WM_CTLCOLORSTATIC: {
        HDC hdc = (HDC)wp;
        HWND hCtl = (HWND)lp;
        RECT r{};
        GetWindowRect(hCtl, &r);
        MapWindowPoints(HWND_DESKTOP, hwnd, (LPPOINT)&r, 2);
        if (r.top < 84) {
            SetBkColor(hdc, RGB(255, 255, 255));
            return (LRESULT)g_app.hBrushWhite;
        }
        SetBkColor(hdc, RGB(248, 250, 252));
        return (LRESULT)g_app.hBrushBg;
    }
    case WM_NOTIFY: {
        auto* nm = reinterpret_cast<NMHDR*>(lp);
        if (nm->code == NM_CLICK || nm->code == NM_RETURN) {
            auto* nml = reinterpret_cast<NMLINK*>(lp);
            if (nml->item.szUrl[0]) {
                ShellExecuteW(hwnd, L"open", nml->item.szUrl, nullptr, nullptr, SW_SHOWNORMAL);
            }
        }
        return 0;
    }
    case WM_ABOUT_CHECK_DONE:
        if (sp) RefreshAboutUpdateUI(sp->get());
        return 0;
    case WM_ABOUT_DL_PROG:
        if (sp) {
            auto st = *sp;
            int pct = 0; double mbps = 0.0;
            { std::lock_guard<std::mutex> lk(st->mtx); pct = st->dl_pct; mbps = st->dl_mbps; }
            SendMessageW(st->hUpdBar, PBM_SETPOS, pct, 0);
            std::wstringstream ss;
            ss << Tr(g_app.lang, "about_downloading") << L"  " << pct << L"%";
            if (mbps > 0.01) ss << L"  (" << std::fixed << std::setprecision(1) << mbps << L" MB/s)";
            SetWindowTextW(st->hUpdStatus, ss.str().c_str());
        }
        return 0;
    case WM_ABOUT_DL_DONE:
        if (sp) {
            auto st = *sp;
            st->downloading = false;
            if (wp == 1 && !st->dl_path.empty()) {
                ShellExecuteW(nullptr, L"open", st->dl_path.c_str(), nullptr, nullptr, SW_SHOWNORMAL);
                DestroyWindow(hwnd);
                PostMessageW(g_app.hwnd, WM_CLOSE, 0, 0);
            } else {
                SetWindowTextW(st->hUpdStatus, Tr(g_app.lang, "about_dl_err").c_str());
                EnableWindow(st->hBtnCheck, TRUE);
                EnableWindow(st->hBtnDownload, TRUE);
                ShellExecuteW(nullptr, L"open", L"https://github.com/phuonglam505/WinZ/releases/latest", nullptr, nullptr, SW_SHOWNORMAL);
            }
        }
        return 0;
    case WM_COMMAND:
        if (sp) {
            auto st = *sp;
            int id = LOWORD(wp);
            if (id == IDC_ABOUT_BTN_CHECK && !st->downloading) {
                StartAsyncUpdateCheck(st);
            } else if (id == IDC_ABOUT_BTN_DOWNLOAD && !st->downloading) {
                std::wstring url;
                {
                    std::lock_guard<std::mutex> lk(g_app.upd_mtx);
                    url = g_app.latest_release.download_url;
                }
                if (url.empty()) {
                    ShellExecuteW(nullptr, L"open", L"https://github.com/phuonglam505/WinZ/releases/latest", nullptr, nullptr, SW_SHOWNORMAL);
                    return 0;
                }
                st->downloading = true;
                EnableWindow(st->hBtnCheck, FALSE);
                EnableWindow(st->hBtnDownload, FALSE);
                SetWindowTextW(st->hUpdStatus, Tr(g_app.lang, "about_downloading").c_str());

                wchar_t tmp[MAX_PATH]{};
                GetTempPathW(MAX_PATH, tmp);
                std::wstring dest = std::wstring(tmp) + L"WinZ-Update-Setup.exe";
                st->dl_path = dest;

                std::thread([st, url, dest]() {
                    bool ok = DownloadFileWithProgress(url, dest, [st](int pct, double mbps) {
                        {
                            std::lock_guard<std::mutex> lk(st->mtx);
                            st->dl_pct = pct;
                            st->dl_mbps = mbps;
                        }
                        if (st->alive && IsWindow(st->hwnd)) {
                            PostMessageW(st->hwnd, WM_ABOUT_DL_PROG, 0, 0);
                        }
                    });
                    if (st->alive && IsWindow(st->hwnd)) {
                        PostMessageW(st->hwnd, WM_ABOUT_DL_DONE, ok ? 1 : 0, 0);
                    }
                }).detach();
            } else if (id == IDC_ABOUT_BTN_CLOSE) {
                DestroyWindow(hwnd);
            }
        }
        return 0;
    case WM_CLOSE:
        DestroyWindow(hwnd);
        return 0;
    case WM_DESTROY:
        if (sp) {
            (*sp)->alive = false;
            delete sp;
            SetWindowLongPtrW(hwnd, GWLP_USERDATA, 0);
        }
        return 0;
    }
    return DefWindowProcW(hwnd, msg, wp, lp);
}

static void ShowAboutDialog(HWND owner) {
    static bool reg = false;
    if (!reg) {
        WNDCLASSW wc{};
        wc.lpfnWndProc = AboutWndProc;
        wc.hInstance = GetModuleHandleW(nullptr);
        wc.lpszClassName = L"WinZAboutClass";
        wc.hbrBackground = CreateSolidBrush(RGB(248, 250, 252));
        wc.hCursor = LoadCursorW(nullptr, IDC_ARROW);
        wc.hIcon = LoadIconW(GetModuleHandleW(nullptr), MAKEINTRESOURCEW(1));
        RegisterClassW(&wc);
        reg = true;
    }
    auto* sp = new std::shared_ptr<AboutDlgState>(std::make_shared<AboutDlgState>());
    int w = 524, h = 456;
    int x = (GetSystemMetrics(SM_CXSCREEN) - w) / 2;
    int y = (GetSystemMetrics(SM_CYSCREEN) - h) / 2;
    EnableWindow(owner, FALSE);
    HWND hDlg = CreateWindowExW(WS_EX_DLGMODALFRAME, L"WinZAboutClass", Tr(g_app.lang, "about_title").c_str(),
        WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_VISIBLE, x, y, w, h, owner, nullptr, GetModuleHandleW(nullptr), sp);
    MSG m;
    while (IsWindow(hDlg) && GetMessageW(&m, nullptr, 0, 0)) {
        if (!IsDialogMessageW(hDlg, &m)) {
            TranslateMessage(&m);
            DispatchMessageW(&m);
        }
    }
    EnableWindow(owner, TRUE);
    SetForegroundWindow(owner);
}

// ==================== SETTINGS DIALOG (16 LANGUAGES + WIN10/11 MENU + 60 ICONS) ====================
static void ApplyUiLanguage();

static LRESULT CALLBACK SettingsWndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    static HWND hLangCombo, hMenuChk, hFlatChk, hWin11Chk;
    switch (msg) {
    case WM_CREATE: {
        ApplyModernCorners(hwnd);
        HFONT f = g_app.hFont;
        HFONT fb = g_app.hFontBold;

        HWND hL1 = CreateWindowW(L"STATIC", Tr(g_app.lang, "setup_lang").c_str(), WS_CHILD | WS_VISIBLE, 20, 18, 440, 20, hwnd, nullptr, nullptr, nullptr);
        SendMessageW(hL1, WM_SETFONT, (WPARAM)fb, TRUE);

        hLangCombo = CreateWindowW(L"COMBOBOX", nullptr, WS_CHILD | WS_VISIBLE | CBS_DROPDOWNLIST | WS_VSCROLL, 20, 42, 440, 260, hwnd, (HMENU)IDC_SET_LANG, nullptr, nullptr);
        SendMessageW(hLangCombo, WM_SETFONT, (WPARAM)f, TRUE);
        int selIdx = 0;
        const auto& langs = GetSupportedLanguages();
        for (size_t i = 0; i < langs.size(); ++i) {
            SendMessageW(hLangCombo, CB_ADDSTRING, 0, (LPARAM)langs[i].display);
            if (_wcsicmp(langs[i].code, g_app.lang.c_str()) == 0) selIdx = (int)i;
        }
        SendMessageW(hLangCombo, CB_SETCURSEL, selIdx, 0);

        hMenuChk = CreateWindowW(L"BUTTON", Tr(g_app.lang, "setup_opt_menu").c_str(), WS_CHILD | WS_VISIBLE | BS_AUTOCHECKBOX, 20, 86, 440, 24, hwnd, (HMENU)IDC_SET_MENU_CHK, nullptr, nullptr);
        SendMessageW(hMenuChk, WM_SETFONT, (WPARAM)f, TRUE);
        SendMessageW(hMenuChk, BM_SETCHECK, BST_CHECKED, 0);

        hFlatChk = CreateWindowW(L"BUTTON", L"Flat top-level menu (instead of WinZ \u25BA submenu)", WS_CHILD | WS_VISIBLE | BS_AUTOCHECKBOX, 40, 114, 420, 24, hwnd, (HMENU)IDC_SET_MENU_FLAT, nullptr, nullptr);
        SendMessageW(hFlatChk, WM_SETFONT, (WPARAM)f, TRUE);

        hWin11Chk = CreateWindowW(L"BUTTON", Tr(g_app.lang, "setup_opt_win11").c_str(), WS_CHILD | WS_VISIBLE | BS_AUTOCHECKBOX, 20, 148, 440, 24, hwnd, (HMENU)IDC_SET_WIN11_CHK, nullptr, nullptr);
        SendMessageW(hWin11Chk, WM_SETFONT, (WPARAM)f, TRUE);
        SendMessageW(hWin11Chk, BM_SETCHECK, IsWin11ClassicMenuActive() ? BST_CHECKED : BST_UNCHECKED, 0);

        HWND hRestart = CreateWindowW(L"BUTTON", Tr(g_app.lang, "set_restart_exp").c_str(), WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 20, 182, 230, 30, hwnd, (HMENU)IDC_SET_RESTART_EXP, nullptr, nullptr);
        SendMessageW(hRestart, WM_SETFONT, (WPARAM)f, TRUE);

        HWND hApply = CreateWindowW(L"BUTTON", Tr(g_app.lang, "set_apply").c_str(), WS_CHILD | WS_VISIBLE | BS_DEFPUSHBUTTON, 130, 236, 150, 32, hwnd, (HMENU)IDC_SET_APPLY, nullptr, nullptr);
        HWND hUnreg = CreateWindowW(L"BUTTON", Tr(g_app.lang, "set_unreg").c_str(), WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 288, 236, 95, 32, hwnd, (HMENU)IDC_SET_UNREG, nullptr, nullptr);
        HWND hClose = CreateWindowW(L"BUTTON", Tr(g_app.lang, "btn_close").c_str(), WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 390, 236, 70, 32, hwnd, (HMENU)IDC_SET_CLOSE, nullptr, nullptr);
        SendMessageW(hApply, WM_SETFONT, (WPARAM)fb, TRUE);
        SendMessageW(hUnreg, WM_SETFONT, (WPARAM)f, TRUE);
        SendMessageW(hClose, WM_SETFONT, (WPARAM)f, TRUE);
        return 0;
    }
    case WM_CTLCOLORSTATIC:
        SetBkColor((HDC)wp, RGB(248, 250, 252));
        return (LRESULT)g_app.hBrushBg;
    case WM_COMMAND: {
        int id = LOWORD(wp);
        if (id == IDC_SET_APPLY) {
            int idx = (int)SendMessageW(hLangCombo, CB_GETCURSEL, 0, 0);
            const auto& langs = GetSupportedLanguages();
            if (idx >= 0 && idx < (int)langs.size()) g_app.lang = langs[idx].code;
            bool menuOn = SendMessageW(hMenuChk, BM_GETCHECK, 0, 0) == BST_CHECKED;
            bool flat = SendMessageW(hFlatChk, BM_GETCHECK, 0, 0) == BST_CHECKED;
            bool win11 = SendMessageW(hWin11Chk, BM_GETCHECK, 0, 0) == BST_CHECKED;
            RegisterShellIntegration(g_app.lang, menuOn, flat, win11 ? 1 : 0);
            ApplyUiLanguage();
            MessageBoxW(hwnd, Tr(g_app.lang, "msg_applied").c_str(), L"WinZ", MB_OK | MB_ICONINFORMATION);
        } else if (id == IDC_SET_RESTART_EXP) {
            bool win11 = SendMessageW(hWin11Chk, BM_GETCHECK, 0, 0) == BST_CHECKED;
            SetWin11ClassicMenu(win11);
            if (HWND hTray = FindWindowW(L"Shell_TrayWnd", nullptr)) {
                PostMessageW(hTray, 0x5B4, 0, 0);
                Sleep(900);
            }
            ShellExecuteW(nullptr, L"open", L"explorer.exe", nullptr, nullptr, SW_SHOWNORMAL);
        } else if (id == IDC_SET_UNREG) {
            UnregisterAllShell();
            MessageBoxW(hwnd, L"All WinZ file associations & context menus removed.", L"WinZ", MB_OK | MB_ICONINFORMATION);
        } else if (id == IDC_SET_CLOSE) {
            DestroyWindow(hwnd);
        }
        return 0;
    }
    case WM_CLOSE:
        DestroyWindow(hwnd);
        return 0;
    }
    return DefWindowProcW(hwnd, msg, wp, lp);
}

static void ShowSettingsDialog(HWND owner) {
    static bool reg = false;
    if (!reg) {
        WNDCLASSW wc{};
        wc.lpfnWndProc = SettingsWndProc;
        wc.hInstance = GetModuleHandleW(nullptr);
        wc.lpszClassName = L"WinZSettingsClass";
        wc.hbrBackground = CreateSolidBrush(RGB(248, 250, 252));
        wc.hCursor = LoadCursorW(nullptr, IDC_ARROW);
        wc.hIcon = LoadIconW(GetModuleHandleW(nullptr), MAKEINTRESOURCEW(1));
        RegisterClassW(&wc);
        reg = true;
    }
    int w = 496, h = 320;
    int x = (GetSystemMetrics(SM_CXSCREEN) - w) / 2;
    int y = (GetSystemMetrics(SM_CYSCREEN) - h) / 2;
    EnableWindow(owner, FALSE);
    HWND hDlg = CreateWindowExW(WS_EX_DLGMODALFRAME, L"WinZSettingsClass", Tr(g_app.lang, "set_title").c_str(),
        WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_VISIBLE, x, y, w, h, owner, nullptr, GetModuleHandleW(nullptr), nullptr);
    MSG m;
    while (IsWindow(hDlg) && GetMessageW(&m, nullptr, 0, 0)) {
        TranslateMessage(&m);
        DispatchMessageW(&m);
    }
    EnableWindow(owner, TRUE);
    SetForegroundWindow(owner);
}

// ==================== MAIN WINDOW OPERATIONS ====================
static void UpdateMainAboutBadge() {
    if (!g_app.hBtnAbout) return;
    bool hasNew = false;
    std::wstring tag;
    {
        std::lock_guard<std::mutex> lk(g_app.upd_mtx);
        hasNew = g_app.latest_release.ok && g_app.latest_release.is_newer;
        tag = g_app.latest_release.tag;
    }
    if (hasNew) {
        std::wstring label = L"\u2605 " + Tr(g_app.lang, "tb_update");
        SetWindowTextW(g_app.hBtnAbout, label.c_str());
    } else {
        SetWindowTextW(g_app.hBtnAbout, Tr(g_app.lang, "tb_about").c_str());
    }
}

static void RenderListView() {
    ListView_DeleteAllItems(g_app.hList);
    g_app.rows.clear();

    wchar_t filterBuf[256]{};
    GetWindowTextW(g_app.hEditFilter, filterBuf, 256);
    std::wstring filter = filterBuf;
    std::transform(filter.begin(), filter.end(), filter.begin(), ::towlower);

    auto matchesFilter = [&](const std::wstring& name) {
        if (filter.empty()) return true;
        std::wstring low = name;
        std::transform(low.begin(), low.end(), low.begin(), ::towlower);
        return low.find(filter) != std::wstring::npos;
    };

    if (!g_app.open_archive.empty()) {
        std::wstring addr = g_app.archive_subpath.empty() ? g_app.open_archive : (g_app.open_archive + L"\\" + g_app.archive_subpath);
        SetWindowTextW(g_app.hEditAddr, addr.c_str());
        std::wstring fname = g_app.open_archive.substr(g_app.open_archive.find_last_of(L"\\/") + 1);
        SetWindowTextW(g_app.hwnd, (fname + L" \u2014 WinZ").c_str());

        g_app.rows.push_back({ true, true, L"..", L"", 0, 0, Tr(g_app.lang, "parent_folder"), L"" });

        std::set<std::wstring> vdirs;
        std::vector<ArchiveEntry> files;
        for (const auto& e : g_app.archive_entries) {
            std::wstring rel;
            if (g_app.archive_subpath.empty()) rel = e.full_path;
            else {
                std::wstring pref = g_app.archive_subpath + L"\\";
                if (e.full_path.size() <= pref.size() || _wcsnicmp(e.full_path.c_str(), pref.c_str(), pref.size()) != 0) continue;
                rel = e.full_path.substr(pref.size());
            }
            if (rel.empty()) continue;
            auto slash = rel.find(L'\\');
            if (slash != std::wstring::npos) vdirs.insert(rel.substr(0, slash));
            else if (e.is_dir) vdirs.insert(rel);
            else files.push_back(e);
        }

        for (const auto& d : vdirs) {
            if (!matchesFilter(d)) continue;
            std::wstring full = g_app.archive_subpath.empty() ? d : (g_app.archive_subpath + L"\\" + d);
            g_app.rows.push_back({ false, true, d, full, 0, 0, Tr(g_app.lang, "folder"), L"" });
        }
        std::sort(files.begin(), files.end(), [](const auto& a, const auto& b) { return _wcsicmp(a.name.c_str(), b.name.c_str()) < 0; });
        for (const auto& e : files) {
            if (!matchesFilter(e.name)) continue;
            g_app.rows.push_back({ false, false, e.name, e.full_path, e.size, e.packed_size, Tr(g_app.lang, "file"), e.modified });
        }
    } else {
        SetWindowTextW(g_app.hEditAddr, g_app.current_dir.c_str());
        SetWindowTextW(g_app.hwnd, (g_app.current_dir + L" \u2014 WinZ").c_str());

        std::filesystem::path cur(g_app.current_dir);
        if (cur.has_parent_path() && cur.parent_path() != cur) {
            g_app.rows.push_back({ true, true, L"..", L"", 0, 0, Tr(g_app.lang, "parent_folder"), L"" });
        }

        std::error_code ec;
        std::vector<ListRow> dirs, files;
        for (const auto& it : std::filesystem::directory_iterator(cur, std::filesystem::directory_options::skip_permission_denied, ec)) {
            std::wstring name = it.path().filename().wstring();
            if (!matchesFilter(name)) continue;
            if (it.is_directory(ec)) dirs.push_back({ false, true, name, it.path().wstring(), 0, 0, Tr(g_app.lang, "folder"), L"" });
            else if (it.is_regular_file(ec)) files.push_back({ false, false, name, it.path().wstring(), it.file_size(ec), 0, Tr(g_app.lang, "file"), L"" });
        }
        std::sort(dirs.begin(), dirs.end(), [](const auto& a, const auto& b) { return _wcsicmp(a.name.c_str(), b.name.c_str()) < 0; });
        std::sort(files.begin(), files.end(), [](const auto& a, const auto& b) { return _wcsicmp(a.name.c_str(), b.name.c_str()) < 0; });
        for (auto& d : dirs) g_app.rows.push_back(std::move(d));
        for (auto& f : files) g_app.rows.push_back(std::move(f));
    }

    for (int i = 0; i < (int)g_app.rows.size(); ++i) {
        const auto& r = g_app.rows[i];
        LVITEMW lvi{};
        lvi.mask = LVIF_TEXT | LVIF_IMAGE;
        lvi.iItem = i;
        lvi.pszText = const_cast<LPWSTR>(r.name.c_str());
        lvi.iImage = r.is_up ? 0 : (r.is_dir ? 1 : (IsArchiveExt(r.name) ? 2 : 3));
        ListView_InsertItem(g_app.hList, &lvi);

        std::wstring sz = r.is_dir ? L"" : FormatSize(r.size);
        std::wstring pk = (!r.is_dir && r.packed > 0) ? FormatSize(r.packed) : L"";
        std::wstring ratio = (!r.is_dir && r.size > 0 && r.packed > 0) ? (std::to_wstring((int)((100.0 * r.packed) / r.size)) + L"%") : L"";
        ListView_SetItemText(g_app.hList, i, 1, const_cast<LPWSTR>(sz.c_str()));
        ListView_SetItemText(g_app.hList, i, 2, const_cast<LPWSTR>(pk.c_str()));
        ListView_SetItemText(g_app.hList, i, 3, const_cast<LPWSTR>(ratio.c_str()));
        ListView_SetItemText(g_app.hList, i, 4, const_cast<LPWSTR>(r.type_str.c_str()));
        ListView_SetItemText(g_app.hList, i, 5, const_cast<LPWSTR>(r.modified.c_str()));
    }

    std::wstring updNote;
    {
        std::lock_guard<std::mutex> lk(g_app.upd_mtx);
        if (g_app.latest_release.ok && g_app.latest_release.is_newer)
            updNote = L"  |  \u2605 " + Tr(g_app.lang, "about_new_ver") + g_app.latest_release.tag;
    }

    std::wstring st;
    if (!g_app.open_archive.empty()) {
        st = L"  " + std::to_wstring(g_app.archive_summary.file_count) + L" files, " +
             std::to_wstring(g_app.archive_summary.folder_count) + L" folders  |  " +
             FormatSize(g_app.archive_summary.total_uncompressed) + L" \u2192 " + FormatSize(g_app.archive_summary.physical_size) +
             L"  |  WinZ v" + WINZ_VERSION + updNote;
    } else {
        st = L"  " + std::to_wstring(g_app.rows.size()) + L" items  |  WinZ v" + WINZ_VERSION + updNote;
    }
    SendMessageW(g_app.hStatus, SB_SETTEXTW, 0, (LPARAM)st.c_str());
}

static void OpenArchive(const std::wstring& path) {
    SetCursor(LoadCursorW(nullptr, IDC_WAIT));
    std::wstring err;
    std::vector<ArchiveEntry> entries;
    ArchiveSummary summary;
    if (ListArchive(path, g_app.archive_password, entries, summary, err)) {
        g_app.open_archive = path;
        auto slash = path.find_last_of(L"\\/");
        if (slash != std::wstring::npos) g_app.current_dir = path.substr(0, slash);
        g_app.archive_subpath.clear();
        g_app.archive_entries = std::move(entries);
        g_app.archive_summary = summary;
        RenderListView();
    } else {
        MessageBoxW(g_app.hwnd, err.c_str(), L"WinZ", MB_OK | MB_ICONERROR);
    }
    SetCursor(LoadCursorW(nullptr, IDC_ARROW));
}

static void NavigateUp() {
    if (!g_app.open_archive.empty()) {
        if (g_app.archive_subpath.empty()) {
            g_app.open_archive.clear();
            g_app.archive_entries.clear();
        } else {
            auto pos = g_app.archive_subpath.rfind(L'\\');
            if (pos != std::wstring::npos) g_app.archive_subpath = g_app.archive_subpath.substr(0, pos);
            else g_app.archive_subpath.clear();
        }
        RenderListView();
    } else {
        std::filesystem::path p(g_app.current_dir);
        if (p.has_parent_path() && p.parent_path() != p) {
            g_app.current_dir = p.parent_path().wstring();
            RenderListView();
        }
    }
}

static void DoExtract(HWND owner, const std::wstring& archive, const std::wstring& destDir, const std::vector<std::wstring>& specific = {}) {
    std::wstring exe = Find7zExe();
    if (exe.empty()) { MessageBoxW(owner, L"7z.exe not found.", L"WinZ", MB_OK | MB_ICONERROR); return; }

    uint64_t totalBytes = 0;
    std::vector<ArchiveEntry> entries;
    ArchiveSummary summary;
    std::wstring err;
    if (ListArchive(archive, g_app.archive_password, entries, summary, err)) {
        for (const auto& e : entries) {
            if (!ValidateSafeEntry(e.full_path, e.attributes, err)) {
                MessageBoxW(owner, err.c_str(), L"WinZ Security", MB_OK | MB_ICONERROR);
                return;
            }
        }
        totalBytes = summary.total_uncompressed > 0 ? summary.total_uncompressed : summary.physical_size;
    }
    if (totalBytes == 0) {
        std::error_code ec;
        totalBytes = std::filesystem::file_size(archive, ec);
    }

    CreateDirectoryW(destDir.c_str(), nullptr);
    std::wstring cmd = QuoteArg(exe) + L" x " + QuoteArg(L"-o" + ToExtendedPath(destDir)) + L" -aoa -sccUTF-8 -bsp1 -y " +
        (g_app.archive_password.empty() ? L"-p" : QuoteArg(L"-p" + g_app.archive_password)) +
        L" -- " + QuoteArg(ToExtendedPath(archive));
    for (const auto& s : specific) cmd += L" " + QuoteArg(s);

    std::wstring fname = archive.substr(archive.find_last_of(L"\\/") + 1);
    if (!RunModalProgress(owner, Tr(g_app.lang, "tb_extract"), L"Extracting " + fname, cmd, totalBytes, err)) {
        MessageBoxW(owner, err.c_str(), L"WinZ", MB_OK | MB_ICONERROR);
    }
}

static void DoCompress(HWND owner, const std::vector<std::wstring>& sources, const std::wstring& archivePath, const std::wstring& fmt = L"7z") {
    std::wstring exe = Find7zExe();
    if (exe.empty()) { MessageBoxW(owner, L"7z.exe not found.", L"WinZ", MB_OK | MB_ICONERROR); return; }

    uint64_t totalBytes = EstimateTotalBytes(sources);
    std::wstring cmd = QuoteArg(exe) + L" a -t" + fmt + L" -mx=5 -sccUTF-8 -bsp1 -y -- " + QuoteArg(ToExtendedPath(archivePath));
    for (const auto& s : sources) cmd += L" " + QuoteArg(ToExtendedPath(s));

    std::wstring fname = archivePath.substr(archivePath.find_last_of(L"\\/") + 1);
    std::wstring err;
    if (!RunModalProgress(owner, Tr(g_app.lang, "tb_add"), L"Creating " + fname, cmd, totalBytes, err)) {
        MessageBoxW(owner, err.c_str(), L"WinZ", MB_OK | MB_ICONERROR);
    }
}

static void DoDeleteSelected(HWND owner) {
    std::vector<std::wstring> sel;
    int i = -1;
    while ((i = ListView_GetNextItem(g_app.hList, i, LVNI_SELECTED)) != -1) {
        if (!g_app.rows[i].is_up) sel.push_back(g_app.rows[i].full_path);
    }
    if (sel.empty()) return;
    if (MessageBoxW(owner, Tr(g_app.lang, "del_confirm").c_str(), L"WinZ", MB_YESNO | MB_ICONQUESTION) != IDYES) return;

    if (!g_app.open_archive.empty()) {
        std::wstring exe = Find7zExe();
        if (exe.empty()) return;
        std::wstring cmd = QuoteArg(exe) + L" d -sccUTF-8 -bsp1 -y -- " + QuoteArg(ToExtendedPath(g_app.open_archive));
        for (const auto& s : sel) cmd += L" " + QuoteArg(s);
        std::wstring err;
        if (RunModalProgress(owner, Tr(g_app.lang, "tb_delete"), L"Deleting items...", cmd, 0, err))
            OpenArchive(g_app.open_archive);
        else
            MessageBoxW(owner, err.c_str(), L"WinZ", MB_OK | MB_ICONERROR);
    } else {
        std::wstring doubleNull;
        for (const auto& p : sel) { doubleNull += p; doubleNull.push_back(L'\0'); }
        doubleNull.push_back(L'\0');
        SHFILEOPSTRUCTW op{};
        op.hwnd = owner;
        op.wFunc = FO_DELETE;
        op.pFrom = doubleNull.c_str();
        op.fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION;
        SHFileOperationW(&op);
        RenderListView();
    }
}

static void ApplyUiLanguage() {
    SetWindowTextW(g_app.hBtnOpen,     Tr(g_app.lang, "btn_open").c_str());
    SetWindowTextW(g_app.hBtnAdd,      Tr(g_app.lang, "tb_add").c_str());
    SetWindowTextW(g_app.hBtnExtract,  Tr(g_app.lang, "tb_extract").c_str());
    SetWindowTextW(g_app.hBtnTest,     Tr(g_app.lang, "tb_test").c_str());
    SetWindowTextW(g_app.hBtnDelete,   Tr(g_app.lang, "tb_delete").c_str());
    SetWindowTextW(g_app.hBtnInfo,     Tr(g_app.lang, "tb_info").c_str());
    SetWindowTextW(g_app.hBtnSettings, Tr(g_app.lang, "tb_settings").c_str());
    SetWindowTextW(g_app.hBtnUp,       Tr(g_app.lang, "btn_up").c_str());
    SendMessageW(g_app.hEditFilter, EM_SETCUEBANNER, FALSE, (LPARAM)Tr(g_app.lang, "filter_cue").c_str());
    UpdateMainAboutBadge();

    const char* cols[] = { "col_name", "col_size", "col_packed", "col_ratio", "col_type", "col_modified" };
    for (int i = 0; i < 6; ++i) {
        std::wstring t = Tr(g_app.lang, cols[i]);
        LVCOLUMNW col{};
        col.mask = LVCF_TEXT;
        col.pszText = const_cast<LPWSTR>(t.c_str());
        ListView_SetColumn(g_app.hList, i, &col);
    }
    RenderListView();
}

static void LayoutMainWindow(int w, int h) {
    // Right-align Settings & About cleanly on the top white toolbar strip
    int aboutW = 92;
    int setW = 86;
    int rightStart = std::max(496, w - aboutW - setW - 18);
    MoveWindow(g_app.hBtnSettings, rightStart, 9, setW, 30, TRUE);
    MoveWindow(g_app.hBtnAbout,    rightStart + setW + 6, 9, aboutW, 30, TRUE);

    // Address bar & filter row
    MoveWindow(g_app.hBtnUp,      12, 56, 62, 26, TRUE);
    MoveWindow(g_app.hBtnRefresh, 78, 56, 30, 26, TRUE);
    int filterW = 200;
    int addrW = std::max(120, w - 124 - filterW - 18);
    MoveWindow(g_app.hEditAddr,   114, 56, addrW, 26, TRUE);
    MoveWindow(g_app.hEditFilter, 120 + addrW, 56, filterW, 26, TRUE);

    // ListView & StatusBar
    MoveWindow(g_app.hList,       12, 90, std::max(200, w - 24), std::max(100, h - 118), TRUE);
    SendMessageW(g_app.hStatus, WM_SIZE, 0, 0);
}

static LRESULT CALLBACK MainWndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    switch (msg) {
    case WM_CREATE: {
        g_app.hwnd = hwnd;
        g_app.hFont = CreateUiFont(9, false);
        g_app.hFontBold = CreateUiFont(9, true);
        g_app.hFontTitle = CreateUiFont(14, true);
        g_app.hBrushBg = CreateSolidBrush(RGB(246, 248, 252));
        g_app.hBrushWhite = CreateSolidBrush(RGB(255, 255, 255));
        ApplyModernCorners(hwnd);

        auto mkBtn = [&](int id, int x, int w, const char* key, bool bold = true) {
            HWND b = CreateWindowW(L"BUTTON", Tr(g_app.lang, key).c_str(),
                WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, x, 9, w, 30, hwnd, (HMENU)(INT_PTR)id, nullptr, nullptr);
            SendMessageW(b, WM_SETFONT, (WPARAM)(bold ? g_app.hFontBold : g_app.hFont), TRUE);
            return b;
        };
        // Core archive actions (left)
        g_app.hBtnOpen     = mkBtn(IDC_BTN_OPEN,     12,  74, "btn_open");
        g_app.hBtnAdd      = mkBtn(IDC_BTN_ADD,      92,  74, "tb_add");
        g_app.hBtnExtract  = mkBtn(IDC_BTN_EXTRACT,  172, 82, "tb_extract");
        g_app.hBtnTest     = mkBtn(IDC_BTN_TEST,     260, 74, "tb_test", false);
        g_app.hBtnDelete   = mkBtn(IDC_BTN_DELETE,   340, 74, "tb_delete", false);
        g_app.hBtnInfo     = mkBtn(IDC_BTN_INFO,     420, 68, "tb_info", false);
        // Utility actions (right-aligned in LayoutMainWindow)
        g_app.hBtnSettings = mkBtn(IDC_BTN_SETTINGS, 810, 86, "tb_settings", false);
        g_app.hBtnAbout    = mkBtn(IDC_BTN_ABOUT,    902, 92, "tb_about", false);

        g_app.hBtnUp      = CreateWindowW(L"BUTTON", Tr(g_app.lang, "btn_up").c_str(), WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 12, 56, 62, 26, hwnd, (HMENU)IDC_BTN_UP, nullptr, nullptr);
        g_app.hBtnRefresh = CreateWindowW(L"BUTTON", L"\u27F3", WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 78, 56, 30, 26, hwnd, (HMENU)IDC_BTN_REFRESH, nullptr, nullptr);
        g_app.hEditAddr   = CreateWindowExW(WS_EX_CLIENTEDGE, L"EDIT", L"", WS_CHILD | WS_VISIBLE | ES_AUTOHSCROLL, 114, 56, 560, 26, hwnd, (HMENU)IDC_EDIT_ADDR, nullptr, nullptr);
        g_app.hEditFilter = CreateWindowExW(WS_EX_CLIENTEDGE, L"EDIT", L"", WS_CHILD | WS_VISIBLE | ES_AUTOHSCROLL, 680, 56, 200, 26, hwnd, (HMENU)IDC_EDIT_FILTER, nullptr, nullptr);
        SendMessageW(g_app.hBtnUp, WM_SETFONT, (WPARAM)g_app.hFont, TRUE);
        SendMessageW(g_app.hBtnRefresh, WM_SETFONT, (WPARAM)g_app.hFont, TRUE);
        SendMessageW(g_app.hEditAddr, WM_SETFONT, (WPARAM)g_app.hFont, TRUE);
        SendMessageW(g_app.hEditFilter, WM_SETFONT, (WPARAM)g_app.hFont, TRUE);
        SendMessageW(g_app.hEditFilter, EM_SETCUEBANNER, FALSE, (LPARAM)Tr(g_app.lang, "filter_cue").c_str());

        g_app.hList = CreateWindowExW(WS_EX_CLIENTEDGE, WC_LISTVIEWW, L"",
            WS_CHILD | WS_VISIBLE | LVS_REPORT | LVS_SHOWSELALWAYS,
            12, 90, 960, 500, hwnd, (HMENU)IDC_LISTVIEW, nullptr, nullptr);
        ListView_SetExtendedListViewStyle(g_app.hList, LVS_EX_FULLROWSELECT | LVS_EX_DOUBLEBUFFER | LVS_EX_GRIDLINES);
        SetWindowTheme(g_app.hList, L"Explorer", nullptr);
        SendMessageW(g_app.hList, WM_SETFONT, (WPARAM)g_app.hFont, TRUE);

        g_app.hImgList = ImageList_Create(18, 18, ILC_COLOR32 | ILC_MASK, 4, 4);
        SHSTOCKICONINFO sii{ sizeof(sii) };
        auto addStock = [&](SHSTOCKICONID id) {
            if (SUCCEEDED(SHGetStockIconInfo(id, SHGSI_ICON | SHGSI_SMALLICON, &sii))) {
                ImageList_AddIcon(g_app.hImgList, sii.hIcon);
                DestroyIcon(sii.hIcon);
            }
        };
        addStock(SIID_FOLDERBACK);
        addStock(SIID_FOLDER);
        HICON hApp = LoadIconW(GetModuleHandleW(nullptr), MAKEINTRESOURCEW(1));
        ImageList_AddIcon(g_app.hImgList, hApp);
        addStock(SIID_DOCNOASSOC);
        ListView_SetImageList(g_app.hList, g_app.hImgList, LVSIL_SMALL);

        const char* cols[] = { "col_name", "col_size", "col_packed", "col_ratio", "col_type", "col_modified" };
        int widths[] = { 360, 95, 95, 65, 130, 145 };
        for (int i = 0; i < 6; ++i) {
            std::wstring title = Tr(g_app.lang, cols[i]);
            LVCOLUMNW c{};
            c.mask = LVCF_TEXT | LVCF_WIDTH | LVCF_FMT;
            c.fmt = (i >= 1 && i <= 3) ? LVCFMT_RIGHT : LVCFMT_LEFT;
            c.cx = widths[i];
            c.pszText = const_cast<LPWSTR>(title.c_str());
            ListView_InsertColumn(g_app.hList, i, &c);
        }

        g_app.hStatus = CreateWindowW(STATUSCLASSNAMEW, L"", WS_CHILD | WS_VISIBLE | SBARS_SIZEGRIP, 0, 0, 0, 0, hwnd, (HMENU)IDC_STATUSBAR, nullptr, nullptr);
        DragAcceptFiles(hwnd, TRUE);
        return 0;
    }
    case WM_PAINT: {
        PAINTSTRUCT ps;
        HDC hdc = BeginPaint(hwnd, &ps);
        RECT rc;
        GetClientRect(hwnd, &rc);
        RECT topBar{ 0, 0, rc.right, 48 };
        FillRect(hdc, &topBar, g_app.hBrushWhite);
        HPEN hPen = CreatePen(PS_SOLID, 1, RGB(226, 232, 240));
        HPEN hOld = (HPEN)SelectObject(hdc, hPen);
        MoveToEx(hdc, 0, 48, nullptr);
        LineTo(hdc, rc.right, 48);
        SelectObject(hdc, hOld);
        DeleteObject(hPen);
        EndPaint(hwnd, &ps);
        return 0;
    }
    case WM_SIZE:
        LayoutMainWindow(LOWORD(lp), HIWORD(lp));
        InvalidateRect(hwnd, nullptr, FALSE);
        return 0;
    case WM_UPDATE_AVAILABLE:
        UpdateMainAboutBadge();
        RenderListView();
        if (!g_app.update_prompted) {
            g_app.update_prompted = true;
            ShowAboutDialog(hwnd);
        }
        return 0;
    case WM_DROPFILES: {
        HDROP hDrop = (HDROP)wp;
        UINT count = DragQueryFileW(hDrop, 0xFFFFFFFF, nullptr, 0);
        std::vector<std::wstring> files;
        for (UINT i = 0; i < count; ++i) {
            wchar_t buf[MAX_PATH]{};
            DragQueryFileW(hDrop, i, buf, MAX_PATH);
            files.push_back(buf);
        }
        DragFinish(hDrop);
        if (files.size() == 1 && IsArchiveExt(files[0])) OpenArchive(files[0]);
        else if (!files.empty()) {
            std::filesystem::path p(files[0]);
            std::wstring outArc = (p.parent_path() / (p.stem().wstring() + L".7z")).wstring();
            DoCompress(hwnd, files, outArc, L"7z");
            RenderListView();
        }
        return 0;
    }
    case WM_NOTIFY: {
        auto* nm = reinterpret_cast<NMHDR*>(lp);
        if (nm->idFrom == IDC_LISTVIEW && nm->code == NM_DBLCLK) {
            int idx = ListView_GetNextItem(g_app.hList, -1, LVNI_SELECTED);
            if (idx >= 0 && idx < (int)g_app.rows.size()) {
                const auto r = g_app.rows[idx];
                if (r.is_up) NavigateUp();
                else if (!g_app.open_archive.empty()) {
                    if (r.is_dir) { g_app.archive_subpath = r.full_path; RenderListView(); }
                    else {
                        wchar_t tmp[MAX_PATH]{};
                        GetTempPathW(MAX_PATH, tmp);
                        std::wstring viewDir = std::wstring(tmp) + L"WinZ_View";
                        DoExtract(hwnd, g_app.open_archive, viewDir, { r.full_path });
                        std::wstring f = viewDir + L"\\" + r.full_path;
                        if (GetFileAttributesW(f.c_str()) != INVALID_FILE_ATTRIBUTES)
                            ShellExecuteW(hwnd, L"open", f.c_str(), nullptr, nullptr, SW_SHOWNORMAL);
                    }
                } else {
                    if (r.is_dir) { g_app.current_dir = r.full_path; RenderListView(); }
                    else if (IsArchiveExt(r.full_path)) OpenArchive(r.full_path);
                    else ShellExecuteW(hwnd, L"open", r.full_path.c_str(), nullptr, nullptr, SW_SHOWNORMAL);
                }
            }
        }
        return 0;
    }
    case WM_COMMAND: {
        int id = LOWORD(wp);
        if (id == IDC_EDIT_FILTER && HIWORD(wp) == EN_CHANGE) { RenderListView(); return 0; }
        switch (id) {
        case IDC_BTN_OPEN: {
            std::wstring f = BrowseOpenArchive(hwnd);
            if (!f.empty()) OpenArchive(f);
            break;
        }
        case IDC_BTN_UP: NavigateUp(); break;
        case IDC_BTN_REFRESH:
            if (!g_app.open_archive.empty()) OpenArchive(g_app.open_archive);
            else RenderListView();
            break;
        case IDC_BTN_EXTRACT: {
            std::wstring arc = g_app.open_archive;
            if (arc.empty()) {
                int idx = ListView_GetNextItem(g_app.hList, -1, LVNI_SELECTED);
                if (idx >= 0 && idx < (int)g_app.rows.size() && IsArchiveExt(g_app.rows[idx].full_path))
                    arc = g_app.rows[idx].full_path;
            }
            if (arc.empty()) arc = BrowseOpenArchive(hwnd);
            if (!arc.empty()) {
                std::wstring dest = BrowseFolder(hwnd, L"Select extraction destination folder");
                if (!dest.empty()) {
                    DoExtract(hwnd, arc, dest);
                    ShellExecuteW(nullptr, L"open", L"explorer.exe", (L"\"" + dest + L"\"").c_str(), nullptr, SW_SHOWNORMAL);
                }
            }
            break;
        }
        case IDC_BTN_ADD: {
            std::vector<std::wstring> sel;
            int i = -1;
            while ((i = ListView_GetNextItem(g_app.hList, i, LVNI_SELECTED)) != -1) {
                if (!g_app.rows[i].is_up && g_app.open_archive.empty()) sel.push_back(g_app.rows[i].full_path);
            }
            if (!sel.empty()) {
                std::filesystem::path p(sel[0]);
                std::wstring base = sel.size() == 1 ? p.stem().wstring() : p.parent_path().filename().wstring();
                if (base.empty()) base = L"Archive";
                std::wstring outArc = (p.parent_path() / (base + L".7z")).wstring();
                DoCompress(hwnd, sel, outArc, L"7z");
                RenderListView();
            }
            break;
        }
        case IDC_BTN_TEST: {
            std::wstring arc = g_app.open_archive;
            if (arc.empty()) {
                int idx = ListView_GetNextItem(g_app.hList, -1, LVNI_SELECTED);
                if (idx >= 0 && idx < (int)g_app.rows.size() && IsArchiveExt(g_app.rows[idx].full_path))
                    arc = g_app.rows[idx].full_path;
            }
            if (!arc.empty()) {
                std::wstring exe = Find7zExe();
                std::wstring err;
                std::error_code ec;
                uint64_t sz = std::filesystem::file_size(arc, ec);
                std::wstring cmd = QuoteArg(exe) + L" t -sccUTF-8 -bsp1 -y -- " + QuoteArg(ToExtendedPath(arc));
                if (RunModalProgress(hwnd, Tr(g_app.lang, "tb_test"), L"Testing " + arc, cmd, sz, err))
                    MessageBoxW(hwnd, L"Archive integrity OK! No errors found.", L"WinZ", MB_OK | MB_ICONINFORMATION);
                else
                    MessageBoxW(hwnd, err.c_str(), L"WinZ", MB_OK | MB_ICONERROR);
            }
            break;
        }
        case IDC_BTN_DELETE:
            DoDeleteSelected(hwnd);
            break;
        case IDC_BTN_INFO:
            if (!g_app.open_archive.empty()) {
                std::wstring info = L"Archive: " + g_app.archive_summary.file_path +
                    L"\nType: " + g_app.archive_summary.archive_type + L" | Method: " + g_app.archive_summary.method +
                    L"\nFiles: " + std::to_wstring(g_app.archive_summary.file_count) +
                    L" | Folders: " + std::to_wstring(g_app.archive_summary.folder_count) +
                    L"\nUncompressed: " + FormatSize(g_app.archive_summary.total_uncompressed) +
                    L"\nCompressed: " + FormatSize(g_app.archive_summary.physical_size);
                MessageBoxW(hwnd, info.c_str(), L"WinZ Archive Info", MB_OK | MB_ICONINFORMATION);
            }
            break;
        case IDC_BTN_SETTINGS:
            ShowSettingsDialog(hwnd);
            break;
        case IDC_BTN_ABOUT:
            ShowAboutDialog(hwnd);
            break;
        }
        return 0;
    }
    case WM_DESTROY:
        PostQuitMessage(0);
        return 0;
    }
    return DefWindowProcW(hwnd, msg, wp, lp);
}

int WINAPI wWinMain(HINSTANCE hInst, HINSTANCE, LPWSTR, int nCmdShow) {
    INITCOMMONCONTROLSEX icc{ sizeof(icc), ICC_LISTVIEW_CLASSES | ICC_PROGRESS_CLASS | ICC_BAR_CLASSES | ICC_LINK_CLASS };
    InitCommonControlsEx(&icc);
    CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);

    g_app.lang = LoadLanguageSetting();

    int argc = 0;
    LPWSTR* argv = CommandLineToArgvW(GetCommandLineW(), &argc);
    std::vector<std::wstring> args;
    for (int i = 1; i < argc; ++i) args.emplace_back(argv[i]);
    if (argv) LocalFree(argv);

    // Handle CLI commands directly (0ms startup!)
    if (!args.empty()) {
        std::wstring cmd = args[0];
        std::transform(cmd.begin(), cmd.end(), cmd.begin(), ::towlower);
        if (cmd == L"--register-icons" || cmd == L"--install") {
            bool menuOn = true, flat = false;
            int win11 = -1;
            std::wstring lang = g_app.lang;
            for (const auto& a : args) {
                std::wstring al = a;
                std::transform(al.begin(), al.end(), al.begin(), ::towlower);
                if (al == L"--no-context-menu") menuOn = false;
                else if (al == L"--menu-flat") flat = true;
                else if (al == L"--win11-classic") win11 = 1;
                else if (al == L"--win11-modern") win11 = 0;
                else if (al.rfind(L"--lang=", 0) == 0) lang = a.substr(7);
            }
            RegisterShellIntegration(lang, menuOn, flat, win11);
            return 0;
        }
        if (cmd == L"--unregister-icons" || cmd == L"--uninstall") {
            UnregisterAllShell();
            return 0;
        }
        if ((cmd == L"--quick-7z" || cmd == L"--quick-zip") && args.size() >= 2) {
            std::wstring fmt = (cmd == L"--quick-7z") ? L"7z" : L"zip";
            std::vector<std::wstring> srcs(args.begin() + 1, args.end());
            std::filesystem::path p(srcs[0]);
            std::wstring base = srcs.size() == 1 ? p.stem().wstring() : p.parent_path().filename().wstring();
            if (base.empty()) base = L"Archive";
            std::wstring outArc = (p.parent_path() / (base + L"." + fmt)).wstring();
            DoCompress(nullptr, srcs, outArc, fmt);
            return 0;
        }
        if ((cmd == L"--extract-here" || cmd == L"--extract-folder") && args.size() >= 2) {
            std::filesystem::path p(args[1]);
            std::wstring dest = (cmd == L"--extract-folder")
                ? (p.parent_path() / p.stem()).wstring()
                : p.parent_path().wstring();
            DoExtract(nullptr, args[1], dest);
            return 0;
        }
        if (cmd == L"--extract" && args.size() >= 2) {
            std::wstring dest = BrowseFolder(nullptr, L"Select extraction destination folder");
            if (!dest.empty()) DoExtract(nullptr, args[1], dest);
            return 0;
        }
        if (cmd == L"--test" && args.size() >= 2) {
            std::wstring exe = Find7zExe(), err;
            std::error_code ec;
            uint64_t sz = std::filesystem::file_size(args[1], ec);
            std::wstring c = QuoteArg(exe) + L" t -sccUTF-8 -bsp1 -y -- " + QuoteArg(ToExtendedPath(args[1]));
            if (RunModalProgress(nullptr, Tr(g_app.lang, "tb_test"), L"Testing " + args[1], c, sz, err))
                MessageBoxW(nullptr, L"Archive integrity OK!", L"WinZ", MB_OK | MB_ICONINFORMATION);
            else
                MessageBoxW(nullptr, err.c_str(), L"WinZ", MB_OK | MB_ICONERROR);
            return 0;
        }
    }

    WNDCLASSW wc{};
    wc.lpfnWndProc = MainWndProc;
    wc.hInstance = hInst;
    wc.lpszClassName = L"WinZMainWindowClass";
    wc.hbrBackground = CreateSolidBrush(RGB(246, 248, 252));
    wc.hCursor = LoadCursorW(nullptr, IDC_ARROW);
    wc.hIcon = LoadIconW(hInst, MAKEINTRESOURCEW(1));
    RegisterClassW(&wc);

    wchar_t desktop[MAX_PATH]{};
    SHGetFolderPathW(nullptr, CSIDL_DESKTOPDIRECTORY, nullptr, 0, desktop);
    g_app.current_dir = desktop;

    HWND hwnd = CreateWindowExW(0, L"WinZMainWindowClass", Tr(g_app.lang, "app_title").c_str(),
        WS_OVERLAPPEDWINDOW, CW_USEDEFAULT, CW_USEDEFAULT, 1020, 640, nullptr, nullptr, hInst, nullptr);
    ShowWindow(hwnd, nCmdShow);
    UpdateWindow(hwnd);

    if (!args.empty() && GetFileAttributesW(args[0].c_str()) != INVALID_FILE_ATTRIBUTES) {
        if (IsArchiveExt(args[0])) OpenArchive(args[0]);
        else if (std::filesystem::is_directory(args[0])) { g_app.current_dir = args[0]; RenderListView(); }
        else RenderListView();
    } else {
        RenderListView();
    }

    // Automatic silent background update detection on startup
    std::thread([hwnd]() {
        Sleep(1200);
        GitHubRelease rel;
        if (CheckGitHubUpdate(rel)) {
            {
                std::lock_guard<std::mutex> lk(g_app.upd_mtx);
                g_app.latest_release = rel;
            }
            if (rel.is_newer && IsWindow(hwnd)) {
                PostMessageW(hwnd, WM_UPDATE_AVAILABLE, 0, 0);
            }
        }
    }).detach();

    MSG msg;
    while (GetMessageW(&msg, nullptr, 0, 0)) {
        if (msg.message == WM_KEYDOWN) {
            bool ctrl = (GetKeyState(VK_CONTROL) & 0x8000) != 0;
            bool alt  = (GetKeyState(VK_MENU) & 0x8000) != 0;
            if (ctrl && msg.wParam == 'O') { SendMessageW(hwnd, WM_COMMAND, IDC_BTN_OPEN, 0); continue; }
            if (msg.wParam == VK_F5) { SendMessageW(hwnd, WM_COMMAND, IDC_BTN_REFRESH, 0); continue; }
            if (msg.wParam == VK_F1) { SendMessageW(hwnd, WM_COMMAND, IDC_BTN_ABOUT, 0); continue; }
            if (msg.wParam == VK_RETURN && GetFocus() == g_app.hEditAddr) {
                wchar_t buf[MAX_PATH]{};
                GetWindowTextW(g_app.hEditAddr, buf, MAX_PATH);
                std::wstring p = buf;
                if (GetFileAttributesW(p.c_str()) != INVALID_FILE_ATTRIBUTES) {
                    if (std::filesystem::is_directory(p)) { g_app.open_archive.clear(); g_app.current_dir = p; RenderListView(); }
                    else if (IsArchiveExt(p)) OpenArchive(p);
                }
                continue;
            }
            if (msg.wParam == VK_DELETE && GetFocus() == g_app.hList) { SendMessageW(hwnd, WM_COMMAND, IDC_BTN_DELETE, 0); continue; }
            if (msg.wParam == VK_BACK && GetFocus() == g_app.hList) { NavigateUp(); continue; }
            (void)alt;
        }
        TranslateMessage(&msg);
        DispatchMessageW(&msg);
    }

    CoUninitialize();
    return 0;
}
