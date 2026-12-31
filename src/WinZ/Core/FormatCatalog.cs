namespace WinZ.Core;

public sealed record ArchiveFormatInfo(
    string Extension,
    string Label,
    string Description,
    string IconFileName,
    bool CanCreate = false,
    bool DefaultAssociate = true);

public static class FormatCatalog
{
    public static readonly IReadOnlyList<ArchiveFormatInfo> All =
    [
        new(".zip",  "ZIP",  "WinZ ZIP Archive",           "zip.ico",  CanCreate: true,  DefaultAssociate: true),
        new(".rar",  "RAR",  "WinZ RAR Archive",           "rar.ico",  CanCreate: false, DefaultAssociate: true),
        new(".7z",   "7Z",   "WinZ 7-Zip Archive",         "7z.ico",   CanCreate: true,  DefaultAssociate: true),
        new(".tar",  "TAR",  "WinZ TAR Archive",           "tar.ico",  CanCreate: true,  DefaultAssociate: true),
        new(".gz",   "GZ",   "WinZ GZIP Archive",          "gz.ico",   CanCreate: true,  DefaultAssociate: true),
        new(".gzip", "GZ",   "WinZ GZIP Archive",          "gz.ico",   CanCreate: false, DefaultAssociate: true),
        new(".bz2",  "BZ2",  "WinZ BZIP2 Archive",         "bz2.ico",  CanCreate: true,  DefaultAssociate: true),
        new(".xz",   "XZ",   "WinZ XZ Archive",            "xz.ico",   CanCreate: true,  DefaultAssociate: true),
        new(".tgz",  "TGZ",  "WinZ TAR.GZ Archive",        "tgz.ico",  CanCreate: false, DefaultAssociate: true),
        new(".tbz2", "BZ2",  "WinZ TAR.BZ2 Archive",       "bz2.ico",  CanCreate: false, DefaultAssociate: true),
        new(".txz",  "XZ",   "WinZ TAR.XZ Archive",        "xz.ico",   CanCreate: false, DefaultAssociate: true),
        new(".iso",  "ISO",  "WinZ ISO Disc Image",        "iso.ico",  CanCreate: false, DefaultAssociate: true),
        new(".cab",  "CAB",  "WinZ CAB Archive",           "cab.ico",  CanCreate: false, DefaultAssociate: true),
        new(".wim",  "WIM",  "WinZ WIM Archive",           "wim.ico",  CanCreate: true,  DefaultAssociate: true),
        new(".zst",  "ZST",  "WinZ Zstandard Archive",     "zst.ico",  CanCreate: false, DefaultAssociate: true),
        new(".lzma", "LZMA", "WinZ LZMA Archive",          "lzma.ico", CanCreate: false, DefaultAssociate: true),
        new(".arj",  "ARJ",  "WinZ ARJ Archive",           "arj.ico",  CanCreate: false, DefaultAssociate: true),
        new(".lzh",  "LZH",  "WinZ LZH Archive",           "lzh.ico",  CanCreate: false, DefaultAssociate: true),
        new(".jar",  "JAR",  "WinZ Java Archive",          "jar.ico",  CanCreate: false, DefaultAssociate: false),
        new(".apk",  "APK",  "WinZ Android Package",       "apk.ico",  CanCreate: false, DefaultAssociate: false),
        new(".dmg",  "DMG",  "WinZ Apple Disk Image",      "dmg.ico",  CanCreate: false, DefaultAssociate: true),
        new(".deb",  "DEB",  "WinZ Debian Package",        "deb.ico",  CanCreate: false, DefaultAssociate: true),
        new(".rpm",  "RPM",  "WinZ RPM Package",           "rpm.ico",  CanCreate: false, DefaultAssociate: true),
    ];

    private static readonly Dictionary<string, ArchiveFormatInfo> ByExt =
        All.ToDictionary(f => f.Extension, StringComparer.OrdinalIgnoreCase);

    public static bool IsArchiveExtension(string? ext) =>
        !string.IsNullOrWhiteSpace(ext) && ByExt.ContainsKey(ext);

    public static ArchiveFormatInfo? FindByExtension(string? ext) =>
        !string.IsNullOrWhiteSpace(ext) && ByExt.TryGetValue(ext, out var info) ? info : null;

    public static string GetIconsDirectory()
    {
        string appDir = AppContext.BaseDirectory;
        string iconsDir = Path.Combine(appDir, "Icons");
        if (Directory.Exists(iconsDir)) return iconsDir;

        // Dev fallback when running from bin/Debug/net9.0-windows
        string devFallback = Path.GetFullPath(Path.Combine(appDir, "..", "..", "..", "..", "..", "assets", "icons"));
        if (Directory.Exists(devFallback)) return devFallback;

        return iconsDir;
    }

    public static string GetIconPathForExtension(string ext)
    {
        string iconsDir = GetIconsDirectory();
        var info = FindByExtension(ext);
        string file = info?.IconFileName ?? "archive.ico";
        string full = Path.Combine(iconsDir, file);
        return File.Exists(full) ? full : Path.Combine(iconsDir, "WinZ.ico");
    }

    public static string GetAppIconPath() => Path.Combine(GetIconsDirectory(), "WinZ.ico");

    public static string BuildOpenFileFilter()
    {
        string allExts = string.Join(";", All.Select(f => "*" + f.Extension));
        return $"All Supported Archives ({allExts})|{allExts}|" +
               "7-Zip Archives (*.7z)|*.7z|" +
               "ZIP Archives (*.zip)|*.zip|" +
               "RAR Archives (*.rar)|*.rar|" +
               "TAR/GZ/BZ2/XZ (*.tar;*.gz;*.tgz;*.bz2;*.xz)|*.tar;*.gz;*.tgz;*.bz2;*.xz|" +
               "ISO/CAB/WIM (*.iso;*.cab;*.wim)|*.iso;*.cab;*.wim|" +
               "All Files (*.*)|*.*";
    }
}
