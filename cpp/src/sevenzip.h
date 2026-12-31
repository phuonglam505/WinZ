#pragma once
#include <windows.h>
#include <string>
#include <vector>
#include <functional>
#include <atomic>
#include <chrono>
#include <sstream>
#include <iomanip>
#include <filesystem>
#include "i18n.h"
#include "shell_reg.h"

namespace winz {

using NtProcFn = LONG(NTAPI*)(HANDLE);

struct ArchiveEntry {
    std::wstring full_path;
    std::wstring name;
    std::wstring dir_path;
    bool is_dir = false;
    uint64_t size = 0;
    uint64_t packed_size = 0;
    std::wstring modified;
    std::wstring attributes;
    std::wstring crc;
    std::wstring method;
    bool encrypted = false;
};

struct ArchiveSummary {
    std::wstring file_path;
    std::wstring archive_type;
    uint64_t physical_size = 0;
    std::wstring method;
    bool solid = false;
    size_t file_count = 0;
    size_t folder_count = 0;
    uint64_t total_uncompressed = 0;
    uint64_t total_compressed = 0;
    bool has_encrypted = false;
};

struct ProgressUpdate {
    int percent = -1;
    std::wstring status;
    double speed_mbps = 0.0;
    int eta_secs = -1;
};

struct TaskCtrl {
    std::atomic<bool> cancelled{ false };
    std::atomic<bool> paused{ false };
    HANDLE proc_handle = nullptr;

    void Cancel() {
        cancelled.store(true);
        if (paused.load()) TogglePause();
        if (proc_handle) TerminateProcess(proc_handle, 1);
    }

    bool TogglePause() {
        if (!proc_handle) return false;
        HMODULE ntdll = GetModuleHandleW(L"ntdll.dll");
        if (!ntdll) return false;
        bool now_paused = !paused.load();
        auto fn = reinterpret_cast<NtProcFn>(GetProcAddress(ntdll, now_paused ? "NtSuspendProcess" : "NtResumeProcess"));
        if (fn) {
            fn(proc_handle);
            paused.store(now_paused);
            return now_paused;
        }
        return false;
    }
};

inline std::wstring FormatSize(uint64_t bytes) {
    const wchar_t* units[] = { L"B", L"KB", L"MB", L"GB", L"TB" };
    double v = static_cast<double>(bytes);
    int u = 0;
    while (v >= 1024.0 && u < 4) { v /= 1024.0; ++u; }
    std::wstringstream ss;
    if (u == 0) ss << bytes << L" B";
    else ss << std::fixed << std::setprecision(1) << v << L" " << units[u];
    return ss.str();
}

inline std::wstring ToExtendedPath(const std::wstring& path) {
    if (path.size() < 240 || path.rfind(L"\\\\?\\", 0) == 0) return path;
    if (path.rfind(L"\\\\", 0) == 0) return L"\\\\?\\UNC\\" + path.substr(2);
    return L"\\\\?\\" + path;
}

inline bool ValidateSafeEntry(const std::wstring& rel, const std::wstring& attrs, std::wstring& errOut) {
    if (attrs.find(L'L') != std::wstring::npos || attrs.find(L'l') != std::wstring::npos) {
        errOut = L"Blocked potentially unsafe symlink: " + rel;
        return false;
    }
    std::wstring n = rel;
    std::replace(n.begin(), n.end(), L'/', L'\\');
    while (n.rfind(L".\\", 0) == 0) n = n.substr(2);
    if (n.empty() || n[0] == L'\\' || n.find(L':') != std::wstring::npos) {
        errOut = L"Blocked unsafe absolute/drive path: " + rel;
        return false;
    }
    int depth = 0;
    size_t start = 0;
    while (start <= n.size()) {
        size_t pos = n.find(L'\\', start);
        std::wstring seg = (pos == std::wstring::npos) ? n.substr(start) : n.substr(start, pos - start);
        if (seg == L"..") {
            --depth;
            if (depth < 0) {
                errOut = L"Blocked Zip Slip (Path Traversal): " + rel;
                return false;
            }
        } else if (!seg.empty() && seg != L".") {
            ++depth;
        }
        if (pos == std::wstring::npos) break;
        start = pos + 1;
    }
    return true;
}

inline std::wstring Find7zExe() {
    std::wstring dir = GetExeDir();
    std::wstring candidates[] = {
        dir + L"\\7z\\7z.exe",
        dir + L"\\7z.exe",
        L"C:\\Program Files\\7-Zip\\7z.exe",
        L"C:\\Program Files (x86)\\7-Zip\\7z.exe"
    };
    for (const auto& c : candidates) {
        if (GetFileAttributesW(c.c_str()) != INVALID_FILE_ATTRIBUTES) return c;
    }
    return L"";
}

inline std::wstring QuoteArg(const std::wstring& a) {
    if (a.find_first_of(L" \t\"") == std::wstring::npos) return a;
    std::wstring out = L"\"";
    for (wchar_t ch : a) {
        if (ch == L'"') out += L"\\\"";
        else out += ch;
    }
    out += L"\"";
    return out;
}

inline bool Run7zCapture(const std::wstring& cmdLine, std::string& stdoutOut, DWORD& exitCode) {
    SECURITY_ATTRIBUTES sa{ sizeof(sa), nullptr, TRUE };
    HANDLE hRead = nullptr, hWrite = nullptr;
    if (!CreatePipe(&hRead, &hWrite, &sa, 0)) return false;
    SetHandleInformation(hRead, HANDLE_FLAG_INHERIT, 0);

    STARTUPINFOW si{ sizeof(si) };
    si.dwFlags = STARTF_USESTDHANDLES | STARTF_USESHOWWINDOW;
    si.hStdOutput = hWrite;
    si.hStdError = hWrite;
    si.wShowWindow = SW_HIDE;

    PROCESS_INFORMATION pi{};
    std::wstring mutableCmd = cmdLine;
    BOOL ok = CreateProcessW(nullptr, mutableCmd.data(), nullptr, nullptr, TRUE, CREATE_NO_WINDOW, nullptr, nullptr, &si, &pi);
    CloseHandle(hWrite);
    if (!ok) { CloseHandle(hRead); return false; }

    char buf[4096];
    DWORD read = 0;
    while (ReadFile(hRead, buf, sizeof(buf), &read, nullptr) && read > 0) {
        stdoutOut.append(buf, read);
    }
    CloseHandle(hRead);
    WaitForSingleObject(pi.hProcess, INFINITE);
    GetExitCodeProcess(pi.hProcess, &exitCode);
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);
    return true;
}

inline bool ListArchive(const std::wstring& archivePath, const std::wstring& password,
                        std::vector<ArchiveEntry>& entries, ArchiveSummary& summary, std::wstring& errOut) {
    std::wstring exe = Find7zExe();
    if (exe.empty()) { errOut = L"7z.exe not found."; return false; }

    std::wstring cmd = QuoteArg(exe) + L" l -slt -sccUTF-8 -y " +
        (password.empty() ? L"-p" : QuoteArg(L"-p" + password)) +
        L" -- " + QuoteArg(ToExtendedPath(archivePath));

    std::string raw;
    DWORD code = 0;
    if (!Run7zCapture(cmd, raw, code)) { errOut = L"Failed to launch 7z.exe"; return false; }

    if (raw.find("Wrong password") != std::string::npos || raw.find("encrypted archive") != std::string::npos) {
        errOut = L"WRONG_PASSWORD";
        return false;
    }

    entries.clear();
    summary = ArchiveSummary{};
    summary.file_path = archivePath;

    bool inEntries = false;
    ArchiveEntry cur;
    bool hasCur = false;

    auto commit = [&]() {
        if (!hasCur || cur.full_path.empty()) { hasCur = false; return; }
        std::wstring n = cur.full_path;
        std::replace(n.begin(), n.end(), L'/', L'\\');
        while (n.rfind(L".\\", 0) == 0) n = n.substr(2);
        while (!n.empty() && n.front() == L'\\') n.erase(n.begin());
        while (!n.empty() && n.back() == L'\\') n.pop_back();
        if (n.empty()) { hasCur = false; return; }

        cur.full_path = n;
        auto slash = n.rfind(L'\\');
        if (slash != std::wstring::npos) {
            cur.dir_path = n.substr(0, slash);
            cur.name = n.substr(slash + 1);
        } else {
            cur.dir_path.clear();
            cur.name = n;
        }
        if (cur.is_dir) summary.folder_count++;
        else {
            summary.file_count++;
            summary.total_uncompressed += cur.size;
            summary.total_compressed += cur.packed_size;
        }
        if (cur.encrypted) summary.has_encrypted = true;
        entries.push_back(cur);
        hasCur = false;
    };

    std::istringstream iss(raw);
    std::string line;
    while (std::getline(iss, line)) {
        if (!line.empty() && line.back() == '\r') line.pop_back();
        if (line == "----------") { inEntries = true; continue; }

        auto eq = line.find(" = ");
        if (!inEntries) {
            if (eq != std::string::npos) {
                std::string k = line.substr(0, eq), v = line.substr(eq + 3);
                if (k == "Type") summary.archive_type = Utf8ToWide(v);
                else if (k == "Physical Size") summary.physical_size = std::strtoull(v.c_str(), nullptr, 10);
                else if (k == "Method") summary.method = Utf8ToWide(v);
                else if (k == "Solid") summary.solid = (v == "+");
            }
            continue;
        }

        if (line.empty()) { commit(); continue; }
        if (eq == std::string::npos) continue;
        std::string k = line.substr(0, eq), v = line.substr(eq + 3);
        if (k == "Path") {
            commit();
            cur = ArchiveEntry{};
            cur.full_path = Utf8ToWide(v);
            hasCur = true;
            continue;
        }
        if (!hasCur) continue;
        if (k == "Folder") cur.is_dir = (v == "+");
        else if (k == "Size") cur.size = std::strtoull(v.c_str(), nullptr, 10);
        else if (k == "Packed Size") cur.packed_size = std::strtoull(v.c_str(), nullptr, 10);
        else if (k == "Modified") cur.modified = Utf8ToWide(v.substr(0, std::min<size_t>(v.size(), 16)));
        else if (k == "Attributes") { cur.attributes = Utf8ToWide(v); if (v.find('D') != std::string::npos) cur.is_dir = true; }
        else if (k == "CRC") cur.crc = Utf8ToWide(v);
        else if (k == "Method") cur.method = Utf8ToWide(v);
        else if (k == "Encrypted") cur.encrypted = (v == "+");
    }
    commit();
    return true;
}

inline uint64_t EstimateTotalBytes(const std::vector<std::wstring>& paths) {
    uint64_t total = 0;
    std::error_code ec;
    for (const auto& p : paths) {
        std::filesystem::path fp(p);
        if (std::filesystem::is_regular_file(fp, ec)) {
            total += std::filesystem::file_size(fp, ec);
        } else if (std::filesystem::is_directory(fp, ec)) {
            for (const auto& it : std::filesystem::recursive_directory_iterator(fp, std::filesystem::directory_options::skip_permission_denied, ec)) {
                if (it.is_regular_file(ec)) total += it.file_size(ec);
            }
        }
    }
    return total;
}

inline bool Run7zWithProgress(const std::wstring& cmdLine, uint64_t totalBytes, TaskCtrl& ctrl,
                              const std::function<void(const ProgressUpdate&)>& onProgress, std::wstring& errOut) {
    SECURITY_ATTRIBUTES sa{ sizeof(sa), nullptr, TRUE };
    HANDLE hRead = nullptr, hWrite = nullptr;
    if (!CreatePipe(&hRead, &hWrite, &sa, 0)) { errOut = L"CreatePipe failed"; return false; }
    SetHandleInformation(hRead, HANDLE_FLAG_INHERIT, 0);

    STARTUPINFOW si{ sizeof(si) };
    si.dwFlags = STARTF_USESTDHANDLES | STARTF_USESHOWWINDOW;
    si.hStdOutput = hWrite;
    si.hStdError = hWrite;
    si.wShowWindow = SW_HIDE;

    PROCESS_INFORMATION pi{};
    std::wstring mutableCmd = cmdLine;
    BOOL ok = CreateProcessW(nullptr, mutableCmd.data(), nullptr, nullptr, TRUE, CREATE_NO_WINDOW, nullptr, nullptr, &si, &pi);
    CloseHandle(hWrite);
    if (!ok) { CloseHandle(hRead); errOut = L"Failed to start 7z.exe"; return false; }

    ctrl.proc_handle = pi.hProcess;
    auto started = std::chrono::steady_clock::now();

    char buf[256];
    DWORD read = 0;
    std::string line;
    std::string fullLog;

    auto emit = [&](const std::string& raw) {
        std::string s = raw;
        while (!s.empty() && (s.front() == ' ' || s.front() == '\t')) s.erase(s.begin());
        while (!s.empty() && (s.back() == ' ' || s.back() == '\r' || s.back() == '\n')) s.pop_back();
        if (s.empty()) return;

        auto pctPos = s.find('%');
        if (pctPos != std::string::npos && pctPos <= 3) {
            int pct = std::atoi(s.substr(0, pctPos).c_str());
            if (pct >= 0 && pct <= 100) {
                ProgressUpdate upd;
                upd.percent = pct;
                std::string rest = s.substr(pctPos + 1);
                while (!rest.empty() && rest.front() == ' ') rest.erase(rest.begin());
                upd.status = rest.empty() ? (std::to_wstring(pct) + L"%") : Utf8ToWide(rest);

                double secs = std::chrono::duration<double>(std::chrono::steady_clock::now() - started).count();
                if (totalBytes > 0 && secs > 0.2) {
                    double done = static_cast<double>(totalBytes) * (pct / 100.0);
                    upd.speed_mbps = (done / 1048576.0) / secs;
                    if (pct > 0 && pct < 100 && upd.speed_mbps > 0.01) {
                        double remMB = (static_cast<double>(totalBytes) - done) / 1048576.0;
                        upd.eta_secs = static_cast<int>(remMB / upd.speed_mbps);
                    }
                }
                onProgress(upd);
                return;
            }
        }
        fullLog += s + "\n";
    };

    while (ReadFile(hRead, buf, sizeof(buf), &read, nullptr) && read > 0) {
        if (ctrl.cancelled.load()) break;
        for (DWORD i = 0; i < read; ++i) {
            if (buf[i] == '\r' || buf[i] == '\n') {
                if (!line.empty()) { emit(line); line.clear(); }
            } else {
                line.push_back(buf[i]);
            }
        }
    }
    if (!line.empty()) emit(line);

    CloseHandle(hRead);
    WaitForSingleObject(pi.hProcess, INFINITE);
    DWORD code = 0;
    GetExitCodeProcess(pi.hProcess, &code);
    ctrl.proc_handle = nullptr;
    ctrl.paused.store(false);
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);

    if (ctrl.cancelled.load()) { errOut = L"Operation cancelled."; return false; }
    if (code != 0) {
        errOut = fullLog.empty() ? (L"7-Zip exit code: " + std::to_wstring(code)) : Utf8ToWide(fullLog.substr(0, std::min<size_t>(fullLog.size(), 500)));
        return false;
    }
    onProgress(ProgressUpdate{ 100, L"Done!", 0.0, 0 });
    return true;
}

} // namespace winz
