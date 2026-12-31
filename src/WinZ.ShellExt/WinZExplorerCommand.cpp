// WinZ Native Windows 11 IExplorerCommand Shell Extension (C++20 / WRL)
// Provides a compact, 0ms-latency "WinZ >" cascading menu directly on the Windows 11 modern context menu.
#include <windows.h>
#include <shobjidl_core.h>
#include <shlwapi.h>
#include <wrl/implements.h>
#include <wrl/module.h>
#include <string>
#include <vector>

#pragma comment(lib, "shlwapi.lib")

using namespace Microsoft::WRL;

static std::wstring GetModuleDirectory()
{
    wchar_t buf[MAX_PATH]{};
    HMODULE hm = nullptr;
    GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
        reinterpret_cast<LPCWSTR>(&GetModuleDirectory), &hm);
    GetModuleFileNameW(hm, buf, MAX_PATH);
    PathRemoveFileSpecW(buf);
    return buf;
}

class WinZSubCommand final : public RuntimeClass<RuntimeClassFlags<ClassicCom>, IExplorerCommand>
{
    std::wstring m_title, m_verbArg, m_exePath, m_iconPath;
public:
    WinZSubCommand(std::wstring title, std::wstring verbArg, std::wstring exePath, std::wstring iconPath)
        : m_title(std::move(title)), m_verbArg(std::move(verbArg)), m_exePath(std::move(exePath)), m_iconPath(std::move(iconPath)) {}

    IFACEMETHODIMP GetTitle(IShellItemArray*, PWSTR* name) override { return SHStrDupW(m_title.c_str(), name); }
    IFACEMETHODIMP GetIcon(IShellItemArray*, PWSTR* icon) override { return SHStrDupW(m_iconPath.c_str(), icon); }
    IFACEMETHODIMP GetToolTip(IShellItemArray*, PWSTR* tip) override { *tip = nullptr; return E_NOTIMPL; }
    IFACEMETHODIMP GetCanonicalName(GUID* guid) override { *guid = GUID_NULL; return S_OK; }
    IFACEMETHODIMP GetState(IShellItemArray*, BOOL, EXPCMDSTATE* state) override { *state = ECS_ENABLED; return S_OK; }
    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* flags) override { *flags = ECF_DEFAULT; return S_OK; }
    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** enumCmd) override { *enumCmd = nullptr; return E_NOTIMPL; }

    IFACEMETHODIMP Invoke(IShellItemArray* items, IBindCtx*) override
    {
        if (!items) return E_INVALIDARG;
        DWORD count = 0;
        items->GetCount(&count);
        if (count == 0) return S_OK;

        std::wstring cmdLine = L"\"" + m_exePath + L"\" " + m_verbArg;
        for (DWORD i = 0; i < count; ++i)
        {
            ComPtr<IShellItem> item;
            PWSTR path = nullptr;
            if (SUCCEEDED(items->GetItemAt(i, &item)) && SUCCEEDED(item->GetDisplayName(SIGDN_FILESYSPATH, &path)))
            {
                cmdLine += L" \"" + std::wstring(path) + L"\"";
                CoTaskMemFree(path);
            }
        }

        STARTUPINFOW si{ sizeof(si) };
        PROCESS_INFORMATION pi{};
        if (CreateProcessW(nullptr, cmdLine.data(), nullptr, nullptr, FALSE, 0, nullptr, nullptr, &si, &pi))
        {
            CloseHandle(pi.hThread);
            CloseHandle(pi.hProcess);
        }
        return S_OK;
    }
};

class WinZCommandEnumerator final : public RuntimeClass<RuntimeClassFlags<ClassicCom>, IEnumExplorerCommand>
{
    std::vector<ComPtr<IExplorerCommand>> m_commands;
    size_t m_index = 0;
public:
    explicit WinZCommandEnumerator(std::vector<ComPtr<IExplorerCommand>> cmds) : m_commands(std::move(cmds)) {}

    IFACEMETHODIMP Next(ULONG celt, IExplorerCommand** pUelt, ULONG* pceltFetched) override
    {
        ULONG fetched = 0;
        while (fetched < celt && m_index < m_commands.size())
        {
            m_commands[m_index].CopyTo(&pUelt[fetched]);
            ++m_index;
            ++fetched;
        }
        if (pceltFetched) *pceltFetched = fetched;
        return fetched == celt ? S_OK : S_FALSE;
    }
    IFACEMETHODIMP Skip(ULONG celt) override { m_index = min(m_index + celt, m_commands.size()); return S_OK; }
    IFACEMETHODIMP Reset() override { m_index = 0; return S_OK; }
    IFACEMETHODIMP Clone(IEnumExplorerCommand**) override { return E_NOTIMPL; }
};

class __declspec(uuid("7B9F2A10-4D6E-4A90-9C81-51E2A7F80101"))
WinZRootCommand final : public RuntimeClass<RuntimeClassFlags<ClassicCom>, IExplorerCommand>
{
public:
    IFACEMETHODIMP GetTitle(IShellItemArray*, PWSTR* name) override { return SHStrDupW(L"WinZ", name); }
    IFACEMETHODIMP GetIcon(IShellItemArray*, PWSTR* icon) override
    {
        std::wstring ico = GetModuleDirectory() + L"\\Icons\\WinZ.ico,0";
        return SHStrDupW(ico.c_str(), icon);
    }
    IFACEMETHODIMP GetToolTip(IShellItemArray*, PWSTR* tip) override { *tip = nullptr; return E_NOTIMPL; }
    IFACEMETHODIMP GetCanonicalName(GUID* guid) override { *guid = __uuidof(WinZRootCommand); return S_OK; }
    IFACEMETHODIMP GetState(IShellItemArray*, BOOL, EXPCMDSTATE* state) override { *state = ECS_ENABLED; return S_OK; }
    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* flags) override { *flags = ECF_HASSUBCOMMANDS; return S_OK; }
    IFACEMETHODIMP Invoke(IShellItemArray*, IBindCtx*) override { return S_OK; }

    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** enumCmd) override
    {
        std::wstring dir = GetModuleDirectory();
        std::wstring exe = dir + L"\\WinZ.exe";
        std::wstring ico = dir + L"\\Icons\\WinZ.ico,0";

        std::vector<ComPtr<IExplorerCommand>> cmds;
        cmds.push_back(Make<WinZSubCommand>(L"Giải nén tại đây", L"--extract-here", exe, ico));
        cmds.push_back(Make<WinZSubCommand>(L"Giải nén vào thư mục riêng", L"--extract-folder", exe, ico));
        cmds.push_back(Make<WinZSubCommand>(L"Giải nén đến thư mục...", L"--extract", exe, ico));
        cmds.push_back(Make<WinZSubCommand>(L"Nén nhanh thành .7z", L"--quick-7z", exe, ico));
        cmds.push_back(Make<WinZSubCommand>(L"Nén nhanh thành .zip", L"--quick-zip", exe, ico));
        cmds.push_back(Make<WinZSubCommand>(L"Thêm vào tệp nén...", L"--add", exe, ico));

        auto enumerator = Make<WinZCommandEnumerator>(std::move(cmds));
        return enumerator.CopyTo(enumCmd);
    }
};

CoCreatableClass(WinZRootCommand);
