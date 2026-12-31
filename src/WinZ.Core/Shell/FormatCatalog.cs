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
        // === 1. Tệp nén (Archive / Compression) ===
        new(".zip",   "ZIP",   "Tệp nén ZIP (WinZ)",              "zip.ico",     CanCreate: true,  DefaultAssociate: true),
        new(".zipx",  "ZIPX",  "Tệp nén ZIPX (WinZ)",             "zipx.ico",    CanCreate: false, DefaultAssociate: true),
        new(".rar",   "RAR",   "Tệp nén RAR (WinZ)",              "rar.ico",     CanCreate: false, DefaultAssociate: true),
        new(".rev",   "REV",   "Tệp phục hồi RAR REV (WinZ)",     "rev.ico",     CanCreate: false, DefaultAssociate: true),
        new(".7z",    "7Z",    "Tệp nén 7-Zip (WinZ)",            "7z.ico",      CanCreate: true,  DefaultAssociate: true),
        new(".tar",   "TAR",   "Tệp nén TAR (WinZ)",              "tar.ico",     CanCreate: true,  DefaultAssociate: true),
        new(".gz",    "GZ",    "Tệp nén GZIP (WinZ)",             "gz.ico",      CanCreate: true,  DefaultAssociate: true),
        new(".gzip",  "GZ",    "Tệp nén GZIP (WinZ)",             "gz.ico",      CanCreate: false, DefaultAssociate: true),
        new(".tgz",   "TGZ",   "Tệp nén TAR.GZ (WinZ)",           "tgz.ico",     CanCreate: false, DefaultAssociate: true),
        new(".bz2",   "BZ2",   "Tệp nén BZIP2 (WinZ)",            "bz2.ico",     CanCreate: true,  DefaultAssociate: true),
        new(".bzip2", "BZ2",   "Tệp nén BZIP2 (WinZ)",            "bz2.ico",     CanCreate: false, DefaultAssociate: true),
        new(".tbz",   "TBZ2",  "Tệp nén TAR.BZ2 (WinZ)",          "tbz2.ico",    CanCreate: false, DefaultAssociate: true),
        new(".tbz2",  "TBZ2",  "Tệp nén TAR.BZ2 (WinZ)",          "tbz2.ico",    CanCreate: false, DefaultAssociate: true),
        new(".xz",    "XZ",    "Tệp nén XZ (WinZ)",               "xz.ico",      CanCreate: true,  DefaultAssociate: true),
        new(".txz",   "TXZ",   "Tệp nén TAR.XZ (WinZ)",           "txz.ico",     CanCreate: false, DefaultAssociate: true),
        new(".zst",   "ZST",   "Tệp nén Zstandard (WinZ)",        "zst.ico",     CanCreate: false, DefaultAssociate: true),
        new(".zstd",  "ZST",   "Tệp nén Zstandard (WinZ)",        "zst.ico",     CanCreate: false, DefaultAssociate: true),
        new(".tzst",  "TZST",  "Tệp nén TAR.ZST (WinZ)",          "tzst.ico",    CanCreate: false, DefaultAssociate: true),
        new(".lz",    "LZ",    "Tệp nén LZIP (WinZ)",             "lz.ico",      CanCreate: false, DefaultAssociate: true),
        new(".lzma",  "LZMA",  "Tệp nén LZMA (WinZ)",             "lzma.ico",    CanCreate: false, DefaultAssociate: true),
        new(".lzh",   "LZH",   "Tệp nén LZH (WinZ)",              "lzh.ico",     CanCreate: false, DefaultAssociate: true),
        new(".lha",   "LZH",   "Tệp nén LHA (WinZ)",              "lzh.ico",     CanCreate: false, DefaultAssociate: true),
        new(".arj",   "ARJ",   "Tệp nén ARJ (WinZ)",              "arj.ico",     CanCreate: false, DefaultAssociate: true),
        new(".ace",   "ACE",   "Tệp nén ACE (WinZ)",              "ace.ico",     CanCreate: false, DefaultAssociate: true),
        new(".cab",   "CAB",   "Tệp nén CAB (WinZ)",              "cab.ico",     CanCreate: false, DefaultAssociate: true),
        new(".jar",   "JAR",   "Gói nén Java JAR (WinZ)",         "jar.ico",     CanCreate: false, DefaultAssociate: false),
        new(".war",   "WAR",   "Gói ứng dụng Web WAR (WinZ)",     "war.ico",     CanCreate: false, DefaultAssociate: false),
        new(".ear",   "EAR",   "Gói ứng dụng Java EAR (WinZ)",    "ear.ico",     CanCreate: false, DefaultAssociate: false),
        new(".apk",   "APK",   "Gói cài đặt Android APK",         "apk.ico",     CanCreate: false, DefaultAssociate: false),
        new(".aab",   "AAB",   "Gói Android App Bundle AAB",      "aab.ico",     CanCreate: false, DefaultAssociate: false),
        new(".ipa",   "IPA",   "Gói ứng dụng iOS IPA",            "ipa.ico",     CanCreate: false, DefaultAssociate: false),
        new(".deb",   "DEB",   "Gói cài đặt Debian DEB",          "deb.ico",     CanCreate: false, DefaultAssociate: true),
        new(".rpm",   "RPM",   "Gói cài đặt Linux RPM",           "rpm.ico",     CanCreate: false, DefaultAssociate: true),
        new(".msi",   "MSI",   "Gói cài đặt Windows MSI",         "msi.ico",     CanCreate: false, DefaultAssociate: false),
        new(".msix",  "MSIX",  "Gói ứng dụng Windows MSIX",       "msix.ico",    CanCreate: false, DefaultAssociate: false),
        new(".appx",  "APPX",  "Gói ứng dụng Windows APPX",       "appx.ico",    CanCreate: false, DefaultAssociate: false),
        new(".exe",   "SFX",   "Tệp thực thi / Tự giải nén SFX",  "sfx.ico",     CanCreate: false, DefaultAssociate: false),
        new(".001",   "001",   "Tệp nén chia nhỏ (.001)",         "split.ico",   CanCreate: false, DefaultAssociate: true),
        new(".002",   "001",   "Tệp nén chia nhỏ (.002)",         "split.ico",   CanCreate: false, DefaultAssociate: false),
        new(".z01",   "ZIP",   "Tệp ZIP chia nhỏ (.z01)",         "zip.ico",     CanCreate: false, DefaultAssociate: false),
        new(".z02",   "ZIP",   "Tệp ZIP chia nhỏ (.z02)",         "zip.ico",     CanCreate: false, DefaultAssociate: false),

        // === 2. Tệp ISO & ảnh đĩa quang (Optical Disc Images) ===
        new(".iso",   "ISO",   "Tệp ảnh đĩa ISO (WinZ)",          "iso.ico",     CanCreate: false, DefaultAssociate: true),
        new(".img",   "IMG",   "Tệp ảnh đĩa IMG (WinZ)",          "img.ico",     CanCreate: false, DefaultAssociate: true),
        new(".ima",   "IMA",   "Tệp ảnh đĩa IMA (WinZ)",          "ima.ico",     CanCreate: false, DefaultAssociate: false),
        new(".bin",   "BIN",   "Tệp ảnh nhị phân BIN",            "bin.ico",     CanCreate: false, DefaultAssociate: false),
        new(".cue",   "CUE",   "Tệp chỉ mục ảnh đĩa CUE",         "cue.ico",     CanCreate: false, DefaultAssociate: false),
        new(".nrg",   "NRG",   "Tệp ảnh đĩa Nero NRG (WinZ)",     "nrg.ico",     CanCreate: false, DefaultAssociate: true),
        new(".mdf",   "MDF",   "Tệp ảnh đĩa Alcohol MDF",         "mdf.ico",     CanCreate: false, DefaultAssociate: false),
        new(".mds",   "MDS",   "Tệp mô tả ảnh đĩa MDS",           "mds.ico",     CanCreate: false, DefaultAssociate: false),
        new(".ccd",   "CCD",   "Tệp ảnh đĩa CloneCD CCD",         "ccd.ico",     CanCreate: false, DefaultAssociate: false),
        new(".sub",   "SUB",   "Tệp dữ liệu phụ ảnh đĩa SUB",     "sub.ico",     CanCreate: false, DefaultAssociate: false),
        new(".dmg",   "DMG",   "Tệp ảnh đĩa Apple DMG",           "dmg.ico",     CanCreate: false, DefaultAssociate: true),
        new(".toast", "TOAST", "Tệp ảnh đĩa Toast",               "toast.ico",   CanCreate: false, DefaultAssociate: false),
        new(".cdr",   "CDR",   "Tệp ảnh đĩa quang CDR",           "cdr.ico",     CanCreate: false, DefaultAssociate: false),
        new(".udf",   "UDF",   "Tệp ảnh hệ thống UDF",            "udf.ico",     CanCreate: false, DefaultAssociate: false),

        // === 3. Ảnh hệ thống & Ổ đĩa máy ảo (Virtual Disks) ===
        new(".wim",   "WIM",   "Tệp ảnh Windows WIM (WinZ)",      "wim.ico",     CanCreate: true,  DefaultAssociate: true),
        new(".esd",   "ESD",   "Tệp ảnh nén Windows ESD (WinZ)",  "esd.ico",     CanCreate: false, DefaultAssociate: true),
        new(".swm",   "SWM",   "Tệp ảnh WIM chia nhỏ SWM",        "swm.ico",     CanCreate: false, DefaultAssociate: true),
        new(".vhd",   "VHD",   "Ổ đĩa ảo Windows VHD",            "vhd.ico",     CanCreate: false, DefaultAssociate: false),
        new(".vhdx",  "VHDX",  "Ổ đĩa ảo Windows VHDX",           "vhdx.ico",    CanCreate: false, DefaultAssociate: false),
        new(".vmdk",  "VMDK",  "Ổ đĩa ảo VMware VMDK",            "vmdk.ico",    CanCreate: false, DefaultAssociate: false),
        new(".vdi",   "VDI",   "Ổ đĩa ảo VirtualBox VDI",         "vdi.ico",     CanCreate: false, DefaultAssociate: false),
        new(".qcow",  "QCOW",  "Ổ đĩa ảo QEMU QCOW",              "qcow.ico",    CanCreate: false, DefaultAssociate: false),
        new(".qcow2", "QCOW2", "Ổ đĩa ảo QEMU QCOW2",             "qcow2.ico",   CanCreate: false, DefaultAssociate: false),
        new(".ova",   "OVA",   "Gói máy ảo OVA (WinZ)",           "ova.ico",     CanCreate: false, DefaultAssociate: true),
        new(".ovf",   "OVF",   "Mô tả máy ảo OVF",                "ovf.ico",     CanCreate: false, DefaultAssociate: false),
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
