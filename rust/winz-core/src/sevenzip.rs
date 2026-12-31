use std::fs;
use std::io::Read;
use std::os::windows::io::AsRawHandle;
use std::os::windows::process::CommandExt;
use std::path::{Path, PathBuf};
use std::process::{Command, Stdio};
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};

use crate::security::{get_safe_extract_path, to_extended_path, validate_not_symlink};

const CREATE_NO_WINDOW: u32 = 0x08000000;

#[link(name = "ntdll")]
extern "system" {
    fn NtSuspendProcess(handle: *mut core::ffi::c_void) -> i32;
    fn NtResumeProcess(handle: *mut core::ffi::c_void) -> i32;
}

#[derive(Debug, Clone)]
pub struct ArchiveEntry {
    pub full_path: String,
    pub name: String,
    pub dir_path: String,
    pub is_dir: bool,
    pub size: u64,
    pub packed_size: u64,
    pub modified: String,
    pub attributes: String,
    pub crc32: String,
    pub method: String,
    pub encrypted: bool,
}

#[derive(Debug, Clone, Default)]
pub struct ArchiveSummary {
    pub file_path: String,
    pub archive_type: String,
    pub physical_size: u64,
    pub method: String,
    pub solid: bool,
    pub file_count: usize,
    pub folder_count: usize,
    pub total_uncompressed: u64,
    pub total_compressed: u64,
    pub has_encrypted: bool,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum OverwriteMode {
    OverwriteAll,
    SkipExisting,
    RenameExtracted,
    RenameExisting,
}

#[derive(Debug, Clone)]
pub struct AddOptions {
    pub archive_path: PathBuf,
    pub sources: Vec<PathBuf>,
    pub format: String,
    pub level: u8,
    pub split_volume: Option<String>,
    pub password: Option<String>,
    pub encrypt_headers: bool,
    pub solid: bool,
    pub delete_after: bool,
}

#[derive(Debug, Clone)]
pub struct ExtractOptions {
    pub archive_path: PathBuf,
    pub output_dir: PathBuf,
    pub specific_entries: Vec<String>,
    pub keep_full_paths: bool,
    pub overwrite: OverwriteMode,
    pub password: Option<String>,
    pub expected_bytes: u64,
}

#[derive(Debug, Clone)]
pub struct TransferProgress {
    pub percent: Option<f32>,
    pub status: String,
    pub speed_mbps: f64,
    pub eta_secs: Option<u64>,
}

#[derive(Debug, Clone)]
pub struct OperationResult {
    pub success: bool,
    pub exit_code: i32,
    pub error: String,
}

#[derive(Clone, Default)]
pub struct TaskControl {
    pub cancelled: Arc<AtomicBool>,
    pub paused: Arc<AtomicBool>,
    active_handle: Arc<Mutex<Option<usize>>>,
}

impl TaskControl {
    pub fn new() -> Self {
        Self::default()
    }

    pub fn cancel(&self) {
        self.cancelled.store(true, Ordering::SeqCst);
        if self.paused.load(Ordering::SeqCst) {
            self.toggle_pause();
        }
    }

    pub fn toggle_pause(&self) -> bool {
        let guard = self.active_handle.lock().unwrap();
        if let Some(raw) = *guard {
            let handle = raw as *mut core::ffi::c_void;
            let now_paused = !self.paused.load(Ordering::SeqCst);
            unsafe {
                if now_paused {
                    NtSuspendProcess(handle);
                } else {
                    NtResumeProcess(handle);
                }
            }
            self.paused.store(now_paused, Ordering::SeqCst);
            return now_paused;
        }
        false
    }

    fn set_handle(&self, h: Option<usize>) {
        *self.active_handle.lock().unwrap() = h;
    }
}

pub fn find_7z_exe() -> Option<PathBuf> {
    if let Ok(exe) = std::env::current_exe() {
        if let Some(dir) = exe.parent() {
            for rel in ["7z\\7z.exe", "7z.exe"] {
                let c = dir.join(rel);
                if c.exists() {
                    return Some(c);
                }
            }
        }
    }
    for fixed in [r"C:\Program Files\7-Zip\7z.exe", r"C:\Program Files (x86)\7-Zip\7z.exe"] {
        let p = PathBuf::from(fixed);
        if p.exists() {
            return Some(p);
        }
    }
    None
}

pub fn format_size(bytes: u64) -> String {
    const UNITS: [&str; 5] = ["B", "KB", "MB", "GB", "TB"];
    let mut val = bytes as f64;
    let mut u = 0;
    while val >= 1024.0 && u < UNITS.len() - 1 {
        val /= 1024.0;
        u += 1;
    }
    if u == 0 {
        format!("{} B", bytes)
    } else {
        format!("{:.1} {}", val, UNITS[u])
    }
}

pub fn list_archive(archive_path: &Path, password: Option<&str>) -> Result<(Vec<ArchiveEntry>, ArchiveSummary), String> {
    let exe = find_7z_exe().ok_or_else(|| "Không tìm thấy lõi 7-Zip (7z.exe).".to_string())?;
    let mut cmd = Command::new(exe);
    cmd.creation_flags(CREATE_NO_WINDOW)
        .args(["l", "-slt", "-sccUTF-8", "-y"])
        .arg(match password {
            Some(p) if !p.is_empty() => format!("-p{}", p),
            _ => "-p".to_string(),
        })
        .arg("--")
        .arg(to_extended_path(archive_path));

    let out = cmd.output().map_err(|e| e.to_string())?;
    let stdout = String::from_utf8_lossy(&out.stdout).into_owned();
    let stderr = String::from_utf8_lossy(&out.stderr).into_owned();

    if stderr.to_ascii_lowercase().contains("wrong password")
        || stdout.to_ascii_lowercase().contains("wrong password")
        || stderr.to_ascii_lowercase().contains("encrypted archive")
    {
        return Err("WRONG_PASSWORD".into());
    }

    if !out.status.success() && stdout.trim().is_empty() {
        return Err(if stderr.trim().is_empty() {
            format!("7-Zip mã lỗi {:?}", out.status.code())
        } else {
            stderr.trim().to_string()
        });
    }

    Ok(parse_slt_output(archive_path, &stdout))
}

pub fn read_entry_for_preview(archive_path: &Path, entry_full_path: &str, password: Option<&str>, max_bytes: usize) -> Option<Vec<u8>> {
    let exe = find_7z_exe()?;
    let mut child = Command::new(exe)
        .creation_flags(CREATE_NO_WINDOW)
        .args(["e", "-so", "-sccUTF-8", "-y"])
        .arg(match password {
            Some(p) if !p.is_empty() => format!("-p{}", p),
            _ => "-p".to_string(),
        })
        .arg("--")
        .arg(to_extended_path(archive_path))
        .arg(entry_full_path)
        .stdout(Stdio::piped())
        .stderr(Stdio::null())
        .spawn()
        .ok()?;

    let mut buf = Vec::new();
    if let Some(mut stdout) = child.stdout.take() {
        let mut chunk = [0u8; 16384];
        while buf.len() < max_bytes {
            let to_read = chunk.len().min(max_bytes - buf.len());
            match stdout.read(&mut chunk[..to_read]) {
                Ok(0) | Err(_) => break,
                Ok(n) => buf.extend_from_slice(&chunk[..n]),
            }
        }
    }
    let _ = child.kill();
    let _ = child.wait();
    if buf.is_empty() { None } else { Some(buf) }
}

pub fn add_to_archive<F>(opts: &AddOptions, ctrl: &TaskControl, mut on_progress: F) -> OperationResult
where
    F: FnMut(TransferProgress),
{
    let exe = match find_7z_exe() {
        Some(e) => e,
        None => return OperationResult { success: false, exit_code: -1, error: "Không tìm thấy 7z.exe".into() },
    };

    let total_bytes = estimate_sources_bytes(&opts.sources);
    let mut args = vec![
        "a".to_string(),
        format!("-t{}", opts.format),
        format!("-mx={}", opts.level),
        "-sccUTF-8".to_string(),
        "-bsp1".to_string(),
        "-y".to_string(),
    ];

    if opts.format.eq_ignore_ascii_case("7z") {
        args.push(if opts.solid { "-ms=on" } else { "-ms=off" }.to_string());
    }
    if let Some(v) = &opts.split_volume {
        if !v.trim().is_empty() {
            args.push(format!("-v{}", v.trim()));
        }
    }
    if let Some(p) = &opts.password {
        if !p.is_empty() {
            args.push(format!("-p{}", p));
            if opts.encrypt_headers && opts.format.eq_ignore_ascii_case("7z") {
                args.push("-mhe=on".to_string());
            }
        }
    }
    if opts.delete_after {
        args.push("-sdel".to_string());
    }
    args.push("--".to_string());
    args.push(to_extended_path(&opts.archive_path).to_string_lossy().into_owned());
    for s in &opts.sources {
        args.push(to_extended_path(s).to_string_lossy().into_owned());
    }

    run_with_progress(&exe, &args, total_bytes, ctrl, &mut on_progress)
}

pub fn extract_archive<F>(opts: &ExtractOptions, ctrl: &TaskControl, mut on_progress: F) -> OperationResult
where
    F: FnMut(TransferProgress),
{
    let exe = match find_7z_exe() {
        Some(e) => e,
        None => return OperationResult { success: false, exit_code: -1, error: "Không tìm thấy 7z.exe".into() },
    };

    let mut total_bytes = opts.expected_bytes;
    if opts.specific_entries.is_empty() {
        if let Ok((entries, summary)) = list_archive(&opts.archive_path, opts.password.as_deref()) {
            for e in &entries {
                if let Err(err) = get_safe_extract_path(&opts.output_dir, &e.full_path) {
                    return OperationResult { success: false, exit_code: -1, error: err };
                }
                if let Err(err) = validate_not_symlink(&e.full_path, &e.attributes) {
                    return OperationResult { success: false, exit_code: -1, error: err };
                }
            }
            if total_bytes == 0 {
                total_bytes = if summary.total_uncompressed > 0 {
                    summary.total_uncompressed
                } else {
                    summary.physical_size
                };
            }
        }
    } else {
        for e in &opts.specific_entries {
            if let Err(err) = get_safe_extract_path(&opts.output_dir, e) {
                return OperationResult { success: false, exit_code: -1, error: err };
            }
        }
    }

    if total_bytes == 0 {
        total_bytes = fs::metadata(&opts.archive_path).map(|m| m.len()).unwrap_or(0);
    }

    let safe_dest = to_extended_path(&opts.output_dir);
    let _ = fs::create_dir_all(&safe_dest);

    let ao = match opts.overwrite {
        OverwriteMode::OverwriteAll => "-aoa",
        OverwriteMode::SkipExisting => "-aos",
        OverwriteMode::RenameExtracted => "-aou",
        OverwriteMode::RenameExisting => "-aot",
    };

    let mut args = vec![
        if opts.keep_full_paths { "x" } else { "e" }.to_string(),
        format!("-o{}", safe_dest.to_string_lossy()),
        ao.to_string(),
        "-sccUTF-8".to_string(),
        "-bsp1".to_string(),
        "-y".to_string(),
        match &opts.password {
            Some(p) if !p.is_empty() => format!("-p{}", p),
            _ => "-p".to_string(),
        },
        "--".to_string(),
        to_extended_path(&opts.archive_path).to_string_lossy().into_owned(),
    ];
    for e in &opts.specific_entries {
        args.push(e.clone());
    }

    run_with_progress(&exe, &args, total_bytes, ctrl, &mut on_progress)
}

pub fn test_archive<F>(archive_path: &Path, password: Option<&str>, ctrl: &TaskControl, mut on_progress: F) -> OperationResult
where
    F: FnMut(TransferProgress),
{
    let exe = match find_7z_exe() {
        Some(e) => e,
        None => return OperationResult { success: false, exit_code: -1, error: "Không tìm thấy 7z.exe".into() },
    };
    let size = fs::metadata(archive_path).map(|m| m.len()).unwrap_or(0);
    let args = vec![
        "t".to_string(),
        "-sccUTF-8".to_string(),
        "-bsp1".to_string(),
        "-y".to_string(),
        match password {
            Some(p) if !p.is_empty() => format!("-p{}", p),
            _ => "-p".to_string(),
        },
        "--".to_string(),
        to_extended_path(archive_path).to_string_lossy().into_owned(),
    ];
    run_with_progress(&exe, &args, size, ctrl, &mut on_progress)
}

pub fn delete_from_archive<F>(archive_path: &Path, entries: &[String], password: Option<&str>, ctrl: &TaskControl, mut on_progress: F) -> OperationResult
where
    F: FnMut(TransferProgress),
{
    let exe = match find_7z_exe() {
        Some(e) => e,
        None => return OperationResult { success: false, exit_code: -1, error: "Không tìm thấy 7z.exe".into() },
    };
    let mut args = vec![
        "d".to_string(),
        "-sccUTF-8".to_string(),
        "-bsp1".to_string(),
        "-y".to_string(),
        match password {
            Some(p) if !p.is_empty() => format!("-p{}", p),
            _ => "-p".to_string(),
        },
        "--".to_string(),
        to_extended_path(archive_path).to_string_lossy().into_owned(),
    ];
    args.extend(entries.iter().cloned());
    run_with_progress(&exe, &args, 0, ctrl, &mut on_progress)
}

fn run_with_progress<F>(exe: &Path, args: &[String], total_bytes: u64, ctrl: &TaskControl, on_progress: &mut F) -> OperationResult
where
    F: FnMut(TransferProgress),
{
    if ctrl.cancelled.load(Ordering::SeqCst) {
        return OperationResult { success: false, exit_code: -1, error: "Thao tác đã bị hủy.".into() };
    }

    let mut child = match Command::new(exe)
        .creation_flags(CREATE_NO_WINDOW)
        .args(args)
        .stdout(Stdio::piped())
        .stderr(Stdio::piped())
        .spawn()
    {
        Ok(c) => c,
        Err(e) => return OperationResult { success: false, exit_code: -1, error: e.to_string() },
    };

    ctrl.set_handle(Some(child.as_raw_handle() as usize));
    let started = Instant::now();

    let mut stderr_handle = child.stderr.take();
    let stderr_thread = std::thread::spawn(move || {
        let mut s = String::new();
        if let Some(ref mut err) = stderr_handle {
            let _ = err.read_to_string(&mut s);
        }
        s
    });

    if let Some(mut stdout) = child.stdout.take() {
        let mut buf = [0u8; 256];
        let mut line = Vec::<u8>::new();
        loop {
            if ctrl.cancelled.load(Ordering::SeqCst) {
                let _ = child.kill();
                break;
            }
            match stdout.read(&mut buf) {
                Ok(0) | Err(_) => break,
                Ok(n) => {
                    for &b in &buf[..n] {
                        if b == b'\r' || b == b'\n' {
                            if !line.is_empty() {
                                let text = String::from_utf8_lossy(&line).trim().to_string();
                                line.clear();
                                emit_progress(&text, total_bytes, started.elapsed(), on_progress);
                            }
                        } else {
                            line.push(b);
                        }
                    }
                }
            }
        }
    }

    let status = child.wait();
    ctrl.set_handle(None);
    ctrl.paused.store(false, Ordering::SeqCst);

    let err_text = stderr_thread.join().unwrap_or_default().trim().to_string();
    if ctrl.cancelled.load(Ordering::SeqCst) {
        return OperationResult { success: false, exit_code: -1, error: "Thao tác đã bị hủy.".into() };
    }

    match status {
        Ok(st) if st.success() => {
            on_progress(TransferProgress { percent: Some(100.0), status: "Hoàn tất!".into(), speed_mbps: 0.0, eta_secs: Some(0) });
            OperationResult { success: true, exit_code: 0, error: String::new() }
        }
        Ok(st) => OperationResult {
            success: false,
            exit_code: st.code().unwrap_or(-1),
            error: if err_text.is_empty() { format!("7-Zip kết thúc với mã lỗi {:?}", st.code()) } else { err_text },
        },
        Err(e) => OperationResult { success: false, exit_code: -1, error: e.to_string() },
    }
}

fn emit_progress<F>(text: &str, total_bytes: u64, elapsed: Duration, on_progress: &mut F)
where
    F: FnMut(TransferProgress),
{
    if text.is_empty() {
        return;
    }
    if let Some(pct_idx) = text.find('%') {
        if let Ok(pct) = text[..pct_idx].trim().parse::<u32>() {
            let pct = pct.min(100);
            let rest = text[pct_idx + 1..].trim();
            let status = if rest.is_empty() { format!("Đang xử lý... {}%", pct) } else { rest.to_string() };
            let mut mbps = 0.0;
            let mut eta = None;
            let secs = elapsed.as_secs_f64();
            if total_bytes > 0 && secs > 0.2 {
                let done = (total_bytes as f64) * (pct as f64 / 100.0);
                mbps = (done / 1_048_576.0) / secs;
                if pct > 0 && pct < 100 && mbps > 0.01 {
                    let rem_mb = ((total_bytes as f64) - done) / 1_048_576.0;
                    eta = Some((rem_mb / mbps).max(0.0) as u64);
                }
            }
            on_progress(TransferProgress { percent: Some(pct as f32), status, speed_mbps: mbps, eta_secs: eta });
            return;
        }
    }
    if text.starts_with("Extracting ") || text.starts_with("Compressing ") || text.starts_with("Testing ") || text.starts_with("+ ") || text.starts_with("- ") {
        on_progress(TransferProgress { percent: None, status: text.to_string(), speed_mbps: 0.0, eta_secs: None });
    }
}

fn estimate_sources_bytes(paths: &[PathBuf]) -> u64 {
    fn walk(p: &Path, total: &mut u64) {
        if let Ok(meta) = fs::metadata(p) {
            if meta.is_file() {
                *total += meta.len();
            } else if meta.is_dir() {
                if let Ok(rd) = fs::read_dir(p) {
                    for entry in rd.flatten() {
                        walk(&entry.path(), total);
                    }
                }
            }
        }
    }
    let mut total = 0;
    for p in paths {
        walk(p, &mut total);
    }
    total
}

fn parse_slt_output(archive_path: &Path, stdout: &str) -> (Vec<ArchiveEntry>, ArchiveSummary) {
    let mut entries = Vec::new();
    let mut summary = ArchiveSummary {
        file_path: archive_path.to_string_lossy().into_owned(),
        ..Default::default()
    };

    let mut in_entries = false;
    let mut current: Option<ArchiveEntry> = None;

    let commit = |cur: &mut Option<ArchiveEntry>, entries: &mut Vec<ArchiveEntry>, summary: &mut ArchiveSummary| {
        if let Some(mut e) = cur.take() {
            let mut norm = e.full_path.replace('/', "\\").trim().to_string();
            while let Some(r) = norm.strip_prefix(r".\") {
                norm = r.to_string();
            }
            norm = norm.trim_matches('\\').to_string();
            if norm.is_empty() {
                return;
            }
            if let Some(idx) = norm.rfind('\\') {
                e.dir_path = norm[..idx].to_string();
                e.name = norm[idx + 1..].to_string();
            } else {
                e.dir_path.clear();
                e.name = norm.clone();
            }
            e.full_path = norm;

            if e.is_dir {
                summary.folder_count += 1;
            } else {
                summary.file_count += 1;
                summary.total_uncompressed += e.size;
                summary.total_compressed += e.packed_size;
            }
            if e.encrypted {
                summary.has_encrypted = true;
            }
            entries.push(e);
        }
    };

    for raw in stdout.lines() {
        let line = raw.trim_end();
        if line == "----------" {
            in_entries = true;
            continue;
        }
        if !in_entries {
            if let Some((k, v)) = line.split_once(" = ") {
                match k.trim() {
                    "Type" => summary.archive_type = v.trim().to_string(),
                    "Physical Size" => summary.physical_size = v.trim().parse().unwrap_or(0),
                    "Method" => summary.method = v.trim().to_string(),
                    "Solid" => summary.solid = v.trim() == "+",
                    _ => {}
                }
            }
            continue;
        }

        if line.trim().is_empty() {
            commit(&mut current, &mut entries, &mut summary);
            continue;
        }

        if let Some((k, v)) = line.split_once(" = ") {
            let k = k.trim();
            let v = v.trim();
            if k == "Path" {
                commit(&mut current, &mut entries, &mut summary);
                current = Some(ArchiveEntry {
                    full_path: v.to_string(),
                    name: String::new(),
                    dir_path: String::new(),
                    is_dir: false,
                    size: 0,
                    packed_size: 0,
                    modified: String::new(),
                    attributes: String::new(),
                    crc32: String::new(),
                    method: String::new(),
                    encrypted: false,
                });
                continue;
            }
            if let Some(ref mut e) = current {
                match k {
                    "Folder" => e.is_dir = v == "+",
                    "Size" => e.size = v.parse().unwrap_or(0),
                    "Packed Size" => e.packed_size = v.parse().unwrap_or(0),
                    "Modified" => e.modified = v.chars().take(16).collect(),
                    "Attributes" => {
                        e.attributes = v.to_string();
                        if v.contains('D') {
                            e.is_dir = true;
                        }
                    }
                    "CRC" => e.crc32 = v.to_string(),
                    "Method" => e.method = v.to_string(),
                    "Encrypted" => e.encrypted = v == "+",
                    _ => {}
                }
            }
        }
    }

    commit(&mut current, &mut entries, &mut summary);
    (entries, summary)
}
