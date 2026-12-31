#pragma once
#include <windows.h>
#include <winhttp.h>
#include <string>
#include <fstream>
#include <functional>
#include <chrono>
#include "i18n.h"

#pragma comment(lib, "winhttp.lib")

namespace winz {

inline constexpr const wchar_t* WINZ_VERSION = L"5.0.0";
inline constexpr const char*    WINZ_VERSION_A = "5.0.0";

struct GitHubRelease {
    bool checked = false;
    bool ok = false;
    std::wstring tag;
    std::wstring html_url;
    std::wstring download_url;
    bool is_newer = false;
};

inline bool CheckGitHubUpdate(GitHubRelease& out) {
    out = GitHubRelease{};
    out.checked = true;

    HINTERNET hSession = WinHttpOpen(L"WinZ-Updater/5.0.0", WINHTTP_ACCESS_TYPE_DEFAULT_PROXY,
        WINHTTP_NO_PROXY_NAME, WINHTTP_NO_PROXY_BYPASS, 0);
    if (!hSession) return false;

    DWORD timeout = 8000;
    WinHttpSetTimeouts(hSession, timeout, timeout, timeout, timeout);

    HINTERNET hConnect = WinHttpConnect(hSession, L"api.github.com", INTERNET_DEFAULT_HTTPS_PORT, 0);
    if (!hConnect) { WinHttpCloseHandle(hSession); return false; }

    HINTERNET hRequest = WinHttpOpenRequest(hConnect, L"GET", L"/repos/phuonglam505/WinZ/releases/latest",
        nullptr, WINHTTP_NO_REFERER, WINHTTP_DEFAULT_ACCEPT_TYPES, WINHTTP_FLAG_SECURE);
    if (!hRequest) { WinHttpCloseHandle(hConnect); WinHttpCloseHandle(hSession); return false; }

    WinHttpAddRequestHeaders(hRequest, L"Accept: application/vnd.github+json\r\n", -1, WINHTTP_ADDREQ_FLAG_ADD);
    BOOL sent = WinHttpSendRequest(hRequest, WINHTTP_NO_ADDITIONAL_HEADERS, 0, WINHTTP_NO_REQUEST_DATA, 0, 0, 0)
             && WinHttpReceiveResponse(hRequest, nullptr);

    std::string body;
    if (sent) {
        DWORD statusCode = 0, sz = sizeof(statusCode);
        WinHttpQueryHeaders(hRequest, WINHTTP_QUERY_STATUS_CODE | WINHTTP_QUERY_FLAG_NUMBER,
            WINHTTP_HEADER_NAME_BY_INDEX, &statusCode, &sz, WINHTTP_NO_HEADER_INDEX);
        if (statusCode == 200) {
            DWORD avail = 0;
            while (WinHttpQueryDataAvailable(hRequest, &avail) && avail > 0) {
                std::string chunk(avail, '\0');
                DWORD read = 0;
                if (WinHttpReadData(hRequest, chunk.data(), avail, &read))
                    body.append(chunk.data(), read);
            }
        }
    }

    WinHttpCloseHandle(hRequest);
    WinHttpCloseHandle(hConnect);
    WinHttpCloseHandle(hSession);
    if (body.empty()) return false;

    auto extractJsonStr = [&](const std::string& key, size_t startPos = 0) -> std::string {
        std::string needle = "\"" + key + "\":\"";
        auto pos = body.find(needle, startPos);
        if (pos == std::string::npos) return {};
        pos += needle.size();
        auto end = body.find('"', pos);
        return end != std::string::npos ? body.substr(pos, end - pos) : std::string{};
    };

    std::string tag = extractJsonStr("tag_name");
    if (tag.empty()) return false;
    std::string htmlUrl = extractJsonStr("html_url");

    // Prefer .exe setup asset if multiple assets exist
    std::string dl;
    size_t searchPos = 0;
    while (true) {
        std::string needle = "\"browser_download_url\":\"";
        auto pos = body.find(needle, searchPos);
        if (pos == std::string::npos) break;
        pos += needle.size();
        auto end = body.find('"', pos);
        if (end == std::string::npos) break;
        std::string candidate = body.substr(pos, end - pos);
        if (dl.empty()) dl = candidate;
        if (candidate.size() >= 4 && candidate.substr(candidate.size() - 4) == ".exe") {
            dl = candidate;
            break;
        }
        searchPos = end + 1;
    }

    out.ok = true;
    out.tag = Utf8ToWide(tag);
    out.html_url = htmlUrl.empty() ? L"https://github.com/phuonglam505/WinZ/releases/latest" : Utf8ToWide(htmlUrl);
    out.download_url = Utf8ToWide(dl);

    auto parseVer = [](const std::string& s) {
        int maj = 0, min = 0, pat = 0;
        const char* p = s.c_str();
        if (*p == 'v' || *p == 'V') ++p;
        sscanf_s(p, "%d.%d.%d", &maj, &min, &pat);
        return maj * 10000 + min * 100 + pat;
    };
    out.is_newer = parseVer(tag) > parseVer(WINZ_VERSION_A);
    return true;
}

inline bool DownloadFileWithProgress(
    const std::wstring& url,
    const std::wstring& destPath,
    const std::function<void(int pct, double mbps)>& onProgress)
{
    URL_COMPONENTS uc{};
    uc.dwStructSize = sizeof(uc);
    wchar_t host[256]{};
    wchar_t path[2048]{};
    uc.lpszHostName = host;
    uc.dwHostNameLength = 256;
    uc.lpszUrlPath = path;
    uc.dwUrlPathLength = 2048;
    if (!WinHttpCrackUrl(url.c_str(), (DWORD)url.size(), 0, &uc)) return false;

    HINTERNET hSession = WinHttpOpen(L"WinZ-Updater/5.0.0", WINHTTP_ACCESS_TYPE_DEFAULT_PROXY,
        WINHTTP_NO_PROXY_NAME, WINHTTP_NO_PROXY_BYPASS, 0);
    if (!hSession) return false;

    DWORD redir = WINHTTP_OPTION_REDIRECT_POLICY_ALWAYS;
    WinHttpSetOption(hSession, WINHTTP_OPTION_REDIRECT_POLICY, &redir, sizeof(redir));

    HINTERNET hConnect = WinHttpConnect(hSession, host, uc.nPort, 0);
    if (!hConnect) { WinHttpCloseHandle(hSession); return false; }

    DWORD flags = (uc.nScheme == INTERNET_SCHEME_HTTPS) ? WINHTTP_FLAG_SECURE : 0;
    HINTERNET hRequest = WinHttpOpenRequest(hConnect, L"GET", path, nullptr,
        WINHTTP_NO_REFERER, WINHTTP_DEFAULT_ACCEPT_TYPES, flags);
    if (!hRequest) { WinHttpCloseHandle(hConnect); WinHttpCloseHandle(hSession); return false; }

    bool ok = false;
    if (WinHttpSendRequest(hRequest, WINHTTP_NO_ADDITIONAL_HEADERS, 0, WINHTTP_NO_REQUEST_DATA, 0, 0, 0)
        && WinHttpReceiveResponse(hRequest, nullptr))
    {
        DWORD statusCode = 0, sz = sizeof(statusCode);
        WinHttpQueryHeaders(hRequest, WINHTTP_QUERY_STATUS_CODE | WINHTTP_QUERY_FLAG_NUMBER,
            WINHTTP_HEADER_NAME_BY_INDEX, &statusCode, &sz, WINHTTP_NO_HEADER_INDEX);

        if (statusCode == 200) {
            wchar_t lenBuf[64]{};
            DWORD lenSz = sizeof(lenBuf);
            uint64_t totalBytes = 0;
            if (WinHttpQueryHeaders(hRequest, WINHTTP_QUERY_CONTENT_LENGTH, WINHTTP_HEADER_NAME_BY_INDEX, lenBuf, &lenSz, WINHTTP_NO_HEADER_INDEX)) {
                totalBytes = _wcstoui64(lenBuf, nullptr, 10);
            }

            std::ofstream ofs(destPath, std::ios::binary);
            if (ofs.is_open()) {
                auto t0 = std::chrono::steady_clock::now();
                uint64_t downloaded = 0;
                char buf[32768];
                DWORD read = 0;
                int lastPct = -1;
                while (WinHttpReadData(hRequest, buf, sizeof(buf), &read) && read > 0) {
                    ofs.write(buf, read);
                    downloaded += read;
                    double secs = std::chrono::duration<double>(std::chrono::steady_clock::now() - t0).count();
                    double mbps = secs > 0.05 ? (downloaded / (1024.0 * 1024.0)) / secs : 0.0;
                    int pct = totalBytes > 0 ? (int)((downloaded * 100) / totalBytes) : 50;
                    if (pct > 100) pct = 100;
                    if (pct != lastPct && onProgress) {
                        lastPct = pct;
                        onProgress(pct, mbps);
                    }
                }
                ofs.close();
                ok = downloaded > 0;
                if (ok && onProgress) onProgress(100, 0.0);
            }
        }
    }

    WinHttpCloseHandle(hRequest);
    WinHttpCloseHandle(hConnect);
    WinHttpCloseHandle(hSession);
    return ok;
}

} // namespace winz
