use std::path::{Path, PathBuf};

#[derive(Debug, Clone, Copy)]
pub struct ArchiveFormatInfo {
    pub extension: &'static str,
    pub label: &'static str,
    pub description: &'static str,
    pub icon_file: &'static str,
    pub can_create: bool,
    pub default_associate: bool,
}

pub const ALL_FORMATS: &[ArchiveFormatInfo] = &[
    // 1. Archive / Compression
    ArchiveFormatInfo { extension: ".zip",   label: "ZIP",   description: "Tệp nén ZIP (WinZ)",             icon_file: "zip.ico",     can_create: true,  default_associate: true },
    ArchiveFormatInfo { extension: ".zipx",  label: "ZIPX",  description: "Tệp nén ZIPX (WinZ)",            icon_file: "zipx.ico",    can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".rar",   label: "RAR",   description: "Tệp nén RAR (WinZ)",             icon_file: "rar.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".rev",   label: "REV",   description: "Tệp phục hồi RAR REV (WinZ)",    icon_file: "rev.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".7z",    label: "7Z",    description: "Tệp nén 7-Zip (WinZ)",           icon_file: "7z.ico",      can_create: true,  default_associate: true },
    ArchiveFormatInfo { extension: ".tar",   label: "TAR",   description: "Tệp nén TAR (WinZ)",             icon_file: "tar.ico",     can_create: true,  default_associate: true },
    ArchiveFormatInfo { extension: ".gz",    label: "GZ",    description: "Tệp nén GZIP (WinZ)",            icon_file: "gz.ico",      can_create: true,  default_associate: true },
    ArchiveFormatInfo { extension: ".gzip",  label: "GZ",    description: "Tệp nén GZIP (WinZ)",            icon_file: "gz.ico",      can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".tgz",   label: "TGZ",   description: "Tệp nén TAR.GZ (WinZ)",          icon_file: "tgz.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".bz2",   label: "BZ2",   description: "Tệp nén BZIP2 (WinZ)",           icon_file: "bz2.ico",     can_create: true,  default_associate: true },
    ArchiveFormatInfo { extension: ".bzip2", label: "BZ2",   description: "Tệp nén BZIP2 (WinZ)",           icon_file: "bz2.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".tbz",   label: "TBZ2",  description: "Tệp nén TAR.BZ2 (WinZ)",         icon_file: "tbz2.ico",    can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".tbz2",  label: "TBZ2",  description: "Tệp nén TAR.BZ2 (WinZ)",         icon_file: "tbz2.ico",    can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".xz",    label: "XZ",    description: "Tệp nén XZ (WinZ)",              icon_file: "xz.ico",      can_create: true,  default_associate: true },
    ArchiveFormatInfo { extension: ".txz",   label: "TXZ",   description: "Tệp nén TAR.XZ (WinZ)",          icon_file: "txz.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".zst",   label: "ZST",   description: "Tệp nén Zstandard (WinZ)",       icon_file: "zst.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".zstd",  label: "ZST",   description: "Tệp nén Zstandard (WinZ)",       icon_file: "zst.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".tzst",  label: "TZST",  description: "Tệp nén TAR.ZST (WinZ)",         icon_file: "tzst.ico",    can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".lz",    label: "LZ",    description: "Tệp nén LZIP (WinZ)",            icon_file: "lz.ico",      can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".lzma",  label: "LZMA",  description: "Tệp nén LZMA (WinZ)",            icon_file: "lzma.ico",    can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".lzh",   label: "LZH",   description: "Tệp nén LZH (WinZ)",             icon_file: "lzh.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".lha",   label: "LZH",   description: "Tệp nén LHA (WinZ)",             icon_file: "lzh.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".arj",   label: "ARJ",   description: "Tệp nén ARJ (WinZ)",             icon_file: "arj.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".ace",   label: "ACE",   description: "Tệp nén ACE (WinZ)",             icon_file: "ace.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".cab",   label: "CAB",   description: "Tệp nén CAB (WinZ)",             icon_file: "cab.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".jar",   label: "JAR",   description: "Gói nén Java JAR (WinZ)",        icon_file: "jar.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".war",   label: "WAR",   description: "Gói ứng dụng Web WAR (WinZ)",    icon_file: "war.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".ear",   label: "EAR",   description: "Gói ứng dụng Java EAR (WinZ)",   icon_file: "ear.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".apk",   label: "APK",   description: "Gói cài đặt Android APK",        icon_file: "apk.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".aab",   label: "AAB",   description: "Gói Android App Bundle AAB",     icon_file: "aab.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".ipa",   label: "IPA",   description: "Gói ứng dụng iOS IPA",           icon_file: "ipa.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".deb",   label: "DEB",   description: "Gói cài đặt Debian DEB",         icon_file: "deb.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".rpm",   label: "RPM",   description: "Gói cài đặt Linux RPM",          icon_file: "rpm.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".msi",   label: "MSI",   description: "Gói cài đặt Windows MSI",        icon_file: "msi.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".msix",  label: "MSIX",  description: "Gói ứng dụng Windows MSIX",      icon_file: "msix.ico",    can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".appx",  label: "APPX",  description: "Gói ứng dụng Windows APPX",      icon_file: "appx.ico",    can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".exe",   label: "SFX",   description: "Tệp thực thi / Tự giải nén SFX", icon_file: "sfx.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".001",   label: "001",   description: "Tệp nén chia nhỏ (.001)",        icon_file: "split.ico",   can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".002",   label: "001",   description: "Tệp nén chia nhỏ (.002)",        icon_file: "split.ico",   can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".z01",   label: "ZIP",   description: "Tệp ZIP chia nhỏ (.z01)",        icon_file: "zip.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".z02",   label: "ZIP",   description: "Tệp ZIP chia nhỏ (.z02)",        icon_file: "zip.ico",     can_create: false, default_associate: false },
    // 2. Optical Disc Images
    ArchiveFormatInfo { extension: ".iso",   label: "ISO",   description: "Tệp ảnh đĩa ISO (WinZ)",         icon_file: "iso.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".img",   label: "IMG",   description: "Tệp ảnh đĩa IMG (WinZ)",         icon_file: "img.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".ima",   label: "IMA",   description: "Tệp ảnh đĩa IMA (WinZ)",         icon_file: "ima.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".bin",   label: "BIN",   description: "Tệp ảnh nhị phân BIN",           icon_file: "bin.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".cue",   label: "CUE",   description: "Tệp chỉ mục ảnh đĩa CUE",        icon_file: "cue.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".nrg",   label: "NRG",   description: "Tệp ảnh đĩa Nero NRG (WinZ)",    icon_file: "nrg.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".mdf",   label: "MDF",   description: "Tệp ảnh đĩa Alcohol MDF",        icon_file: "mdf.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".mds",   label: "MDS",   description: "Tệp mô tả ảnh đĩa MDS",          icon_file: "mds.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".ccd",   label: "CCD",   description: "Tệp ảnh đĩa CloneCD CCD",        icon_file: "ccd.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".sub",   label: "SUB",   description: "Tệp dữ liệu phụ ảnh đĩa SUB",    icon_file: "sub.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".dmg",   label: "DMG",   description: "Tệp ảnh đĩa Apple DMG",          icon_file: "dmg.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".toast", label: "TOAST", description: "Tệp ảnh đĩa Toast",              icon_file: "toast.ico",   can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".cdr",   label: "CDR",   description: "Tệp ảnh đĩa quang CDR",          icon_file: "cdr.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".udf",   label: "UDF",   description: "Tệp ảnh hệ thống UDF",           icon_file: "udf.ico",     can_create: false, default_associate: false },
    // 3. System Images & Virtual Disks
    ArchiveFormatInfo { extension: ".wim",   label: "WIM",   description: "Tệp ảnh Windows WIM (WinZ)",     icon_file: "wim.ico",     can_create: true,  default_associate: true },
    ArchiveFormatInfo { extension: ".esd",   label: "ESD",   description: "Tệp ảnh nén Windows ESD (WinZ)", icon_file: "esd.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".swm",   label: "SWM",   description: "Tệp ảnh WIM chia nhỏ SWM",       icon_file: "swm.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".vhd",   label: "VHD",   description: "Ổ đĩa ảo Windows VHD",           icon_file: "vhd.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".vhdx",  label: "VHDX",  description: "Ổ đĩa ảo Windows VHDX",          icon_file: "vhdx.ico",    can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".vmdk",  label: "VMDK",  description: "Ổ đĩa ảo VMware VMDK",           icon_file: "vmdk.ico",    can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".vdi",   label: "VDI",   description: "Ổ đĩa ảo VirtualBox VDI",        icon_file: "vdi.ico",     can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".qcow",  label: "QCOW",  description: "Ổ đĩa ảo QEMU QCOW",             icon_file: "qcow.ico",    can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".qcow2", label: "QCOW2", description: "Ổ đĩa ảo QEMU QCOW2",            icon_file: "qcow2.ico",   can_create: false, default_associate: false },
    ArchiveFormatInfo { extension: ".ova",   label: "OVA",   description: "Gói máy ảo OVA (WinZ)",          icon_file: "ova.ico",     can_create: false, default_associate: true },
    ArchiveFormatInfo { extension: ".ovf",   label: "OVF",   description: "Mô tả máy ảo OVF",               icon_file: "ovf.ico",     can_create: false, default_associate: false },
];

pub fn find_by_extension(ext: &str) -> Option<&'static ArchiveFormatInfo> {
    let lower = if ext.starts_with('.') {
        ext.to_ascii_lowercase()
    } else {
        format!(".{}", ext.to_ascii_lowercase())
    };
    ALL_FORMATS.iter().find(|f| f.extension == lower)
}

pub fn is_archive_path(path: &Path) -> bool {
    path.extension()
        .and_then(|e| e.to_str())
        .map(|e| find_by_extension(e).is_some())
        .unwrap_or(false)
}

pub fn get_icons_dir() -> PathBuf {
    if let Ok(exe) = std::env::current_exe() {
        if let Some(dir) = exe.parent() {
            let icons = dir.join("Icons");
            if icons.exists() {
                return icons;
            }
        }
    }
    PathBuf::from("assets\\icons")
}
