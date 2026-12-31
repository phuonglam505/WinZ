#pragma once
#define LIBARCHIVE_STATIC
#include <archive.h>
#include <archive_entry.h>

#include <windows.h>
#include <string>
#include <vector>
#include <set>
#include <atomic>
#include <functional>
#include <chrono>
#include <sstream>
#include <iomanip>
#include <filesystem>
#include <algorithm>
#include <ctime>
#include "i18n.h"

#pragma comment(lib, "bcrypt.lib")

namespace winz {

struct ArchiveEntry {
    std::wstring full_path;
    std::wstring name;
    uint64_t size = 0;
    uint64_t packed_size = 0;
    bool is_dir = false;
    std::wstring modified;
    std::wstring attributes;
};

struct ArchiveSummary {
    std::wstring file_path;
    std::wstring archive_type;
    std::wstring method;
    uint64_t physical_size = 0;
    uint64_t total_uncompressed = 0;
    size_t file_count = 0;
    size_t folder_count = 0;
};

struct ProgressUpdate {
    int percent = 0;
    double speed_mbps = 0.0;
    int eta_secs = -1;
    std::wstring status;
};

struct TaskCtrl {
    std::atomic<bool> cancelled{ false };
    std::atomic<bool> paused{ false };

    void Cancel() {
        cancelled = true;
        paused = false;
    }

    bool TogglePause() {
        bool next = !paused.load();
        paused = next;
        return next;
    }

    bool WaitIfPaused() const {
        while (paused.load() && !cancelled.load()) {
            Sleep(40);
        }
        return !cancelled.load();
    }
};

inline std::wstring FormatSize(uint64_t bytes) {
    const wchar_t* units[] = { L"B", L"KB", L"MB", L"GB", L"TB" };
    double v = static_cast<double>(bytes);
    int idx = 0;
    while (v >= 1024.0 && idx < 4) { v /= 1024.0; ++idx; }
    std::wstringstream ss;
    if (idx == 0) ss << bytes << L" B";
    else ss << std::fixed << std::setprecision(1) << v << L" " << units[idx];
    return ss.str();
}

inline std::wstring ToExtendedPath(const std::wstring& p) {
    if (p.size() < 240 || p.rfind(L"\\\\?\\", 0) == 0) return p;
    if (p.rfind(L"\\\\", 0) == 0) return L"\\\\?\\UNC\\" + p.substr(2);
    return L"\\\\?\\" + p;
}

inline std::wstring FormatUnixTime(time_t t) {
    if (t <= 0) return {};
    struct tm tmLocal{};
    if (localtime_s(&tmLocal, &t) != 0) return {};
    wchar_t buf[32]{};
    wcsftime(buf, 32, L"%Y-%m-%d %H:%M", &tmLocal);
    return buf;
}

inline std::wstring GetEntryPathW(struct archive_entry* entry) {
    const wchar_t* wp = archive_entry_pathname_w(entry);
    std::wstring p;
    if (wp && wp[0]) {
        p = wp;
    } else {
        const char* up = archive_entry_pathname_utf8(entry);
        if (!up) up = archive_entry_pathname(entry);
        if (up) p = Utf8ToWide(up);
    }
    for (auto& c : p) if (c == L'/') c = L'\\';
    while (!p.empty() && (p.front() == L'\\' || p.front() == L'.')) {
        if (p.rfind(L".\\", 0) == 0) p.erase(0, 2);
        else if (p.front() == L'\\') p.erase(0, 1);
        else break;
    }
    while (!p.empty() && p.back() == L'\\') p.pop_back();
    return p;
}

inline bool ValidateSafeEntry(struct archive_entry* entry, const std::wstring& normPath, std::wstring& errOut) {
    auto ft = archive_entry_filetype(entry);
    if (ft == AE_IFLNK) {
        errOut = L"Blocked symlink entry for security: " + normPath;
        return false;
    }
    if (normPath.find(L':') != std::wstring::npos) {
        errOut = L"Blocked unsafe drive path (Zip Slip): " + normPath;
        return false;
    }
    std::wstringstream ss(normPath);
    std::wstring seg;
    while (std::getline(ss, seg, L'\\')) {
        if (seg == L"..") {
            errOut = L"Blocked path traversal (Zip Slip): " + normPath;
            return false;
        }
    }
    return true;
}

inline uint64_t EstimateTotalBytes(const std::vector<std::wstring>& paths) {
    uint64_t total = 0;
    std::error_code ec;
    for (const auto& p : paths) {
        std::filesystem::path fp(p);
        if (std::filesystem::is_regular_file(fp, ec)) total += std::filesystem::file_size(fp, ec);
        else if (std::filesystem::is_directory(fp, ec)) {
            for (const auto& it : std::filesystem::recursive_directory_iterator(fp, std::filesystem::directory_options::skip_permission_denied, ec)) {
                if (it.is_regular_file(ec)) total += it.file_size(ec);
            }
        }
    }
    return total;
}

inline struct archive* OpenArchiveForRead(const std::wstring& archivePath, const std::wstring& password, std::wstring& errOut) {
    struct archive* a = archive_read_new();
    if (!a) { errOut = L"Failed to initialize libarchive reader."; return nullptr; }
    archive_read_support_filter_all(a);
    archive_read_support_format_all(a);
    if (!password.empty()) {
        std::string pw = WideToUtf8(password);
        archive_read_add_passphrase(a, pw.c_str());
    }
    std::wstring extPath = ToExtendedPath(archivePath);
    int r = archive_read_open_filename_w(a, extPath.c_str(), 65536);
    if (r != ARCHIVE_OK) {
        const char* es = archive_error_string(a);
        errOut = es ? Utf8ToWide(es) : L"Cannot open archive file.";
        archive_read_free(a);
        return nullptr;
    }
    return a;
}

inline bool ListArchive(const std::wstring& archivePath, const std::wstring& password,
                        std::vector<ArchiveEntry>& entriesOut, ArchiveSummary& summaryOut, std::wstring& errOut)
{
    entriesOut.clear();
    summaryOut = ArchiveSummary{};
    summaryOut.file_path = archivePath;
    std::error_code ec;
    summaryOut.physical_size = std::filesystem::file_size(archivePath, ec);

    struct archive* a = OpenArchiveForRead(archivePath, password, errOut);
    if (!a) return false;

    struct archive_entry* entry = nullptr;
    bool gotMeta = false;
    while (true) {
        int r = archive_read_next_header(a, &entry);
        if (r == ARCHIVE_EOF) break;
        if (r < ARCHIVE_WARN) {
            const char* es = archive_error_string(a);
            errOut = es ? Utf8ToWide(es) : L"Error reading archive header.";
            archive_read_free(a);
            return false;
        }
        if (!gotMeta) {
            const char* fn = archive_format_name(a);
            const char* fl = archive_filter_name(a, 0);
            summaryOut.archive_type = fn ? Utf8ToWide(fn) : L"Archive";
            summaryOut.method = (fl && strcmp(fl, "none") != 0) ? Utf8ToWide(fl) : summaryOut.archive_type;
            gotMeta = true;
        }

        std::wstring norm = GetEntryPathW(entry);
        if (!norm.empty()) {
            ArchiveEntry ae;
            ae.full_path = norm;
            auto slash = norm.rfind(L'\\');
            ae.name = (slash != std::wstring::npos) ? norm.substr(slash + 1) : norm;
            ae.is_dir = (archive_entry_filetype(entry) == AE_IFDIR);
            int64_t sz = archive_entry_size(entry);
            ae.size = (sz > 0) ? static_cast<uint64_t>(sz) : 0;
            ae.modified = FormatUnixTime(archive_entry_mtime(entry));
            if (ae.is_dir) summaryOut.folder_count++;
            else {
                summaryOut.file_count++;
                summaryOut.total_uncompressed += ae.size;
            }
            entriesOut.push_back(std::move(ae));
        }
        archive_read_data_skip(a);
    }

    archive_read_free(a);
    return true;
}

inline bool ExtractArchive(
    const std::wstring& archivePath,
    const std::wstring& destDir,
    const std::vector<std::wstring>& specificPaths,
    const std::wstring& password,
    TaskCtrl& ctrl,
    const std::function<void(const ProgressUpdate&)>& onProgress,
    std::wstring& errOut)
{
    // Pre-scan for total uncompressed bytes (accurate MB/s & ETA)
    uint64_t totalBytes = 0;
    {
        std::vector<ArchiveEntry> tmpEntries;
        ArchiveSummary sum;
        std::wstring tmpErr;
        if (ListArchive(archivePath, password, tmpEntries, sum, tmpErr)) {
            if (specificPaths.empty()) {
                totalBytes = sum.total_uncompressed;
            } else {
                for (const auto& e : tmpEntries) {
                    for (const auto& sp : specificPaths) {
                        if (_wcsicmp(e.full_path.c_str(), sp.c_str()) == 0) totalBytes += e.size;
                    }
                }
            }
        }
        if (totalBytes == 0) {
            std::error_code ec;
            totalBytes = std::filesystem::file_size(archivePath, ec);
        }
    }

    struct archive* a = OpenArchiveForRead(archivePath, password, errOut);
    if (!a) return false;

    std::error_code ec;
    std::filesystem::create_directories(ToExtendedPath(destDir), ec);

    auto startTime = std::chrono::steady_clock::now();
    auto lastEmit = startTime;
    uint64_t doneBytes = 0;
    std::vector<char> buf(65536);

    auto emitProgress = [&](const std::wstring& status, bool force = false) {
        auto now = std::chrono::steady_clock::now();
        if (!force && std::chrono::duration_cast<std::chrono::milliseconds>(now - lastEmit).count() < 60) return;
        lastEmit = now;
        ProgressUpdate u;
        u.status = status;
        u.percent = totalBytes > 0 ? (int)std::min<uint64_t>(100, (doneBytes * 100) / totalBytes) : 50;
        double secs = std::chrono::duration<double>(now - startTime).count();
        if (secs > 0.08 && doneBytes > 0) {
            u.speed_mbps = (doneBytes / (1024.0 * 1024.0)) / secs;
            if (u.percent > 0 && u.percent < 100 && totalBytes > doneBytes) {
                double remMB = (totalBytes - doneBytes) / (1024.0 * 1024.0);
                if (u.speed_mbps > 0.01) u.eta_secs = (int)(remMB / u.speed_mbps);
            }
        }
        if (onProgress) onProgress(u);
    };

    struct archive_entry* entry = nullptr;
    while (true) {
        if (!ctrl.WaitIfPaused()) {
            archive_read_free(a);
            errOut = L"Operation cancelled by user.";
            return false;
        }
        int r = archive_read_next_header(a, &entry);
        if (r == ARCHIVE_EOF) break;
        if (r < ARCHIVE_WARN) {
            const char* es = archive_error_string(a);
            errOut = es ? Utf8ToWide(es) : L"Error reading archive.";
            archive_read_free(a);
            return false;
        }

        std::wstring norm = GetEntryPathW(entry);
        if (norm.empty()) { archive_read_data_skip(a); continue; }

        if (!specificPaths.empty()) {
            bool match = false;
            for (const auto& sp : specificPaths) {
                if (_wcsicmp(norm.c_str(), sp.c_str()) == 0 ||
                    (norm.size() > sp.size() && _wcsnicmp(norm.c_str(), sp.c_str(), sp.size()) == 0 && norm[sp.size()] == L'\\'))
                {
                    match = true;
                    break;
                }
            }
            if (!match) { archive_read_data_skip(a); continue; }
        }

        if (!ValidateSafeEntry(entry, norm, errOut)) {
            archive_read_free(a);
            return false;
        }

        std::wstring outPath = destDir;
        if (!outPath.empty() && outPath.back() != L'\\') outPath += L'\\';
        outPath += norm;
        std::wstring extOut = ToExtendedPath(outPath);

        if (archive_entry_filetype(entry) == AE_IFDIR) {
            std::filesystem::create_directories(extOut, ec);
            continue;
        }

        emitProgress(norm);

        std::filesystem::path fp(extOut);
        if (fp.has_parent_path()) std::filesystem::create_directories(fp.parent_path(), ec);

        HANDLE hFile = CreateFileW(extOut.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
        if (hFile == INVALID_HANDLE_VALUE) {
            errOut = L"Cannot create output file: " + outPath;
            archive_read_free(a);
            return false;
        }

        la_ssize_t nread = 0;
        while ((nread = archive_read_data(a, buf.data(), buf.size())) > 0) {
            if (!ctrl.WaitIfPaused()) {
                CloseHandle(hFile);
                DeleteFileW(extOut.c_str());
                archive_read_free(a);
                errOut = L"Operation cancelled by user.";
                return false;
            }
            DWORD written = 0;
            if (!WriteFile(hFile, buf.data(), (DWORD)nread, &written, nullptr)) {
                CloseHandle(hFile);
                archive_read_free(a);
                errOut = L"Disk write error: " + outPath;
                return false;
            }
            doneBytes += (uint64_t)nread;
            emitProgress(norm);
        }

        // Preserve original file modified timestamp
        if (archive_entry_mtime_is_set(entry)) {
            time_t mt = archive_entry_mtime(entry);
            uint64_t ft64 = (static_cast<uint64_t>(mt) + 11644473600ULL) * 10000000ULL;
            FILETIME ft{ static_cast<DWORD>(ft64 & 0xFFFFFFFF), static_cast<DWORD>(ft64 >> 32) };
            SetFileTime(hFile, nullptr, nullptr, &ft);
        }
        CloseHandle(hFile);

        if (nread < 0) {
            const char* es = archive_error_string(a);
            errOut = es ? Utf8ToWide(es) : L"Decompression error (wrong password or corrupt archive).";
            archive_read_free(a);
            return false;
        }
    }

    archive_read_free(a);
    emitProgress(L"Done", true);
    return true;
}

inline bool TestArchive(
    const std::wstring& archivePath,
    const std::wstring& password,
    TaskCtrl& ctrl,
    const std::function<void(const ProgressUpdate&)>& onProgress,
    std::wstring& errOut)
{
    uint64_t totalBytes = 0;
    {
        std::vector<ArchiveEntry> tmpEntries;
        ArchiveSummary sum;
        std::wstring tmpErr;
        if (ListArchive(archivePath, password, tmpEntries, sum, tmpErr)) totalBytes = sum.total_uncompressed;
        if (totalBytes == 0) {
            std::error_code ec;
            totalBytes = std::filesystem::file_size(archivePath, ec);
        }
    }

    struct archive* a = OpenArchiveForRead(archivePath, password, errOut);
    if (!a) return false;

    auto startTime = std::chrono::steady_clock::now();
    auto lastEmit = startTime;
    uint64_t doneBytes = 0;
    std::vector<char> buf(65536);

    struct archive_entry* entry = nullptr;
    while (true) {
        if (!ctrl.WaitIfPaused()) { archive_read_free(a); errOut = L"Cancelled."; return false; }
        int r = archive_read_next_header(a, &entry);
        if (r == ARCHIVE_EOF) break;
        if (r < ARCHIVE_WARN) {
            const char* es = archive_error_string(a);
            errOut = es ? Utf8ToWide(es) : L"Corrupt archive header.";
            archive_read_free(a);
            return false;
        }
        std::wstring norm = GetEntryPathW(entry);
        if (archive_entry_filetype(entry) == AE_IFDIR) continue;

        la_ssize_t nread = 0;
        while ((nread = archive_read_data(a, buf.data(), buf.size())) > 0) {
            if (!ctrl.WaitIfPaused()) { archive_read_free(a); errOut = L"Cancelled."; return false; }
            doneBytes += (uint64_t)nread;
            auto now = std::chrono::steady_clock::now();
            if (std::chrono::duration_cast<std::chrono::milliseconds>(now - lastEmit).count() >= 60) {
                lastEmit = now;
                ProgressUpdate u;
                u.status = L"Testing " + norm;
                u.percent = totalBytes > 0 ? (int)std::min<uint64_t>(100, (doneBytes * 100) / totalBytes) : 50;
                double secs = std::chrono::duration<double>(now - startTime).count();
                if (secs > 0.08) u.speed_mbps = (doneBytes / (1024.0 * 1024.0)) / secs;
                if (onProgress) onProgress(u);
            }
        }
        if (nread < 0) {
            const char* es = archive_error_string(a);
            errOut = es ? Utf8ToWide(es) : L"Integrity check failed (corrupt data or wrong password).";
            archive_read_free(a);
            return false;
        }
    }
    archive_read_free(a);
    if (onProgress) onProgress({ 100, 0.0, 0, L"OK" });
    return true;
}

inline bool CompressArchive(
    const std::vector<std::wstring>& sources,
    const std::wstring& archivePath,
    const std::wstring& fmt,
    TaskCtrl& ctrl,
    const std::function<void(const ProgressUpdate&)>& onProgress,
    std::wstring& errOut)
{
    struct SourceItem {
        std::wstring disk_path;
        std::wstring arc_path;
        bool is_dir = false;
        uint64_t size = 0;
    };
    std::vector<SourceItem> items;
    uint64_t totalBytes = 0;
    std::error_code ec;

    for (const auto& s : sources) {
        std::filesystem::path root(s);
        std::wstring rootName = root.filename().wstring();
        if (std::filesystem::is_regular_file(root, ec)) {
            uint64_t sz = std::filesystem::file_size(root, ec);
            items.push_back({ root.wstring(), rootName, false, sz });
            totalBytes += sz;
        } else if (std::filesystem::is_directory(root, ec)) {
            items.push_back({ root.wstring(), rootName, true, 0 });
            for (const auto& it : std::filesystem::recursive_directory_iterator(root, std::filesystem::directory_options::skip_permission_denied, ec)) {
                std::wstring rel = std::filesystem::relative(it.path(), root.parent_path(), ec).wstring();
                for (auto& c : rel) if (c == L'\\') c = L'/';
                if (it.is_directory(ec)) {
                    items.push_back({ it.path().wstring(), rel, true, 0 });
                } else if (it.is_regular_file(ec)) {
                    uint64_t sz = it.file_size(ec);
                    items.push_back({ it.path().wstring(), rel, false, sz });
                    totalBytes += sz;
                }
            }
        }
    }

    struct archive* a = archive_write_new();
    if (!a) { errOut = L"Failed to initialize libarchive writer."; return false; }

    std::wstring fl = fmt;
    std::transform(fl.begin(), fl.end(), fl.begin(), ::towlower);
    if (fl == L"zip") {
        archive_write_set_format_zip(a);
    } else if (fl == L"tar.gz" || fl == L"tgz") {
        archive_write_set_format_pax_restricted(a);
        archive_write_add_filter_gzip(a);
    } else if (fl == L"tar.xz" || fl == L"txz") {
        archive_write_set_format_pax_restricted(a);
        archive_write_add_filter_xz(a);
    } else if (fl == L"tar.zst" || fl == L"tzst") {
        archive_write_set_format_pax_restricted(a);
        archive_write_add_filter_zstd(a);
    } else {
        archive_write_set_format_7zip(a);
        archive_write_set_options(a, "compression=lzma2");
    }

    std::wstring extArc = ToExtendedPath(archivePath);
    if (archive_write_open_filename_w(a, extArc.c_str()) != ARCHIVE_OK) {
        const char* es = archive_error_string(a);
        errOut = es ? Utf8ToWide(es) : L"Cannot create archive file.";
        archive_write_free(a);
        return false;
    }

    auto startTime = std::chrono::steady_clock::now();
    auto lastEmit = startTime;
    uint64_t doneBytes = 0;
    std::vector<char> buf(65536);

    auto emitProgress = [&](const std::wstring& status, bool force = false) {
        auto now = std::chrono::steady_clock::now();
        if (!force && std::chrono::duration_cast<std::chrono::milliseconds>(now - lastEmit).count() < 60) return;
        lastEmit = now;
        ProgressUpdate u;
        u.status = status;
        u.percent = totalBytes > 0 ? (int)std::min<uint64_t>(100, (doneBytes * 100) / totalBytes) : 50;
        double secs = std::chrono::duration<double>(now - startTime).count();
        if (secs > 0.08 && doneBytes > 0) {
            u.speed_mbps = (doneBytes / (1024.0 * 1024.0)) / secs;
            if (u.percent > 0 && u.percent < 100 && totalBytes > doneBytes) {
                double remMB = (totalBytes - doneBytes) / (1024.0 * 1024.0);
                if (u.speed_mbps > 0.01) u.eta_secs = (int)(remMB / u.speed_mbps);
            }
        }
        if (onProgress) onProgress(u);
    };

    for (const auto& item : items) {
        if (!ctrl.WaitIfPaused()) {
            archive_write_close(a);
            archive_write_free(a);
            DeleteFileW(extArc.c_str());
            errOut = L"Operation cancelled by user.";
            return false;
        }

        struct archive_entry* entry = archive_entry_new();
        std::string utf8Name = WideToUtf8(item.arc_path);
        archive_entry_set_pathname_utf8(entry, utf8Name.c_str());
        archive_entry_set_filetype(entry, item.is_dir ? AE_IFDIR : AE_IFREG);
        archive_entry_set_perm(entry, item.is_dir ? 0755 : 0644);
        archive_entry_set_size(entry, item.is_dir ? 0 : static_cast<la_int64_t>(item.size));

        WIN32_FILE_ATTRIBUTE_DATA fad{};
        if (GetFileAttributesExW(ToExtendedPath(item.disk_path).c_str(), GetFileExInfoStandard, &fad)) {
            uint64_t ft = (static_cast<uint64_t>(fad.ftLastWriteTime.dwHighDateTime) << 32) | fad.ftLastWriteTime.dwLowDateTime;
            if (ft > 116444736000000000ULL) {
                time_t mt = static_cast<time_t>((ft - 116444736000000000ULL) / 10000000ULL);
                archive_entry_set_mtime(entry, mt, 0);
            }
        }

        if (archive_write_header(a, entry) < ARCHIVE_WARN) {
            const char* es = archive_error_string(a);
            errOut = es ? Utf8ToWide(es) : L"Error writing archive header.";
            archive_entry_free(entry);
            archive_write_close(a);
            archive_write_free(a);
            return false;
        }
        archive_entry_free(entry);

        if (!item.is_dir) {
            emitProgress(item.arc_path);
            HANDLE hFile = CreateFileW(ToExtendedPath(item.disk_path).c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE,
                nullptr, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr);
            if (hFile != INVALID_HANDLE_VALUE) {
                DWORD nread = 0;
                while (ReadFile(hFile, buf.data(), (DWORD)buf.size(), &nread, nullptr) && nread > 0) {
                    if (!ctrl.WaitIfPaused()) {
                        CloseHandle(hFile);
                        archive_write_close(a);
                        archive_write_free(a);
                        DeleteFileW(extArc.c_str());
                        errOut = L"Operation cancelled by user.";
                        return false;
                    }
                    if (archive_write_data(a, buf.data(), nread) < 0) {
                        const char* es = archive_error_string(a);
                        errOut = es ? Utf8ToWide(es) : L"Error compressing data.";
                        CloseHandle(hFile);
                        archive_write_close(a);
                        archive_write_free(a);
                        return false;
                    }
                    doneBytes += nread;
                    emitProgress(item.arc_path);
                }
                CloseHandle(hFile);
            }
        }
    }

    int cr = archive_write_close(a);
    if (cr != ARCHIVE_OK) {
        const char* es = archive_error_string(a);
        errOut = es ? Utf8ToWide(es) : L"Error finalizing archive.";
        archive_write_free(a);
        return false;
    }
    archive_write_free(a);
    emitProgress(L"Done", true);
    return true;
}

inline bool DeleteFromArchive(
    const std::wstring& archivePath,
    const std::vector<std::wstring>& toDelete,
    const std::wstring& password,
    TaskCtrl& ctrl,
    const std::function<void(const ProgressUpdate&)>& onProgress,
    std::wstring& errOut)
{
    std::wstring tmpPath = archivePath + L".winz_tmp";
    struct archive* in = OpenArchiveForRead(archivePath, password, errOut);
    if (!in) return false;

    struct archive* out = archive_write_new();
    std::wstring ext = std::filesystem::path(archivePath).extension().wstring();
    std::transform(ext.begin(), ext.end(), ext.begin(), ::towlower);
    if (ext == L".zip") archive_write_set_format_zip(out);
    else if (ext == L".gz" || ext == L".tgz") { archive_write_set_format_pax_restricted(out); archive_write_add_filter_gzip(out); }
    else if (ext == L".xz" || ext == L".txz") { archive_write_set_format_pax_restricted(out); archive_write_add_filter_xz(out); }
    else if (ext == L".zst" || ext == L".tzst") { archive_write_set_format_pax_restricted(out); archive_write_add_filter_zstd(out); }
    else { archive_write_set_format_7zip(out); archive_write_set_options(out, "compression=lzma2"); }

    if (archive_write_open_filename_w(out, ToExtendedPath(tmpPath).c_str()) != ARCHIVE_OK) {
        errOut = L"Cannot create temporary archive.";
        archive_write_free(out);
        archive_read_free(in);
        return false;
    }

    std::vector<char> buf(65536);
    struct archive_entry* entry = nullptr;
    while (true) {
        if (!ctrl.WaitIfPaused()) {
            archive_write_close(out); archive_write_free(out); archive_read_free(in);
            DeleteFileW(ToExtendedPath(tmpPath).c_str());
            errOut = L"Cancelled.";
            return false;
        }
        int r = archive_read_next_header(in, &entry);
        if (r == ARCHIVE_EOF) break;
        if (r < ARCHIVE_WARN) break;

        std::wstring norm = GetEntryPathW(entry);
        bool skip = false;
        for (const auto& d : toDelete) {
            if (_wcsicmp(norm.c_str(), d.c_str()) == 0 ||
                (norm.size() > d.size() && _wcsnicmp(norm.c_str(), d.c_str(), d.size()) == 0 && norm[d.size()] == L'\\'))
            {
                skip = true;
                break;
            }
        }
        if (skip) { archive_read_data_skip(in); continue; }

        if (onProgress) onProgress({ 50, 0.0, -1, norm });
        archive_write_header(out, entry);
        la_ssize_t nread = 0;
        while ((nread = archive_read_data(in, buf.data(), buf.size())) > 0) {
            archive_write_data(out, buf.data(), (size_t)nread);
        }
    }

    archive_write_close(out);
    archive_write_free(out);
    archive_read_free(in);

    if (!MoveFileExW(ToExtendedPath(tmpPath).c_str(), ToExtendedPath(archivePath).c_str(), MOVEFILE_REPLACE_EXISTING)) {
        DeleteFileW(ToExtendedPath(tmpPath).c_str());
        errOut = L"Could not update archive file.";
        return false;
    }
    if (onProgress) onProgress({ 100, 0.0, 0, L"Done" });
    return true;
}

} // namespace winz
