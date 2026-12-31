#pragma once
#include <windows.h>
#include <winhttp.h>
#include <string>
#include <fstream>
#include "i18n.h"

#pragma comment(lib, "winhttp.lib")

namespace winz {

inline constexpr const wchar_t* WINZ_VERSION = L"4.0.0";

struct GitHubRelease {
    std::wstring tag;
    std::wstring download_url;
    bool is_newer = false;
};

inline bool CheckGitHubUpdate(GitHubRelease& out) {
    HINTERNET hSession = WinHttpOpen(L"WinZ-Updater/4.0.0", WINHTTP_ACCESS_TYPE_DEFAULT_PROXY, WINHTTP_NO_PROXY_NAME, WINHTTP_NO_PROXY_BYPASS, 0);
    if (!hSession) return false;
    HINTERNET hConnect = WinHttpConnect(hSession, L"api.github.com", INTERNET_DEFAULT_HTTPS_PORT, 0);
    if (!hConnect) { WinHttpCloseHandle(hSession); return false; }
    HINTERNET hRequest = WinHttpOpenRequest(hConnect, L"GET", L"/repos/phuonglam505/WinZ/releases/latest", nullptr, WINHTTP_NO_REFERER, WINHTTP_DEFAULT_ACCEPT_TYPES, WINHTTP_FLAG_SECURE);
    if (!hRequest) { WinHttpCloseHandle(hConnect); WinHttpCloseHandle(hSession); return false; }

    WinHttpAddRequestHeaders(hRequest, L"Accept: application/vnd.github+json\r\n", -1, WINHTTP_ADDREQ_FLAG_ADD);
    BOOL sent = WinHttpSendRequest(hRequest, WINHTTP_NO_ADDITIONAL_HEADERS, 0, WINHTTP_NO_REQUEST_DATA, 0, 0, 0)
             && WinHttpReceiveResponse(hRequest, nullptr);

    std::string body;
    if (sent) {
        DWORD avail = 0;
        while (WinHttpQueryDataAvailable(hRequest, &avail) && avail > 0) {
            std::string chunk(avail, '\0');
            DWORD read = 0;
            if (WinHttpReadData(hRequest, chunk.data(), avail, &read))
                body.append(chunk.data(), read);
        }
    }

    WinHttpCloseHandle(hRequest);
    WinHttpCloseHandle(hConnect);
    WinHttpCloseHandle(hSession);
    if (body.empty()) return false;

    auto extractJsonStr = [&](const std::string& key) -> std::string {
        std::string needle = "\"" + key + "\":\"";
        auto pos = body.find(needle);
        if (pos == std::string::npos) return {};
        pos += needle.size();
        auto end = body.find('"', pos);
        return end != std::string::npos ? body.substr(pos, end - pos) : std::string{};
    };

    std::string tag = extractJsonStr("tag_name");
    std::string dl = extractJsonStr("browser_download_url");
    if (tag.empty()) return false;

    out.tag = Utf8ToWide(tag);
    out.download_url = Utf8ToWide(dl);

    auto parseVer = [](const std::string& s) {
        int maj = 0, min = 0, pat = 0;
        const char* p = s.c_str();
        if (*p == 'v' || *p == 'V') ++p;
        sscanf_s(p, "%d.%d.%d", &maj, &min, &pat);
        return maj * 10000 + min * 100 + pat;
    };
    out.is_newer = parseVer(tag) > parseVer("4.0.0");
    return true;
}

} // namespace winz
