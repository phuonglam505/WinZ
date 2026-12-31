use std::fs::{self, OpenOptions};
use std::os::windows::fs::OpenOptionsExt;
use std::path::{Path, PathBuf};

use winz_core::security::{get_safe_extract_path, suggest_archive_base_name, to_extended_path, validate_not_symlink};
use winz_core::sevenzip::{add_to_archive, extract_archive, list_archive, read_entry_for_preview, AddOptions, ExtractOptions, OverwriteMode, TaskControl};

#[test]
fn test_zip_slip_and_symlink_protection() {
    for bad in ["../../Windows/System32/evil.dll", "a/b/../../../../evil.exe", r"C:\Windows\win.ini", r"\abs\path.txt"] {
        assert!(get_safe_extract_path(Path::new(r"C:\Temp\Dest"), bad).is_err(), "Should block {bad}");
    }
    assert!(get_safe_extract_path(Path::new(r"C:\Temp\Dest"), "en_office_2016/setup.exe").is_ok());
    assert!(validate_not_symlink("evil_link", "L").is_err());
}

#[test]
fn test_long_path_and_unicode_naming() {
    let deep = PathBuf::from(format!(r"C:\Temp\{}file.txt", r"sub\".repeat(70)));
    assert!(deep.to_string_lossy().len() > 260);
    assert!(to_extended_path(&deep).to_string_lossy().starts_with(r"\\?\"));

    let name = suggest_archive_base_name(&[
        PathBuf::from(r"D:\Dự Án Tiếng Việt 2026\a.txt"),
        PathBuf::from(r"D:\Dự Án Tiếng Việt 2026\b.txt"),
    ]);
    assert_eq!(name, "Dự Án Tiếng Việt 2026");
}

#[test]
fn test_vietnamese_e2e_locked_and_cancel() {
    let tmp = std::env::temp_dir().join(format!("winz_rust_test_{}", std::process::id()));
    let _ = fs::remove_dir_all(&tmp);
    let vn_dir = tmp.join("Tài liệu tiếng Việt");
    fs::create_dir_all(&vn_dir).unwrap();
    let vn_file = vn_dir.join("Báo cáo tổng hợp 2026 — Đặng Phương Lâm.txt");
    fs::write(&vn_file, "Xin chào WinZ Rust v3.0.0!").unwrap();

    let arc = tmp.join("Tài liệu nén.7z");
    let ctrl = TaskControl::new();
    let res = add_to_archive(&AddOptions {
        archive_path: arc.clone(),
        sources: vec![vn_dir.clone()],
        format: "7z".into(),
        level: 5,
        split_volume: None,
        password: None,
        encrypt_headers: false,
        solid: true,
        delete_after: false,
    }, &ctrl, |_| {});
    assert!(res.success, "Add failed: {}", res.error);

    let (entries, summary) = list_archive(&arc, None).unwrap();
    assert_eq!(summary.file_count, 1);
    let vn_entry = entries.iter().find(|e| e.name.contains("Báo cáo tổng hợp")).expect("Vietnamese entry missing");

    let preview = read_entry_for_preview(&arc, &vn_entry.full_path, None, 65536).expect("Preview failed");
    assert_eq!(String::from_utf8_lossy(&preview).trim(), "Xin chào WinZ Rust v3.0.0!");

    let out_dir = tmp.join("Giải nén");
    let ext_res = extract_archive(&ExtractOptions {
        archive_path: arc.clone(),
        output_dir: out_dir.clone(),
        specific_entries: vec![],
        keep_full_paths: true,
        overwrite: OverwriteMode::OverwriteAll,
        password: None,
        expected_bytes: 0,
    }, &ctrl, |_| {});
    assert!(ext_res.success, "Extract failed: {}", ext_res.error);
    assert!(out_dir.join("Tài liệu tiếng Việt").join("Báo cáo tổng hợp 2026 — Đặng Phương Lâm.txt").exists());

    // Locked file (share_mode = 0 with non-empty data)
    let locked_path = tmp.join("locked.bin");
    let mut lock_guard = OpenOptions::new().create(true).write(true).share_mode(0).open(&locked_path).unwrap();
    std::io::Write::write_all(&mut lock_guard, &[42u8; 1024]).unwrap();
    std::io::Write::flush(&mut lock_guard).unwrap();
    let locked_res = add_to_archive(&AddOptions {
        archive_path: tmp.join("locked.7z"),
        sources: vec![locked_path],
        format: "7z".into(),
        level: 1,
        split_volume: None,
        password: None,
        encrypt_headers: false,
        solid: false,
        delete_after: false,
    }, &ctrl, |_| {});
    assert!(!locked_res.success || locked_res.exit_code != 0);
    drop(lock_guard);

    // Pre-cancelled task
    let cancel_ctrl = TaskControl::new();
    cancel_ctrl.cancel();
    let cancel_res = add_to_archive(&AddOptions {
        archive_path: tmp.join("cancel.7z"),
        sources: vec![vn_dir],
        format: "7z".into(),
        level: 1,
        split_volume: None,
        password: None,
        encrypt_headers: false,
        solid: false,
        delete_after: false,
    }, &cancel_ctrl, |_| {});
    assert!(!cancel_res.success);

    let _ = fs::remove_dir_all(&tmp);
}
