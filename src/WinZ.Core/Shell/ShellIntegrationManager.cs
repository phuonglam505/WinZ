using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using WinZ.Core.Localization;
using WinZ.Core.Settings;

namespace WinZ.Core.Shell;

public static class ShellIntegrationManager
{
    private const string ProgIdPrefix = "WinZ.Archive.";
    private const string AppName = "WinZ";
    private const string Win11ClassicMenuClsid = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";

    private static readonly string[] BuiltInArchiveProgIds =
    [
        "CompressedFolder",
        "ArchiveFolder",
        "Windows.IsoFile"
    ];

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

    private const uint SHCNE_ASSOCCHANGED = 0x08000000;
    private const uint SHCNF_IDLIST = 0x0000;

    public static string GetProgId(string extension) => ProgIdPrefix + extension.TrimStart('.').ToLowerInvariant();

    public static bool IsExtensionAssociated(string extension)
    {
        string ext = extension.StartsWith('.') ? extension.ToLowerInvariant() : "." + extension.ToLowerInvariant();
        using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ext}");
        return string.Equals(key?.GetValue("") as string, GetProgId(ext), StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsWin11ClassicMenuActive()
    {
        using var key = Registry.CurrentUser.OpenSubKey($@"{Win11ClassicMenuClsid}\InprocServer32");
        return key != null;
    }

    public static void SetWin11ClassicMenu(bool enableClassicOnWin11)
    {
        if (enableClassicOnWin11)
        {
            using var key = Registry.CurrentUser.CreateSubKey($@"{Win11ClassicMenuClsid}\InprocServer32");
            key.SetValue("", "");
        }
        else
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(Win11ClassicMenuClsid, false); } catch { }
        }
    }

    public static void RestartExplorer()
    {
        try
        {
            foreach (var proc in Process.GetProcessesByName("explorer"))
            {
                try { proc.Kill(); proc.WaitForExit(3000); } catch { }
            }
            Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
        }
        catch { }
    }

    public static int RegisterAssociations(
        IEnumerable<string> extensions,
        bool registerContextMenu = true,
        ContextMenuStyle menuStyle = ContextMenuStyle.Cascading,
        bool? enableWin11ClassicMenu = null,
        string? customExePath = null,
        string? customIconsDir = null)
    {
        string exePath = customExePath ?? Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "WinZ.exe");
        string iconsDir = customIconsDir ?? FormatCatalog.GetIconsDirectory();
        string appIcon = Path.Combine(iconsDir, "WinZ.ico");
        if (!File.Exists(appIcon)) appIcon = exePath;

        var selectedSet = new HashSet<string>(
            extensions.Select(e => e.StartsWith('.') ? e.ToLowerInvariant() : "." + e.ToLowerInvariant()),
            StringComparer.OrdinalIgnoreCase);

        int count = 0;

        using (var capKey = Registry.CurrentUser.CreateSubKey(@"Software\WinZ\Capabilities"))
        {
            capKey.SetValue("ApplicationName", "WinZ");
            capKey.SetValue("ApplicationDescription", "WinZ - Trình nén và giải nén lõi 7-Zip.");
        }
        using (var regApps = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications"))
        {
            regApps.SetValue(AppName, @"Software\WinZ\Capabilities");
        }

        using (var appKey = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Applications\WinZ.exe"))
        {
            appKey.SetValue("FriendlyAppName", "WinZ");
            using var defIcon = appKey.CreateSubKey("DefaultIcon");
            defIcon.SetValue("", $"\"{appIcon}\",0");
            using var cmd = appKey.CreateSubKey(@"shell\open\command");
            cmd.SetValue("", $"\"{exePath}\" \"%1\"");
        }

        foreach (var fmt in FormatCatalog.All)
        {
            string ext = fmt.Extension.ToLowerInvariant();
            string progId = GetProgId(ext);

            if (selectedSet.Contains(ext))
            {
                string iconPath = Path.Combine(iconsDir, fmt.IconFileName);
                if (!File.Exists(iconPath)) iconPath = appIcon;

                try { Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{progId}\shell", false); } catch { }

                using (var progKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{progId}"))
                {
                    progKey.SetValue("", fmt.Description);
                    using (var iconKey = progKey.CreateSubKey("DefaultIcon"))
                        iconKey.SetValue("", $"\"{iconPath}\",0");
                    using (var openCmd = progKey.CreateSubKey(@"shell\open\command"))
                        openCmd.SetValue("", $"\"{exePath}\" \"%1\"");
                }

                using (var extKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ext}"))
                {
                    extKey.SetValue("", progId);
                    using var owp = extKey.CreateSubKey("OpenWithProgids");
                    owp.SetValue(progId, "");
                }

                using (var faKey = Registry.CurrentUser.CreateSubKey(@"Software\WinZ\Capabilities\FileAssociations"))
                    faKey.SetValue(ext, progId);

                count++;
            }
            else
            {
                UnregisterSingleExtension(ext, progId);
            }
        }

        UnregisterExplorerContextMenu();
        if (registerContextMenu)
        {
            RegisterExplorerContextMenu(exePath, appIcon, menuStyle);
        }

        if (enableWin11ClassicMenu.HasValue)
            SetWin11ClassicMenu(enableWin11ClassicMenu.Value);

        RefreshShellIcons();
        return count;
    }

    public static void UnregisterAll()
    {
        foreach (var fmt in FormatCatalog.All)
            UnregisterSingleExtension(fmt.Extension.ToLowerInvariant(), GetProgId(fmt.Extension));

        UnregisterExplorerContextMenu();
        try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\Applications\WinZ.exe", false); } catch { }
        try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\WinZ", false); } catch { }
        try
        {
            using var regApps = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications", writable: true);
            regApps?.DeleteValue(AppName, false);
        }
        catch { }

        RefreshShellIcons();
    }

    private static void WriteArchiveCascadingMenu(RegistryKey parentKey, string exePath, string appIcon)
    {
        using var root = parentKey.CreateSubKey(@"shell\WinZ_ExtractMenu");
        root.SetValue("MUIVerb", LocalizationService.T("CtxExtractGroup"));
        root.SetValue("Icon", $"\"{appIcon}\",0");
        root.SetValue("SubCommands", "");

        AddSubCommand(root, "01_ExtractHere", LocalizationService.T("CtxExtractHere"), appIcon, $"\"{exePath}\" --extract-here \"%1\"");
        AddSubCommand(root, "02_ExtractFolder", LocalizationService.T("CtxExtractFolder"), appIcon, $"\"{exePath}\" --extract-folder \"%1\"");
        AddSubCommand(root, "03_ExtractFiles", LocalizationService.T("CtxExtract"), appIcon, $"\"{exePath}\" --extract \"%1\"");
        AddSubCommand(root, "04_Open", LocalizationService.T("CtxOpen"), appIcon, $"\"{exePath}\" \"%1\"");
    }

    private static void WriteArchiveFlatMenu(RegistryKey parentKey, string exePath, string appIcon)
    {
        AddDirectVerb(parentKey, @"shell\WinZ_ExtractHere", LocalizationService.T("CtxExtractHere"), appIcon, $"\"{exePath}\" --extract-here \"%1\"");
        AddDirectVerb(parentKey, @"shell\WinZ_ExtractFolder", LocalizationService.T("CtxExtractFolder"), appIcon, $"\"{exePath}\" --extract-folder \"%1\"");
        AddDirectVerb(parentKey, @"shell\WinZ_ExtractFiles", LocalizationService.T("CtxExtract"), appIcon, $"\"{exePath}\" --extract \"%1\"");
    }

    private static void RegisterExplorerContextMenu(string exePath, string appIcon, ContextMenuStyle style)
    {
        // 1. Unified single "WinZ >" menu on ALL files (*\shell) containing BOTH Extract + Compress commands!
        //    - Works 100% on all 65+ archive & disk image formats (.zip, .rar, .7z, .iso, .img, .vhd, .vmdk, .exe, .msi, .001, .z01...)
        //      regardless of Windows UserChoice ownership.
        //    - Zero lag (0ms, no AppliesTo property scanning on huge ISOs/archives).
        //    - Zero duplicate menus (single unified WinZ menu).
        if (style == ContextMenuStyle.Cascading)
        {
            using (var fileRoot = Registry.CurrentUser.CreateSubKey(@"Software\Classes\*\shell\WinZ_Menu"))
            {
                fileRoot.SetValue("MUIVerb", "WinZ");
                fileRoot.SetValue("Icon", $"\"{appIcon}\",0");
                fileRoot.SetValue("SubCommands", "");

                // Nhóm Giải nén & Mở
                AddSubCommand(fileRoot, "01_Open", LocalizationService.T("CtxOpen"), appIcon, $"\"{exePath}\" \"%1\"");
                AddSubCommand(fileRoot, "02_ExtractHere", LocalizationService.T("CtxExtractHere"), appIcon, $"\"{exePath}\" --extract-here \"%1\"");
                AddSubCommand(fileRoot, "03_ExtractFolder", LocalizationService.T("CtxExtractFolder"), appIcon, $"\"{exePath}\" --extract-folder \"%1\"");
                AddSubCommand(fileRoot, "04_ExtractFiles", LocalizationService.T("CtxExtract"), appIcon, $"\"{exePath}\" --extract \"%1\"");
                AddSubCommand(fileRoot, "05_Test", LocalizationService.T("TbTest"), appIcon, $"\"{exePath}\" --test \"%1\"");

                // Nhóm Nén (có vạch ngăn cách phía trên: ECF_SEPARATORBEFORE = 0x20)
                AddSubCommand(fileRoot, "06_AddArchive", LocalizationService.T("CtxAdd"), appIcon, $"\"{exePath}\" --add \"%1\"", separatorBefore: true);
                AddSubCommand(fileRoot, "07_Quick7z", LocalizationService.T("CtxQuick7z"), appIcon, $"\"{exePath}\" --quick-7z \"%1\"");
                AddSubCommand(fileRoot, "08_QuickZip", LocalizationService.T("CtxQuickZip"), appIcon, $"\"{exePath}\" --quick-zip \"%1\"");
            }

            // 2. Folder context menu (Directory\shell) — Compress actions
            using (var dirRoot = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Directory\shell\WinZ_Menu"))
            {
                dirRoot.SetValue("MUIVerb", "WinZ");
                dirRoot.SetValue("Icon", $"\"{appIcon}\",0");
                dirRoot.SetValue("SubCommands", "");

                AddSubCommand(dirRoot, "01_AddArchive", LocalizationService.T("CtxAdd"), appIcon, $"\"{exePath}\" --add \"%1\"");
                AddSubCommand(dirRoot, "02_Quick7z", LocalizationService.T("CtxQuick7z"), appIcon, $"\"{exePath}\" --quick-7z \"%1\"");
                AddSubCommand(dirRoot, "03_QuickZip", LocalizationService.T("CtxQuickZip"), appIcon, $"\"{exePath}\" --quick-zip \"%1\"");
            }
        }
        else
        {
            using (var fileBase = Registry.CurrentUser.CreateSubKey(@"Software\Classes\*\shell"))
            {
                AddDirectVerb(fileBase, "WinZ_ExtractHere", "WinZ: " + LocalizationService.T("CtxExtractHere"), appIcon, $"\"{exePath}\" --extract-here \"%1\"");
                AddDirectVerb(fileBase, "WinZ_ExtractFolder", "WinZ: " + LocalizationService.T("CtxExtractFolder"), appIcon, $"\"{exePath}\" --extract-folder \"%1\"");
                AddDirectVerb(fileBase, "WinZ_ExtractFiles", "WinZ: " + LocalizationService.T("CtxExtract"), appIcon, $"\"{exePath}\" --extract \"%1\"");
                AddDirectVerb(fileBase, "WinZ_AddArchive", "WinZ: " + LocalizationService.T("CtxAdd"), appIcon, $"\"{exePath}\" --add \"%1\"");
                AddDirectVerb(fileBase, "WinZ_Quick7z", "WinZ: " + LocalizationService.T("CtxQuick7z"), appIcon, $"\"{exePath}\" --quick-7z \"%1\"");
                AddDirectVerb(fileBase, "WinZ_QuickZip", "WinZ: " + LocalizationService.T("CtxQuickZip"), appIcon, $"\"{exePath}\" --quick-zip \"%1\"");
            }

            using (var dirBase = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Directory\shell"))
            {
                AddDirectVerb(dirBase, "WinZ_AddArchive", "WinZ: " + LocalizationService.T("CtxAdd"), appIcon, $"\"{exePath}\" --add \"%1\"");
                AddDirectVerb(dirBase, "WinZ_Quick7z", "WinZ: " + LocalizationService.T("CtxQuick7z"), appIcon, $"\"{exePath}\" --quick-7z \"%1\"");
                AddDirectVerb(dirBase, "WinZ_QuickZip", "WinZ: " + LocalizationService.T("CtxQuickZip"), appIcon, $"\"{exePath}\" --quick-zip \"%1\"");
            }
        }
    }

    private static void AddSubCommand(RegistryKey menuRoot, string keyName, string label, string iconPath, string command, bool separatorBefore = false)
    {
        using var sub = menuRoot.CreateSubKey($@"shell\{keyName}");
        sub.SetValue("MUIVerb", label);
        sub.SetValue("Icon", $"\"{iconPath}\",0");
        if (separatorBefore) sub.SetValue("CommandFlags", 0x20, RegistryValueKind.DWord);
        using var cmd = sub.CreateSubKey("command");
        cmd.SetValue("", command);
    }

    private static void AddDirectVerb(RegistryKey parent, string subKey, string label, string iconPath, string command)
    {
        using var verb = parent.CreateSubKey(subKey);
        verb.SetValue("", label);
        verb.SetValue("Icon", $"\"{iconPath}\",0");
        using var cmd = verb.CreateSubKey("command");
        cmd.SetValue("", command);
    }

    private static void UnregisterExplorerContextMenu()
    {
        string[] targets = [@"Software\Classes\*\shell", @"Software\Classes\Directory\shell"];
        string[] verbs = ["WinZ_Menu", "WinZ_AddArchive", "WinZ_Quick7z", "WinZ_QuickZip", "WinZ_ExtractMenu", "WinZ_ExtractHere", "WinZ_ExtractFolder", "WinZ_ExtractFiles"];
        foreach (string target in targets)
            foreach (string verb in verbs)
                try { Registry.CurrentUser.DeleteSubKeyTree($@"{target}\{verb}", false); } catch { }

        string[] extractVerbs = ["WinZ_ExtractMenu", "WinZ_ExtractHere", "WinZ_ExtractFolder", "WinZ_ExtractFiles"];
        foreach (string builtInProgId in BuiltInArchiveProgIds)
            foreach (string verb in extractVerbs)
                try { Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{builtInProgId}\shell\{verb}", false); } catch { }
    }

    private static void UnregisterSingleExtension(string ext, string progId)
    {
        try
        {
            using var extKey = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ext}", writable: true);
            if (extKey != null)
            {
                if (string.Equals(extKey.GetValue("") as string, progId, StringComparison.OrdinalIgnoreCase))
                    extKey.DeleteValue("", false);
                using var owp = extKey.OpenSubKey("OpenWithProgids", writable: true);
                owp?.DeleteValue(progId, false);
            }
        }
        catch { }

        try { Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{progId}", false); } catch { }
        try
        {
            using var faKey = Registry.CurrentUser.OpenSubKey(@"Software\WinZ\Capabilities\FileAssociations", writable: true);
            faKey?.DeleteValue(ext, false);
        }
        catch { }
    }

    public static void RefreshShellIcons() => SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
}
