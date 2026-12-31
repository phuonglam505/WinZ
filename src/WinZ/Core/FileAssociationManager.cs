using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace WinZ.Core;

public static class FileAssociationManager
{
    private const string ProgIdPrefix = "WinZ.Archive.";
    private const string AppName = "WinZ";
    private const string Win11ClassicMenuClsid = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

    private const uint SHCNE_ASSOCCHANGED = 0x08000000;
    private const uint SHCNF_IDLIST = 0x0000;

    public static string GetProgId(string extension)
    {
        string clean = extension.TrimStart('.').ToLowerInvariant();
        return ProgIdPrefix + clean;
    }

    public static bool IsExtensionAssociated(string extension)
    {
        string ext = extension.StartsWith('.') ? extension.ToLowerInvariant() : "." + extension.ToLowerInvariant();
        string expectedProgId = GetProgId(ext);

        using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ext}");
        string? current = key?.GetValue("") as string;
        return string.Equals(current, expectedProgId, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsClassicContextMenuEnabled()
    {
        using var k1 = Registry.CurrentUser.OpenSubKey(@"Software\Classes\*\shell\WinZ_Menu");
        using var k2 = Registry.CurrentUser.OpenSubKey(@"Software\Classes\*\shell\WinZ_AddArchive");
        return k1 != null || k2 != null;
    }

    public static bool IsCascadingContextMenu()
    {
        using var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\*\shell\WinZ_Menu");
        return k != null;
    }

    public static bool IsWin11ClassicMenuActive()
    {
        using var key = Registry.CurrentUser.OpenSubKey($@"{Win11ClassicMenuClsid}\InprocServer32");
        return key != null;
    }

    /// <summary>
    /// On Windows 11, toggling HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32
    /// switches between Windows 11's default modern right-click menu and the full classic menu
    /// where WinZ appears immediately on first right-click.
    /// </summary>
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

        // Register application capabilities (official Windows Default Apps integration)
        using (var capKey = Registry.CurrentUser.CreateSubKey(@"Software\WinZ\Capabilities"))
        {
            capKey.SetValue("ApplicationName", "WinZ Archiver");
            capKey.SetValue("ApplicationDescription", "WinZ Archiver - Open-source 7-Zip engine with WinRAR-style interface.");
        }
        using (var regApps = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications"))
        {
            regApps.SetValue(AppName, @"Software\WinZ\Capabilities");
        }

        // Register Applications\WinZ.exe
        using (var appKey = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Applications\WinZ.exe"))
        {
            appKey.SetValue("FriendlyAppName", "WinZ Archiver");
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

                // Clean old shell entries on ProgID before writing
                try { Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{progId}\shell", false); } catch { }

                using (var progKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{progId}"))
                {
                    progKey.SetValue("", fmt.Description);

                    using (var iconKey = progKey.CreateSubKey("DefaultIcon"))
                    {
                        iconKey.SetValue("", $"\"{iconPath}\",0");
                    }

                    using (var openCmd = progKey.CreateSubKey(@"shell\open\command"))
                    {
                        openCmd.SetValue("", $"\"{exePath}\" \"%1\"");
                    }

                    if (registerContextMenu)
                    {
                        if (menuStyle == ContextMenuStyle.Cascading)
                            WriteArchiveCascadingMenu(progKey, exePath, appIcon);
                        else
                            WriteArchiveFlatMenu(progKey, exePath, appIcon);
                    }
                }

                // Clean any old SystemFileAssociations keys to avoid duplicates & slowness
                UnregisterSystemFileAssociationMenu(ext);

                using (var extKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ext}"))
                {
                    extKey.SetValue("", progId);
                    using var owp = extKey.CreateSubKey("OpenWithProgids");
                    owp.SetValue(progId, "");
                }

                using (var faKey = Registry.CurrentUser.CreateSubKey(@"Software\WinZ\Capabilities\FileAssociations"))
                {
                    faKey.SetValue(ext, progId);
                }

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
        {
            SetWin11ClassicMenu(enableWin11ClassicMenu.Value);
        }

        RefreshShellIcons();
        return count;
    }

    public static void UnregisterAll()
    {
        foreach (var fmt in FormatCatalog.All)
        {
            string ext = fmt.Extension.ToLowerInvariant();
            UnregisterSingleExtension(ext, GetProgId(ext));
        }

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

    // Built-in Windows ProgIDs that frequently own .zip / .7z / .rar / .iso via UserChoice.
    // Registering directly on these ProgIDs is instant (0ms, no AQS AppliesTo property query on large files/ISOs!)
    // and never duplicates WinZ.Archive.<ext> because Explorer only queries the single active ProgID.
    private static readonly string[] BuiltInArchiveProgIds =
    [
        "CompressedFolder",
        "ArchiveFolder",
        "Windows.IsoFile"
    ];

    private static void WriteArchiveCascadingMenu(RegistryKey parentKey, string exePath, string appIcon)
    {
        using var root = parentKey.CreateSubKey(@"shell\WinZ_ExtractMenu");
        root.SetValue("MUIVerb", LocalizationManager.T("CtxExtractGroup"));
        root.SetValue("Icon", $"\"{appIcon}\",0");
        root.SetValue("SubCommands", "");

        AddSubCommand(root, "01_ExtractHere", LocalizationManager.T("CtxExtractHere"), appIcon, $"\"{exePath}\" --extract-here \"%1\"");
        AddSubCommand(root, "02_ExtractFolder", LocalizationManager.T("CtxExtractFolder"), appIcon, $"\"{exePath}\" --extract-folder \"%1\"");
        AddSubCommand(root, "03_ExtractFiles", LocalizationManager.T("CtxExtract"), appIcon, $"\"{exePath}\" --extract \"%1\"");
        AddSubCommand(root, "04_Open", LocalizationManager.T("CtxOpen"), appIcon, $"\"{exePath}\" \"%1\"");
    }

    private static void WriteArchiveFlatMenu(RegistryKey parentKey, string exePath, string appIcon)
    {
        AddDirectVerb(parentKey, @"shell\WinZ_ExtractHere", LocalizationManager.T("CtxExtractHere"), appIcon, $"\"{exePath}\" --extract-here \"%1\"");
        AddDirectVerb(parentKey, @"shell\WinZ_ExtractFolder", LocalizationManager.T("CtxExtractFolder"), appIcon, $"\"{exePath}\" --extract-folder \"%1\"");
        AddDirectVerb(parentKey, @"shell\WinZ_ExtractFiles", LocalizationManager.T("CtxExtract"), appIcon, $"\"{exePath}\" --extract \"%1\"");
    }

    private static void UnregisterSystemFileAssociationMenu(string ext)
    {
        string[] verbs = ["WinZ_ExtractMenu", "WinZ_ArchiveMenu", "WinZ_ExtractHere", "WinZ_ExtractFolder", "WinZ_ExtractFiles"];
        foreach (string verb in verbs)
        {
            try { Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\SystemFileAssociations\{ext}\shell\{verb}", false); } catch { }
        }
    }

    private static void RegisterExplorerContextMenu(string exePath, string appIcon, ContextMenuStyle style)
    {
        string[] targets = [@"Software\Classes\*\shell", @"Software\Classes\Directory\shell"];
        foreach (string target in targets)
        {
            if (style == ContextMenuStyle.Cascading)
            {
                using var root = Registry.CurrentUser.CreateSubKey($@"{target}\WinZ_Menu");
                root.SetValue("MUIVerb", "WinZ");
                root.SetValue("Icon", $"\"{appIcon}\",0");
                root.SetValue("SubCommands", "");

                AddSubCommand(root, "01_AddArchive", LocalizationManager.T("CtxAdd"), appIcon, $"\"{exePath}\" --add \"%1\"");
                AddSubCommand(root, "02_Quick7z", LocalizationManager.T("CtxQuick7z"), appIcon, $"\"{exePath}\" --quick-7z \"%1\"");
                AddSubCommand(root, "03_QuickZip", LocalizationManager.T("CtxQuickZip"), appIcon, $"\"{exePath}\" --quick-zip \"%1\"");
            }
            else
            {
                using var baseKey = Registry.CurrentUser.CreateSubKey(target);
                AddDirectVerb(baseKey, "WinZ_AddArchive", LocalizationManager.T("CtxAdd"), appIcon, $"\"{exePath}\" --add \"%1\"");
                AddDirectVerb(baseKey, "WinZ_Quick7z", LocalizationManager.T("CtxQuick7z"), appIcon, $"\"{exePath}\" --quick-7z \"%1\"");
                AddDirectVerb(baseKey, "WinZ_QuickZip", LocalizationManager.T("CtxQuickZip"), appIcon, $"\"{exePath}\" --quick-zip \"%1\"");
            }
        }

        // Register Extract menu directly on Windows built-in archive ProgIDs (instant 0ms, zero file scanning!)
        foreach (string builtInProgId in BuiltInArchiveProgIds)
        {
            using var progKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{builtInProgId}");
            if (style == ContextMenuStyle.Cascading)
                WriteArchiveCascadingMenu(progKey, exePath, appIcon);
            else
                WriteArchiveFlatMenu(progKey, exePath, appIcon);
        }
    }

    private static void AddSubCommand(RegistryKey menuRoot, string keyName, string label, string iconPath, string command)
    {
        using var sub = menuRoot.CreateSubKey($@"shell\{keyName}");
        sub.SetValue("MUIVerb", label);
        sub.SetValue("Icon", $"\"{iconPath}\",0");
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
        string[] verbs = [
            "WinZ_Menu", "WinZ_AddArchive", "WinZ_Quick7z", "WinZ_QuickZip",
            "WinZ_ExtractMenu", "WinZ_ExtractHere", "WinZ_ExtractFolder", "WinZ_ExtractFiles"
        ];
        foreach (string target in targets)
        {
            foreach (string verb in verbs)
            {
                try { Registry.CurrentUser.DeleteSubKeyTree($@"{target}\{verb}", false); } catch { }
            }
        }

        string[] extractVerbs = ["WinZ_ExtractMenu", "WinZ_ExtractHere", "WinZ_ExtractFolder", "WinZ_ExtractFiles"];
        foreach (string builtInProgId in BuiltInArchiveProgIds)
        {
            foreach (string verb in extractVerbs)
            {
                try { Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{builtInProgId}\shell\{verb}", false); } catch { }
            }
        }
    }

    private static void UnregisterSingleExtension(string ext, string progId)
    {
        try
        {
            using var extKey = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ext}", writable: true);
            if (extKey != null)
            {
                if (string.Equals(extKey.GetValue("") as string, progId, StringComparison.OrdinalIgnoreCase))
                {
                    extKey.DeleteValue("", false);
                }
                using var owp = extKey.OpenSubKey("OpenWithProgids", writable: true);
                owp?.DeleteValue(progId, false);
            }
        }
        catch { }

        try { Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{progId}", false); } catch { }
        UnregisterSystemFileAssociationMenu(ext);
        try
        {
            using var faKey = Registry.CurrentUser.OpenSubKey(@"Software\WinZ\Capabilities\FileAssociations", writable: true);
            faKey?.DeleteValue(ext, false);
        }
        catch { }
    }

    public static void RefreshShellIcons()
    {
        SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
    }
}
