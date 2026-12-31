#pragma once
#include <string>
#include <vector>
#include <algorithm>

namespace winz {

struct FormatSpec {
    const wchar_t* ext;
    const wchar_t* desc;
    const wchar_t* icon;
    bool default_assoc;
};

inline const std::vector<FormatSpec>& GetAllFormats() {
    static const std::vector<FormatSpec> fmts = {
        { L".zip",   L"WinZ ZIP Archive",         L"zip.ico",     true },
        { L".zipx",  L"WinZ ZIPX Archive",        L"zipx.ico",    true },
        { L".rar",   L"WinZ RAR Archive",         L"rar.ico",     true },
        { L".rev",   L"WinZ RAR Recovery",        L"rev.ico",     true },
        { L".7z",    L"WinZ 7-Zip Archive",       L"7z.ico",      true },
        { L".tar",   L"WinZ TAR Archive",         L"tar.ico",     true },
        { L".gz",    L"WinZ GZIP Archive",        L"gz.ico",      true },
        { L".gzip",  L"WinZ GZIP Archive",        L"gz.ico",      true },
        { L".tgz",   L"WinZ TAR.GZ Archive",      L"tgz.ico",     true },
        { L".bz2",   L"WinZ BZIP2 Archive",       L"bz2.ico",     true },
        { L".bzip2", L"WinZ BZIP2 Archive",       L"bz2.ico",     true },
        { L".tbz",   L"WinZ TAR.BZ2 Archive",     L"tbz2.ico",    true },
        { L".tbz2",  L"WinZ TAR.BZ2 Archive",     L"tbz2.ico",    true },
        { L".xz",    L"WinZ XZ Archive",          L"xz.ico",      true },
        { L".txz",   L"WinZ TAR.XZ Archive",      L"txz.ico",     true },
        { L".zst",   L"WinZ Zstandard Archive",   L"zst.ico",     true },
        { L".zstd",  L"WinZ Zstandard Archive",   L"zst.ico",     true },
        { L".tzst",  L"WinZ TAR.ZST Archive",     L"tzst.ico",    true },
        { L".lz",    L"WinZ LZIP Archive",        L"lz.ico",      true },
        { L".lzma",  L"WinZ LZMA Archive",        L"lzma.ico",    true },
        { L".lzh",   L"WinZ LZH Archive",         L"lzh.ico",     true },
        { L".lha",   L"WinZ LHA Archive",         L"lzh.ico",     true },
        { L".arj",   L"WinZ ARJ Archive",         L"arj.ico",     true },
        { L".ace",   L"WinZ ACE Archive",         L"ace.ico",     true },
        { L".cab",   L"WinZ CAB Archive",         L"cab.ico",     true },
        { L".jar",   L"Java JAR Archive",         L"jar.ico",     false },
        { L".war",   L"Java WAR Archive",         L"war.ico",     false },
        { L".ear",   L"Java EAR Archive",         L"ear.ico",     false },
        { L".apk",   L"Android APK Package",      L"apk.ico",     false },
        { L".aab",   L"Android App Bundle",       L"aab.ico",     false },
        { L".ipa",   L"iOS IPA Package",          L"ipa.ico",     false },
        { L".deb",   L"Debian DEB Package",       L"deb.ico",     true },
        { L".rpm",   L"Linux RPM Package",        L"rpm.ico",     true },
        { L".msi",   L"Windows MSI Installer",    L"msi.ico",     false },
        { L".msix",  L"Windows MSIX Package",     L"msix.ico",    false },
        { L".appx",  L"Windows APPX Package",     L"appx.ico",    false },
        { L".exe",   L"Self-Extracting Archive",  L"sfx.ico",     false },
        { L".001",   L"Split Archive (.001)",     L"split.ico",   true },
        { L".002",   L"Split Archive (.002)",     L"split.ico",   false },
        { L".z01",   L"Split ZIP (.z01)",         L"zip.ico",     false },
        { L".z02",   L"Split ZIP (.z02)",         L"zip.ico",     false },
        { L".iso",   L"WinZ ISO Disc Image",      L"iso.ico",     true },
        { L".img",   L"WinZ IMG Disc Image",      L"img.ico",     true },
        { L".ima",   L"WinZ IMA Disc Image",      L"ima.ico",     false },
        { L".bin",   L"Binary Disc Image",        L"bin.ico",     false },
        { L".cue",   L"Disc Cue Sheet",           L"cue.ico",     false },
        { L".nrg",   L"Nero NRG Disc Image",      L"nrg.ico",     true },
        { L".mdf",   L"Alcohol MDF Disc Image",   L"mdf.ico",     false },
        { L".mds",   L"Disc Descriptor MDS",      L"mds.ico",     false },
        { L".ccd",   L"CloneCD Image",            L"ccd.ico",     false },
        { L".sub",   L"Subchannel Data SUB",      L"sub.ico",     false },
        { L".dmg",   L"Apple DMG Disk Image",     L"dmg.ico",     true },
        { L".toast", L"Toast Disk Image",         L"toast.ico",   false },
        { L".cdr",   L"Optical Disc Image CDR",   L"cdr.ico",     false },
        { L".udf",   L"UDF Disc Image",           L"udf.ico",     false },
        { L".wim",   L"Windows WIM Image",        L"wim.ico",     true },
        { L".esd",   L"Windows ESD Image",        L"esd.ico",     true },
        { L".swm",   L"Split WIM Image",          L"swm.ico",     true },
        { L".vhd",   L"Virtual Hard Disk VHD",    L"vhd.ico",     false },
        { L".vhdx",  L"Virtual Hard Disk VHDX",   L"vhdx.ico",    false },
        { L".vmdk",  L"VMware Disk VMDK",         L"vmdk.ico",    false },
        { L".vdi",   L"VirtualBox Disk VDI",      L"vdi.ico",     false },
        { L".qcow",  L"QEMU Disk QCOW",           L"qcow.ico",    false },
        { L".qcow2", L"QEMU Disk QCOW2",          L"qcow2.ico",   false },
        { L".ova",   L"Virtual Appliance OVA",    L"ova.ico",     true },
        { L".ovf",   L"Virtual Descriptor OVF",   L"ovf.ico",     false },
    };
    return fmts;
}

inline bool IsArchiveExt(const std::wstring& path) {
    auto dot = path.find_last_of(L'.');
    if (dot == std::wstring::npos) return false;
    std::wstring ext = path.substr(dot);
    std::transform(ext.begin(), ext.end(), ext.begin(), ::towlower);
    for (const auto& f : GetAllFormats()) {
        if (ext == f.ext) return true;
    }
    return false;
}

} // namespace winz
