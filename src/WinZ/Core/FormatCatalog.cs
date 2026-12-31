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
        new(".zip",  "ZIP",  "Tệp nén ZIP (WinZ)",           "zip.ico",  CanCreate: true,  DefaultAssociate: true),
        new(".rar",  "RAR",  "Tệp nén RAR (WinZ)",           "rar.ico",  CanCreate: false, DefaultAssociate: true),
        new(".7z",   "7Z",   "Tệp nén 7-Zip (WinZ)",         "7z.ico",   CanCreate: true,  DefaultAssociate: true),
        new(".tar",  "TAR",  "Tệp nén TAR (WinZ)",           "tar.ico",  CanCreate: true,  DefaultAssociate: true),
        new(".gz",   "GZ",   "Tệp nén GZIP (WinZ)",          "gz.ico",   CanCreate: true,  DefaultAssociate: true),
        new(".gzip", "GZ",   "Tệp nén GZIP (WinZ)",          "gz.ico",   CanCreate: false, DefaultAssociate: true),
        new(".bz2",  "BZ2",  "Tệp nén BZIP2 (WinZ)",         "bz2.ico",  CanCreate: true,  DefaultAssociate: true),
        new(".xz",   "XZ",   "Tệp nén XZ (WinZ)",            "xz.ico",   CanCreate: true,  DefaultAssociate: true),
        new(".tgz",  "TGZ",  "Tệp nén TAR.GZ (WinZ)",        "tgz.ico",  CanCreate: false, DefaultAssociate: true),
        new(".tbz2", "BZ2",  "Tệp nén TAR.BZ2 (WinZ)",       "bz2.ico",  CanCreate: false, DefaultAssociate: true),
        new(".txz",  "XZ",   "Tệp nén TAR.XZ (WinZ)",        "xz.ico",   CanCreate: false, DefaultAssociate: true),
        new(".iso",  "ISO",  "Tệp ảnh đĩa ISO (WinZ)",       "iso.ico",  CanCreate: false, DefaultAssociate: true),
        new(".cab",  "CAB",  "Tệp nén CAB (WinZ)",           "cab.ico",  CanCreate: false, DefaultAssociate: true),
        new(".wim",  "WIM",  "Tệp ảnh WIM (WinZ)",           "wim.ico",  CanCreate: true,  DefaultAssociate: true),
        new(".zst",  "ZST",  "Tệp nén Zstandard (WinZ)",     "zst.ico",  CanCreate: false, DefaultAssociate: true),
        new(".lzma", "LZMA", "Tệp nén LZMA (WinZ)",          "lzma.ico", CanCreate: false, DefaultAssociate: true),
        new(".arj",  "ARJ",  "Tệp nén ARJ (WinZ)",           "arj.ico",  CanCreate: false, DefaultAssociate: true),
        new(".lzh",  "LZH",  "Tệp nén LZH (WinZ)",           "lzh.ico",  CanCreate: false, DefaultAssociate: true),
        new(".jar",  "JAR",  "Gói nén Java JAR (WinZ)",      "jar.ico",  CanCreate: false, DefaultAssociate: false),
        new(".apk",  "APK",  "Gói cài đặt Android APK",      "apk.ico",  CanCreate: false, DefaultAssociate: false),
        new(".dmg",  "DMG",  "Tệp ảnh đĩa Apple DMG",        "dmg.ico",  CanCreate: false, DefaultAssociate: true),
        new(".deb",  "DEB",  "Gói cài đặt Debian DEB",       "deb.ico",  CanCreate: false, DefaultAssociate: true),
        new(".rpm",  "RPM",  "Gói cài đặt Linux RPM",        "rpm.ico",  CanCreate: false, DefaultAssociate: true),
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
