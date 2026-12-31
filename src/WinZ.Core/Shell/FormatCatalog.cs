namespace WinZ.Core.Shell;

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
        // === 1. Danh sách tệp nén (Archive / Compression) ===
        new(".zip",   "ZIP",   "Tệp nén ZIP (WinZ)",              "zip.ico",     CanCreate: true,  DefaultAssociate: true),
        new(".zipx",  "ZIP",   "Tệp nén ZIPX (WinZ)",             "zip.ico",     CanCreate: false, DefaultAssociate: true),
        new(".rar",   "RAR",   "Tệp nén RAR (WinZ)",              "rar.ico",     CanCreate: false, DefaultAssociate: true),
        new(".rev",   "RAR",   "Tệp phục hồi RAR REV (WinZ)",     "rar.ico",     CanCreate: false, DefaultAssociate: true),
        new(".7z",    "7Z",    "Tệp nén 7-Zip (WinZ)",            "7z.ico",      CanCreate: true,  DefaultAssociate: true),
        new(".tar",   "TAR",   "Tệp nén TAR (WinZ)",              "tar.ico",     CanCreate: true,  DefaultAssociate: true),
        new(".gz",    "GZ",    "Tệp nén GZIP (WinZ)",             "gz.ico",      CanCreate: true,  DefaultAssociate: true),
        new(".gzip",  "GZ",    "Tệp nén GZIP (WinZ)",             "gz.ico",      CanCreate: false, DefaultAssociate: true),
        new(".tgz",   "TGZ",   "Tệp nén TAR.GZ (WinZ)",           "tgz.ico",     CanCreate: false, DefaultAssociate: true),
        new(".bz2",   "BZ2",   "Tệp nén BZIP2 (WinZ)",            "bz2.ico",     CanCreate: true,  DefaultAssociate: true),
        new(".bzip2", "BZ2",   "Tệp nén BZIP2 (WinZ)",            "bz2.ico",     CanCreate: false, DefaultAssociate: true),
        new(".tbz",   "BZ2",   "Tệp nén TAR.BZ2 (WinZ)",          "bz2.ico",     CanCreate: false, DefaultAssociate: true),
        new(".tbz2",  "BZ2",   "Tệp nén TAR.BZ2 (WinZ)",          "bz2.ico",     CanCreate: false, DefaultAssociate: true),
        new(".xz",    "XZ",    "Tệp nén XZ (WinZ)",               "xz.ico",      CanCreate: true,  DefaultAssociate: true),
        new(".txz",   "XZ",    "Tệp nén TAR.XZ (WinZ)",           "xz.ico",      CanCreate: false, DefaultAssociate: true),
        new(".zst",   "ZST",   "Tệp nén Zstandard (WinZ)",        "zst.ico",     CanCreate: false, DefaultAssociate: true),
        new(".zstd",  "ZST",   "Tệp nén Zstandard (WinZ)",        "zst.ico",     CanCreate: false, DefaultAssociate: true),
        new(".tzst",  "ZST",   "Tệp nén TAR.ZST (WinZ)",          "zst.ico",     CanCreate: false, DefaultAssociate: true),
        new(".lz",    "LZMA",  "Tệp nén LZIP (WinZ)",             "lzma.ico",    CanCreate: false, DefaultAssociate: true),
        new(".lzma",  "LZMA",  "Tệp nén LZMA (WinZ)",             "lzma.ico",    CanCreate: false, DefaultAssociate: true),
        new(".lzh",   "LZH",   "Tệp nén LZH (WinZ)",              "lzh.ico",     CanCreate: false, DefaultAssociate: true),
        new(".lha",   "LZH",   "Tệp nén LHA (WinZ)",              "lzh.ico",     CanCreate: false, DefaultAssociate: true),
        new(".arj",   "ARJ",   "Tệp nén ARJ (WinZ)",              "arj.ico",     CanCreate: false, DefaultAssociate: true),
        new(".ace",   "ARC",   "Tệp nén ACE (WinZ)",              "archive.ico", CanCreate: false, DefaultAssociate: true),
        new(".cab",   "CAB",   "Tệp nén CAB (WinZ)",              "cab.ico",     CanCreate: false, DefaultAssociate: true),
        new(".jar",   "JAR",   "Gói nén Java JAR (WinZ)",         "jar.ico",     CanCreate: false, DefaultAssociate: false),
        new(".war",   "JAR",   "Gói ứng dụng Web WAR (WinZ)",     "jar.ico",     CanCreate: false, DefaultAssociate: false),
        new(".ear",   "JAR",   "Gói ứng dụng Java EAR (WinZ)",    "jar.ico",     CanCreate: false, DefaultAssociate: false),
        new(".apk",   "APK",   "Gói cài đặt Android APK",         "apk.ico",     CanCreate: false, DefaultAssociate: false),
        new(".aab",   "APK",   "Gói Android App Bundle AAB",      "apk.ico",     CanCreate: false, DefaultAssociate: false),
        new(".ipa",   "APK",   "Gói ứng dụng iOS IPA",            "archive.ico", CanCreate: false, DefaultAssociate: false),
        new(".deb",   "DEB",   "Gói cài đặt Debian DEB",          "deb.ico",     CanCreate: false, DefaultAssociate: true),
        new(".rpm",   "RPM",   "Gói cài đặt Linux RPM",           "rpm.ico",     CanCreate: false, DefaultAssociate: true),
        new(".msi",   "CAB",   "Gói cài đặt Windows MSI",         "cab.ico",     CanCreate: false, DefaultAssociate: false),
        new(".msix",  "ZIP",   "Gói ứng dụng Windows MSIX",       "zip.ico",     CanCreate: false, DefaultAssociate: false),
        new(".appx",  "ZIP",   "Gói ứng dụng Windows APPX",       "zip.ico",     CanCreate: false, DefaultAssociate: false),
        new(".exe",   "ARC",   "Tệp thực thi / Tự giải nén SFX",  "archive.ico", CanCreate: false, DefaultAssociate: false),
        new(".001",   "7Z",    "Tệp nén chia nhỏ (.001)",         "7z.ico",      CanCreate: false, DefaultAssociate: true),
        new(".002",   "7Z",    "Tệp nén chia nhỏ (.002)",         "7z.ico",      CanCreate: false, DefaultAssociate: false),
        new(".z01",   "ZIP",   "Tệp ZIP chia nhỏ (.z01)",         "zip.ico",     CanCreate: false, DefaultAssociate: false),
        new(".z02",   "ZIP",   "Tệp ZIP chia nhỏ (.z02)",         "zip.ico",     CanCreate: false, DefaultAssociate: false),

        // === 2. Danh sách tệp ISO & ảnh đĩa (Disk Images) ===
        new(".iso",   "ISO",   "Tệp ảnh đĩa ISO (WinZ)",          "iso.ico",     CanCreate: false, DefaultAssociate: true),
        new(".img",   "ISO",   "Tệp ảnh đĩa IMG (WinZ)",          "iso.ico",     CanCreate: false, DefaultAssociate: true),
        new(".ima",   "ISO",   "Tệp ảnh đĩa IMA (WinZ)",          "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".bin",   "ISO",   "Tệp ảnh nhị phân BIN",            "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".cue",   "ISO",   "Tệp chỉ mục ảnh đĩa CUE",         "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".nrg",   "ISO",   "Tệp ảnh đĩa Nero NRG (WinZ)",     "iso.ico",     CanCreate: false, DefaultAssociate: true),
        new(".mdf",   "ISO",   "Tệp ảnh đĩa Alcohol MDF",         "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".mds",   "ISO",   "Tệp mô tả ảnh đĩa MDS",           "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".ccd",   "ISO",   "Tệp ảnh đĩa CloneCD CCD",         "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".sub",   "ISO",   "Tệp dữ liệu phụ ảnh đĩa SUB",     "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".dmg",   "DMG",   "Tệp ảnh đĩa Apple DMG",           "dmg.ico",     CanCreate: false, DefaultAssociate: true),
        new(".toast", "DMG",   "Tệp ảnh đĩa Toast",               "dmg.ico",     CanCreate: false, DefaultAssociate: false),
        new(".cdr",   "ISO",   "Tệp ảnh đĩa quang CDR",           "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".udf",   "ISO",   "Tệp ảnh hệ thống UDF",            "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".wim",   "WIM",   "Tệp ảnh Windows WIM (WinZ)",      "wim.ico",     CanCreate: true,  DefaultAssociate: true),
        new(".esd",   "WIM",   "Tệp ảnh nén Windows ESD (WinZ)",  "wim.ico",     CanCreate: false, DefaultAssociate: true),
        new(".swm",   "WIM",   "Tệp ảnh WIM chia nhỏ SWM",        "wim.ico",     CanCreate: false, DefaultAssociate: true),
        new(".vhd",   "WIM",   "Ổ đĩa ảo Windows VHD",            "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".vhdx",  "WIM",   "Ổ đĩa ảo Windows VHDX",           "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".vmdk",  "ISO",   "Ổ đĩa ảo VMware VMDK",            "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".vdi",   "ISO",   "Ổ đĩa ảo VirtualBox VDI",         "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".qcow",  "ISO",   "Ổ đĩa ảo QEMU QCOW",              "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".qcow2", "ISO",   "Ổ đĩa ảo QEMU QCOW2",             "iso.ico",     CanCreate: false, DefaultAssociate: false),
        new(".ova",   "TAR",   "Gói máy ảo OVA (WinZ)",           "tar.ico",     CanCreate: false, DefaultAssociate: true),
        new(".ovf",   "TAR",   "Mô tả máy ảo OVF",                "tar.ico",     CanCreate: false, DefaultAssociate: false),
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
        string devFallback = Path.GetFullPath(Path.Combine(appDir, "..", "..", "..", "..", "..", "assets", "icons"));
        return Directory.Exists(devFallback) ? devFallback : iconsDir;
    }

    public static string GetIconPathForExtension(string ext)
    {
        string iconsDir = GetIconsDirectory();
        string file = FindByExtension(ext)?.IconFileName ?? "archive.ico";
        string full = Path.Combine(iconsDir, file);
        return File.Exists(full) ? full : Path.Combine(iconsDir, "WinZ.ico");
    }

    public static string GetAppIconPath() => Path.Combine(GetIconsDirectory(), "WinZ.ico");

    public static string BuildOpenFileFilter()
    {
        string allExts = string.Join(";", All.Select(f => "*" + f.Extension));
        return $"Tất cả tệp nén & ảnh đĩa ({allExts})|{allExts}|" +
               "Tệp nén phổ biến (*.zip;*.rar;*.7z;*.tar;*.gz;*.xz;*.zst)|*.zip;*.rar;*.7z;*.tar;*.gz;*.xz;*.zst|" +
               "Ảnh đĩa & Máy ảo (*.iso;*.img;*.wim;*.esd;*.vhd;*.vhdx;*.vmdk;*.vdi;*.qcow2;*.ova)|*.iso;*.img;*.wim;*.esd;*.vhd;*.vhdx;*.vmdk;*.vdi;*.qcow2;*.ova|" +
               "Tất cả tệp (*.*)|*.*";
    }
}
