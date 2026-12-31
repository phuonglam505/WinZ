use std::ffi::OsStr;
use std::os::windows::ffi::OsStrExt;
use std::path::Path;
use std::process::Command;

use windows_sys::Win32::System::Registry::*;
use windows_sys::Win32::UI::Shell::{SHChangeNotify, SHCNE_ASSOCCHANGED, SHCNF_IDLIST};

use crate::formats::{get_icons_dir, ALL_FORMATS};
use crate::i18n::tr;
use crate::settings::ContextMenuStyle;

const WIN11_CLASSIC_CLSID: &str = r"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";

fn to_wide(s: &str) -> Vec<u16> {
    OsStr::new(s).encode_wide().chain(std::iter::once(0)).collect()
}

fn reg_set_sz(subkey: &str, name: &str, value: &str) {
    let key_w = to_wide(subkey);
    let mut hkey: HKEY = std::ptr::null_mut();
    unsafe {
        if RegCreateKeyW(HKEY_CURRENT_USER, key_w.as_ptr(), &mut hkey) == 0 {
            let name_w = to_wide(name);
            let val_w = to_wide(value);
            RegSetValueExW(hkey, name_w.as_ptr(), 0, REG_SZ, val_w.as_ptr() as *const u8, (val_w.len() * 2) as u32);
            RegCloseKey(hkey);
        }
    }
}

fn reg_set_dword(subkey: &str, name: &str, value: u32) {
    let key_w = to_wide(subkey);
    let mut hkey: HKEY = std::ptr::null_mut();
    unsafe {
        if RegCreateKeyW(HKEY_CURRENT_USER, key_w.as_ptr(), &mut hkey) == 0 {
            let name_w = to_wide(name);
            RegSetValueExW(hkey, name_w.as_ptr(), 0, REG_DWORD, &value as *const u32 as *const u8, 4);
            RegCloseKey(hkey);
        }
    }
}

fn reg_delete_tree(subkey: &str) {
    let key_w = to_wide(subkey);
    unsafe {
        RegDeleteTreeW(HKEY_CURRENT_USER, key_w.as_ptr());
    }
}

fn reg_key_exists(subkey: &str) -> bool {
    let key_w = to_wide(subkey);
    let mut hkey: HKEY = std::ptr::null_mut();
    unsafe {
        if RegOpenKeyExW(HKEY_CURRENT_USER, key_w.as_ptr(), 0, KEY_READ, &mut hkey) == 0 {
            RegCloseKey(hkey);
            true
        } else {
            false
        }
    }
}

pub fn is_win11_classic_menu_active() -> bool {
    reg_key_exists(&format!(r"{}\InprocServer32", WIN11_CLASSIC_CLSID))
}

pub fn set_win11_classic_menu(enable: bool) {
    if enable {
        reg_set_sz(&format!(r"{}\InprocServer32", WIN11_CLASSIC_CLSID), "", "");
    } else {
        reg_delete_tree(WIN11_CLASSIC_CLSID);
    }
}

pub fn restart_explorer() {
    let _ = Command::new("taskkill").args(["/F", "/IM", "explorer.exe"]).status();
    let _ = Command::new("explorer.exe").spawn();
}

pub fn refresh_shell_icons() {
    unsafe {
        SHChangeNotify(SHCNE_ASSOCCHANGED as i32, SHCNF_IDLIST, std::ptr::null(), std::ptr::null());
    }
}

pub fn register_associations(
    selected_exts: &[String],
    lang: &str,
    enable_menu: bool,
    style: ContextMenuStyle,
    win11_classic: Option<bool>,
    custom_exe: Option<&Path>,
) -> usize {
    let exe_path = custom_exe
        .map(|p| p.to_path_buf())
        .or_else(|| std::env::current_exe().ok())
        .unwrap_or_else(|| Path::new("WinZ.exe").to_path_buf());
    let exe_str = exe_path.to_string_lossy().into_owned();

    let icons_dir = get_icons_dir();
    let app_ico = icons_dir.join("WinZ.ico");
    let app_ico_str = if app_ico.exists() {
        app_ico.to_string_lossy().into_owned()
    } else {
        exe_str.clone()
    };

    reg_set_sz(r"Software\WinZ\Capabilities", "ApplicationName", "WinZ");
    reg_set_sz(r"Software\WinZ\Capabilities", "ApplicationDescription", "WinZ — Trình nén & giải nén lõi 7-Zip.");
    reg_set_sz(r"Software\RegisteredApplications", "WinZ", r"Software\WinZ\Capabilities");

    reg_set_sz(r"Software\Classes\Applications\WinZ.exe", "FriendlyAppName", "WinZ");
    reg_set_sz(r"Software\Classes\Applications\WinZ.exe\DefaultIcon", "", &format!("\"{}\",0", app_ico_str));
    reg_set_sz(r"Software\Classes\Applications\WinZ.exe\shell\open\command", "", &format!("\"{}\" \"%1\"", exe_str));

    let mut count = 0;
    for fmt in ALL_FORMATS {
        let ext = fmt.extension;
        let prog_id = format!("WinZ.Archive.{}", ext.trim_start_matches('.'));
        let is_selected = selected_exts.iter().any(|s| s.eq_ignore_ascii_case(ext));

        if is_selected {
            let ico_path = icons_dir.join(fmt.icon_file);
            let ico_str = if ico_path.exists() { ico_path.to_string_lossy().into_owned() } else { app_ico_str.clone() };

            reg_delete_tree(&format!(r"Software\Classes\{}\shell", prog_id));
            reg_set_sz(&format!(r"Software\Classes\{}", prog_id), "", fmt.description);
            reg_set_sz(&format!(r"Software\Classes\{}\DefaultIcon", prog_id), "", &format!("\"{}\",0", ico_str));
            reg_set_sz(&format!(r"Software\Classes\{}\shell\open\command", prog_id), "", &format!("\"{}\" \"%1\"", exe_str));

            reg_set_sz(&format!(r"Software\Classes\{}", ext), "", &prog_id);
            reg_set_sz(&format!(r"Software\Classes\{}\OpenWithProgids", ext), &prog_id, "");
            reg_set_sz(r"Software\WinZ\Capabilities\FileAssociations", ext, &prog_id);
            count += 1;
        } else {
            reg_delete_tree(&format!(r"Software\Classes\{}", prog_id));
        }
    }

    unregister_context_menus();
    if enable_menu {
        register_unified_context_menu(&exe_str, &app_ico_str, lang, style);
    }

    if let Some(w11) = win11_classic {
        set_win11_classic_menu(w11);
    }

    refresh_shell_icons();
    count
}

fn add_sub_cmd(root: &str, name: &str, label: &str, icon: &str, command: &str, sep_before: bool) {
    let sub = format!(r"{}\shell\{}", root, name);
    reg_set_sz(&sub, "MUIVerb", label);
    reg_set_sz(&sub, "Icon", &format!("\"{}\",0", icon));
    if sep_before {
        reg_set_dword(&sub, "CommandFlags", 0x20);
    }
    reg_set_sz(&format!(r"{}\command", sub), "", command);
}

fn register_unified_context_menu(exe: &str, icon: &str, lang: &str, style: ContextMenuStyle) {
    match style {
        ContextMenuStyle::Cascading => {
            let file_root = r"Software\Classes\*\shell\WinZ_Menu";
            reg_set_sz(file_root, "MUIVerb", "WinZ");
            reg_set_sz(file_root, "Icon", &format!("\"{}\",0", icon));
            reg_set_sz(file_root, "SubCommands", "");

            add_sub_cmd(file_root, "01_Open", tr(lang, "ctx_open"), icon, &format!("\"{}\" \"%1\"", exe), false);
            add_sub_cmd(file_root, "02_ExtractHere", tr(lang, "ctx_extract_here"), icon, &format!("\"{}\" --extract-here \"%1\"", exe), false);
            add_sub_cmd(file_root, "03_ExtractFolder", tr(lang, "ctx_extract_dir"), icon, &format!("\"{}\" --extract-folder \"%1\"", exe), false);
            add_sub_cmd(file_root, "04_ExtractFiles", tr(lang, "ctx_extract"), icon, &format!("\"{}\" --extract \"%1\"", exe), false);
            add_sub_cmd(file_root, "05_Test", tr(lang, "ctx_test"), icon, &format!("\"{}\" --test \"%1\"", exe), false);
            add_sub_cmd(file_root, "06_AddArchive", tr(lang, "ctx_add"), icon, &format!("\"{}\" --add \"%1\"", exe), true);
            add_sub_cmd(file_root, "07_Quick7z", tr(lang, "ctx_quick_7z"), icon, &format!("\"{}\" --quick-7z \"%1\"", exe), false);
            add_sub_cmd(file_root, "08_QuickZip", tr(lang, "ctx_quick_zip"), icon, &format!("\"{}\" --quick-zip \"%1\"", exe), false);

            let dir_root = r"Software\Classes\Directory\shell\WinZ_Menu";
            reg_set_sz(dir_root, "MUIVerb", "WinZ");
            reg_set_sz(dir_root, "Icon", &format!("\"{}\",0", icon));
            reg_set_sz(dir_root, "SubCommands", "");

            add_sub_cmd(dir_root, "01_AddArchive", tr(lang, "ctx_add"), icon, &format!("\"{}\" --add \"%1\"", exe), false);
            add_sub_cmd(dir_root, "02_Quick7z", tr(lang, "ctx_quick_7z"), icon, &format!("\"{}\" --quick-7z \"%1\"", exe), false);
            add_sub_cmd(dir_root, "03_QuickZip", tr(lang, "ctx_quick_zip"), icon, &format!("\"{}\" --quick-zip \"%1\"", exe), false);
        }
        ContextMenuStyle::Flat => {
            for (k, lbl, arg) in [
                ("WinZ_ExtractHere", tr(lang, "ctx_extract_here"), "--extract-here"),
                ("WinZ_ExtractFolder", tr(lang, "ctx_extract_dir"), "--extract-folder"),
                ("WinZ_AddArchive", tr(lang, "ctx_add"), "--add"),
                ("WinZ_Quick7z", tr(lang, "ctx_quick_7z"), "--quick-7z"),
                ("WinZ_QuickZip", tr(lang, "ctx_quick_zip"), "--quick-zip"),
            ] {
                let p = format!(r"Software\Classes\*\shell\{}", k);
                reg_set_sz(&p, "", &format!("WinZ: {}", lbl));
                reg_set_sz(&p, "Icon", &format!("\"{}\",0", icon));
                reg_set_sz(&format!(r"{}\command", p), "", &format!("\"{}\" {} \"%1\"", exe, arg));
            }
            for (k, lbl, arg) in [
                ("WinZ_AddArchive", tr(lang, "ctx_add"), "--add"),
                ("WinZ_Quick7z", tr(lang, "ctx_quick_7z"), "--quick-7z"),
                ("WinZ_QuickZip", tr(lang, "ctx_quick_zip"), "--quick-zip"),
            ] {
                let p = format!(r"Software\Classes\Directory\shell\{}", k);
                reg_set_sz(&p, "", &format!("WinZ: {}", lbl));
                reg_set_sz(&p, "Icon", &format!("\"{}\",0", icon));
                reg_set_sz(&format!(r"{}\command", p), "", &format!("\"{}\" {} \"%1\"", exe, arg));
            }
        }
    }
}

pub fn unregister_context_menus() {
    for target in [r"Software\Classes\*\shell", r"Software\Classes\Directory\shell"] {
        for verb in ["WinZ_Menu", "WinZ_ExtractMenu", "WinZ_ExtractHere", "WinZ_ExtractFolder", "WinZ_ExtractFiles", "WinZ_AddArchive", "WinZ_Quick7z", "WinZ_QuickZip"] {
            reg_delete_tree(&format!(r"{}\{}", target, verb));
        }
    }
    for built_in in ["CompressedFolder", "ArchiveFolder", "Windows.IsoFile"] {
        for verb in ["WinZ_ExtractMenu", "WinZ_ExtractHere", "WinZ_ExtractFolder", "WinZ_ExtractFiles"] {
            reg_delete_tree(&format!(r"Software\Classes\{}\shell\{}", built_in, verb));
        }
    }
}

pub fn unregister_all() {
    for fmt in ALL_FORMATS {
        let prog_id = format!("WinZ.Archive.{}", fmt.extension.trim_start_matches('.'));
        reg_delete_tree(&format!(r"Software\Classes\{}", prog_id));
    }
    unregister_context_menus();
    reg_delete_tree(r"Software\Classes\Applications\WinZ.exe");
    reg_delete_tree(r"Software\WinZ");
    refresh_shell_icons();
}
