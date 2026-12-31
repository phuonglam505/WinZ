use std::path::{Component, Path, PathBuf};

/// Converts paths longer than 240 chars to Windows extended-length paths (`\\?\...`).
pub fn to_extended_path(path: &Path) -> PathBuf {
    let s = path.to_string_lossy();
    if s.starts_with(r"\\?\") || s.len() < 240 {
        return path.to_path_buf();
    }
    if let Some(rest) = s.strip_prefix(r"\\") {
        PathBuf::from(format!(r"\\?\UNC\{}", rest))
    } else {
        PathBuf::from(format!(r"\\?\{}", s))
    }
}

/// Validates an archive entry relative path against Zip Slip / Path Traversal attacks.
pub fn get_safe_extract_path(dest_root: &Path, entry_rel: &str) -> Result<PathBuf, String> {
    let trimmed = entry_rel.trim();
    if trimmed.is_empty() {
        return Err("Đường dẫn mục nén rỗng.".into());
    }

    let mut normalized = trimmed.replace('/', "\\");
    while let Some(rest) = normalized.strip_prefix(r".\") {
        normalized = rest.to_string();
    }

    if normalized.starts_with('\\') || normalized.contains(':') {
        return Err(format!("Chặn đường dẫn tuyệt đối hoặc ổ đĩa không an toàn: {}", entry_rel));
    }

    let rel_path = Path::new(&normalized);
    let mut depth: i32 = 0;
    for comp in rel_path.components() {
        match comp {
            Component::Prefix(_) | Component::RootDir => {
                return Err(format!("Chặn đường dẫn gốc không an toàn: {}", entry_rel));
            }
            Component::ParentDir => {
                depth -= 1;
                if depth < 0 {
                    return Err(format!("Phát hiện tấn công vượt thư mục (Zip Slip): {}", entry_rel));
                }
            }
            Component::Normal(_) => depth += 1,
            Component::CurDir => {}
        }
    }

    let combined = dest_root.join(rel_path);
    Ok(to_extended_path(&combined))
}

/// Rejects archive entries flagged as symbolic links (`L` attribute).
pub fn validate_not_symlink(entry_path: &str, attributes: &str) -> Result<(), String> {
    if attributes.contains('L') || attributes.contains('l') {
        return Err(format!("Chặn liên kết mềm (symlink) tiềm ẩn nguy cơ bảo mật: {}", entry_path));
    }
    Ok(())
}

/// Suggests a clean archive base name for single or multi-selected files/folders.
pub fn suggest_archive_base_name(paths: &[PathBuf]) -> String {
    if paths.is_empty() {
        return "TepNen".into();
    }
    if paths.len() == 1 {
        let p = &paths[0];
        if p.is_dir() {
            if let Some(n) = p.file_name().and_then(|s| s.to_str()) {
                return n.to_string();
            }
        } else if let Some(stem) = p.file_stem().and_then(|s| s.to_str()) {
            if !stem.is_empty() {
                return stem.to_string();
            }
        }
        return "TepNen".into();
    }

    if let Some(parent) = paths[0].parent() {
        if let Some(name) = parent.file_name().and_then(|s| s.to_str()) {
            let clean = name.trim_end_matches(['\\', ':']);
            if clean.len() > 1 {
                return clean.to_string();
            }
        }
    }
    "TepNen".into()
}
