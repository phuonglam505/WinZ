#![windows_subsystem = "windows"]

mod ui_theme;

use std::collections::BTreeSet;
use std::fs;
use std::path::{Path, PathBuf};
use std::process::Command;
use std::sync::mpsc::{self, Receiver};
use std::thread;

use eframe::egui::{self, Color32, RichText, Stroke, TextureHandle, Vec2};
use winz_core::formats::{find_by_extension, is_archive_path, ALL_FORMATS};
use winz_core::i18n::{tr, SUPPORTED_LANGUAGES};
use winz_core::security::suggest_archive_base_name;
use winz_core::settings::{AppSettings, ContextMenuStyle, ThemeMode};
use winz_core::sevenzip::{
    add_to_archive, delete_from_archive, extract_archive, find_7z_exe, format_size, list_archive,
    read_entry_for_preview, test_archive, AddOptions, ArchiveEntry, ArchiveSummary, ExtractOptions,
    OperationResult, OverwriteMode, TaskControl, TransferProgress,
};
use winz_core::shell::{is_win11_classic_menu_active, register_associations, restart_explorer, set_win11_classic_menu, unregister_all};
use winz_core::updater::{check_latest_release, download_and_launch_update, UpdateInfo, CURRENT_VERSION};

enum StartupMode {
    Normal(Option<PathBuf>),
    QuickCompress { format: String, sources: Vec<PathBuf> },
    QuickExtract { archive: PathBuf, to_subfolder: bool },
    ExtractDialog { archive: PathBuf },
    AddDialog { sources: Vec<PathBuf> },
    TestArchive { archive: PathBuf },
}

fn main() {
    let args: Vec<String> = std::env::args().skip(1).collect();
    let mut settings = AppSettings::load();

    // Instant headless CLI modes (0ms overhead, no GUI window needed!)
    if let Some(first) = args.first() {
        let cmd = first.to_ascii_lowercase();
        match cmd.as_str() {
            "--register-icons" | "--install" => {
                let enable_menu = !args.iter().any(|a| a.eq_ignore_ascii_case("--no-context-menu"));
                let style = if args.iter().any(|a| a.eq_ignore_ascii_case("--menu-flat")) {
                    ContextMenuStyle::Flat
                } else {
                    ContextMenuStyle::Cascading
                };
                let win11 = if args.iter().any(|a| a.eq_ignore_ascii_case("--win11-classic")) {
                    Some(true)
                } else if args.iter().any(|a| a.eq_ignore_ascii_case("--win11-modern")) {
                    Some(false)
                } else {
                    None
                };
                if let Some(lang_arg) = args.iter().find(|a| a.to_ascii_lowercase().starts_with("--lang=")) {
                    settings.language = lang_arg[7..].to_string();
                }
                settings.enable_context_menu = enable_menu;
                settings.menu_style = style;
                if let Some(w) = win11 { settings.win11_classic_menu = w; }
                settings.save();

                let exts: Vec<String> = ALL_FORMATS.iter().filter(|f| f.default_associate).map(|f| f.extension.to_string()).collect();
                register_associations(&exts, &settings.language, enable_menu, style, win11, None);
                return;
            }
            "--unregister-icons" | "--uninstall" => {
                unregister_all();
                return;
            }
            _ => {}
        }
    }

    let mode = parse_startup_mode(&args);
    let is_compact = matches!(mode, StartupMode::QuickCompress { .. } | StartupMode::QuickExtract { .. } | StartupMode::TestArchive { .. });
    let size = if is_compact { [520.0, 215.0] } else { [1120.0, 680.0] };

    let mut viewport = egui::ViewportBuilder::default()
        .with_inner_size(size)
        .with_min_inner_size(if is_compact { [440.0, 190.0] } else { [780.0, 480.0] })
        .with_title("WinZ")
        .with_drag_and_drop(true);

    if let Some(icon) = load_window_icon() {
        viewport = viewport.with_icon(icon);
    }

    let options = eframe::NativeOptions {
        viewport,
        ..Default::default()
    };

    let _ = eframe::run_native(
        "WinZ",
        options,
        Box::new(move |cc| {
            ui_theme::load_multilingual_fonts(&cc.egui_ctx, &settings.language, false);
            ui_theme::apply_fluent_theme(&cc.egui_ctx, settings.theme);
            Ok(Box::new(WinZApp::new(cc, settings, mode)))
        }),
    );
}

fn parse_startup_mode(args: &[String]) -> StartupMode {
    if args.is_empty() {
        return StartupMode::Normal(None);
    }
    match args[0].to_ascii_lowercase().as_str() {
        "--quick-7z" if args.len() >= 2 => StartupMode::QuickCompress {
            format: "7z".into(),
            sources: args[1..].iter().map(PathBuf::from).collect(),
        },
        "--quick-zip" if args.len() >= 2 => StartupMode::QuickCompress {
            format: "zip".into(),
            sources: args[1..].iter().map(PathBuf::from).collect(),
        },
        "--extract-here" if args.len() >= 2 => StartupMode::QuickExtract {
            archive: PathBuf::from(&args[1]),
            to_subfolder: false,
        },
        "--extract-folder" if args.len() >= 2 => StartupMode::QuickExtract {
            archive: PathBuf::from(&args[1]),
            to_subfolder: true,
        },
        "--extract" if args.len() >= 2 => StartupMode::ExtractDialog { archive: PathBuf::from(&args[1]) },
        "--add" if args.len() >= 2 => StartupMode::AddDialog { sources: args[1..].iter().map(PathBuf::from).collect() },
        "--test" if args.len() >= 2 => StartupMode::TestArchive { archive: PathBuf::from(&args[1]) },
        _ => StartupMode::Normal(Some(PathBuf::from(&args[0]))),
    }
}

fn load_window_icon() -> Option<egui::IconData> {
    let ico_path = winz_core::formats::get_icons_dir().join("WinZ.ico");
    let img = image::open(ico_path).ok()?.to_rgba8();
    let (w, h) = img.dimensions();
    Some(egui::IconData { rgba: img.into_raw(), width: w, height: h })
}

struct RowItem {
    is_up: bool,
    display_name: String,
    size_str: String,
    packed_str: String,
    ratio_str: String,
    type_str: String,
    modified_str: String,
    crc_str: String,
    archive_entry: Option<ArchiveEntry>,
    fs_path: Option<PathBuf>,
    is_dir: bool,
}

enum BgEvent {
    Progress(TransferProgress),
    Done(OperationResult),
    UpdateChecked(Result<UpdateInfo, String>),
    PreviewLoaded { name: String, bytes: Vec<u8>, is_image: bool },
}

struct ActiveJob {
    title: String,
    description: String,
    percent: f32,
    status: String,
    speed_mbps: f64,
    eta_secs: Option<u64>,
    ctrl: TaskControl,
    rx: Receiver<BgEvent>,
    close_app_on_done: bool,
    refresh_on_done: bool,
    open_folder_on_done: Option<PathBuf>,
}

struct AddDialogState {
    sources: Vec<PathBuf>,
    archive_path: String,
    format: String,
    level: u8,
    split: String,
    password: String,
    show_pwd: bool,
    encrypt_headers: bool,
    solid: bool,
    delete_after: bool,
    tab: usize,
}

struct ExtractDialogState {
    archive: PathBuf,
    specific: Vec<String>,
    dest: String,
    overwrite: OverwriteMode,
    keep_paths: bool,
    open_after: bool,
    password: String,
    expected_bytes: u64,
}

struct SettingsState {
    tab: usize,
    selected_exts: Vec<bool>,
    enable_menu: bool,
    menu_style: ContextMenuStyle,
    win11_classic: bool,
    theme: ThemeMode,
    language: String,
}

struct WinZApp {
    settings: AppSettings,
    current_dir: PathBuf,
    address_input: String,
    filter: String,
    open_archive: Option<PathBuf>,
    archive_subpath: String,
    archive_password: Option<String>,
    archive_entries: Vec<ArchiveEntry>,
    archive_summary: Option<ArchiveSummary>,
    rows: Vec<RowItem>,
    selected_indices: BTreeSet<usize>,
    preview_header: String,
    preview_text: Option<String>,
    preview_texture: Option<TextureHandle>,
    preview_rx: Option<Receiver<BgEvent>>,
    active_job: Option<ActiveJob>,
    add_dialog: Option<AddDialogState>,
    extract_dialog: Option<ExtractDialogState>,
    settings_dialog: Option<SettingsState>,
    password_dialog: Option<(String, String, Option<PathBuf>)>,
    info_message: Option<(String, String)>,
    update_rx: Option<Receiver<BgEvent>>,
    pending_update: Option<UpdateInfo>,
    compact_job_mode: bool,
}

impl WinZApp {
    fn new(_cc: &eframe::CreationContext<'_>, settings: AppSettings, mode: StartupMode) -> Self {
        let desktop = std::env::var("USERPROFILE").map(|u| PathBuf::from(u).join("Desktop")).unwrap_or_else(|_| PathBuf::from("."));

        let mut app = Self {
            settings,
            current_dir: desktop.clone(),
            address_input: desktop.to_string_lossy().into_owned(),
            filter: String::new(),
            open_archive: None,
            archive_subpath: String::new(),
            archive_password: None,
            archive_entries: Vec::new(),
            archive_summary: None,
            rows: Vec::new(),
            selected_indices: BTreeSet::new(),
            preview_header: "Xem nhanh".into(),
            preview_text: None,
            preview_texture: None,
            preview_rx: None,
            active_job: None,
            add_dialog: None,
            extract_dialog: None,
            settings_dialog: None,
            password_dialog: None,
            info_message: None,
            update_rx: None,
            pending_update: None,
            compact_job_mode: false,
        };

        match mode {
            StartupMode::Normal(Some(p)) => {
                app.navigate_to(&p);
                app.start_update_check(true);
            }
            StartupMode::Normal(None) => {
                app.refresh_rows();
                app.start_update_check(true);
            }
            StartupMode::QuickCompress { format, sources } => {
                app.compact_job_mode = true;
                let out_dir = sources.first().and_then(|p| p.parent()).map(Path::to_path_buf).unwrap_or_else(|| desktop.clone());
                let base = suggest_archive_base_name(&sources);
                let arc = out_dir.join(format!("{}.{}", base, format));
                app.start_add_job(AddOptions {
                    archive_path: arc,
                    sources,
                    format,
                    level: 5,
                    split_volume: None,
                    password: None,
                    encrypt_headers: false,
                    solid: true,
                    delete_after: false,
                }, true);
            }
            StartupMode::QuickExtract { archive, to_subfolder } => {
                app.compact_job_mode = true;
                let parent = archive.parent().map(Path::to_path_buf).unwrap_or_else(|| desktop.clone());
                let dest = if to_subfolder {
                    parent.join(archive.file_stem().and_then(|s| s.to_str()).unwrap_or("Extracted"))
                } else {
                    parent
                };
                app.start_extract_job(ExtractOptions {
                    archive_path: archive,
                    output_dir: dest,
                    specific_entries: vec![],
                    keep_full_paths: true,
                    overwrite: OverwriteMode::OverwriteAll,
                    password: None,
                    expected_bytes: 0,
                }, true, None);
            }
            StartupMode::ExtractDialog { archive } => {
                app.navigate_to(archive.parent().unwrap_or(&desktop));
                app.open_extract_dialog(archive, vec![]);
            }
            StartupMode::AddDialog { sources } => {
                if let Some(p) = sources.first().and_then(|s| s.parent()) {
                    app.current_dir = p.to_path_buf();
                }
                app.refresh_rows();
                app.open_add_dialog(sources);
            }
            StartupMode::TestArchive { archive } => {
                app.compact_job_mode = true;
                app.start_test_job(archive, true);
            }
        }

        app
    }

    fn navigate_to(&mut self, path: &Path) {
        if path.is_file() && is_archive_path(path) {
            self.open_archive_file(path.to_path_buf(), None);
        } else if path.is_dir() {
            self.open_archive = None;
            self.archive_subpath.clear();
            self.archive_entries.clear();
            self.archive_summary = None;
            self.current_dir = path.to_path_buf();
            self.refresh_rows();
        }
    }

    fn open_archive_file(&mut self, path: PathBuf, pwd: Option<String>) {
        match list_archive(&path, pwd.as_deref()) {
            Ok((entries, summary)) => {
                self.settings.add_recent(&path.to_string_lossy());
                if let Some(p) = path.parent() {
                    self.current_dir = p.to_path_buf();
                }
                self.open_archive = Some(path);
                self.archive_subpath.clear();
                self.archive_password = pwd;
                self.archive_entries = entries;
                self.archive_summary = Some(summary);
                self.filter.clear();
                self.refresh_rows();
            }
            Err(e) if e == "WRONG_PASSWORD" => {
                self.password_dialog = Some((
                    format!("Tệp nén '{}' được bảo vệ bằng mật khẩu:", path.file_name().and_then(|s| s.to_str()).unwrap_or("")),
                    String::new(),
                    Some(path),
                ));
            }
            Err(e) => {
                self.info_message = Some(("Lỗi mở tệp nén".into(), e));
            }
        }
    }

    fn refresh_rows(&mut self) {
        self.rows.clear();
        self.selected_indices.clear();
        self.preview_text = None;
        self.preview_texture = None;
        let filter_low = self.filter.trim().to_ascii_lowercase();

        if let Some(arc) = &self.open_archive {
            self.address_input = if self.archive_subpath.is_empty() {
                arc.to_string_lossy().into_owned()
            } else {
                format!("{}\\{}", arc.to_string_lossy(), self.archive_subpath)
            };

            self.rows.push(RowItem {
                is_up: true,
                display_name: "⬆ ..".into(),
                size_str: String::new(),
                packed_str: String::new(),
                ratio_str: String::new(),
                type_str: "Thư mục cha".into(),
                modified_str: String::new(),
                crc_str: String::new(),
                archive_entry: None,
                fs_path: None,
                is_dir: true,
            });

            let mut vdirs = BTreeSet::<String>::new();
            let mut files = Vec::<ArchiveEntry>::new();

            for e in &self.archive_entries {
                let rel = if self.archive_subpath.is_empty() {
                    e.full_path.as_str()
                } else {
                    let prefix = format!("{}\\", self.archive_subpath);
                    if e.full_path.len() > prefix.len() && e.full_path[..prefix.len()].eq_ignore_ascii_case(&prefix) {
                        &e.full_path[prefix.len()..]
                    } else {
                        continue;
                    }
                };
                if rel.is_empty() { continue; }
                if let Some(slash) = rel.find('\\') {
                    vdirs.insert(rel[..slash].to_string());
                } else if e.is_dir {
                    vdirs.insert(rel.to_string());
                } else {
                    files.push(e.clone());
                }
            }

            for d in vdirs {
                if !filter_low.is_empty() && !d.to_ascii_lowercase().contains(&filter_low) { continue; }
                let full = if self.archive_subpath.is_empty() { d.clone() } else { format!("{}\\{}", self.archive_subpath, d) };
                self.rows.push(RowItem {
                    is_up: false,
                    display_name: format!("📁 {}", d),
                    size_str: String::new(),
                    packed_str: String::new(),
                    ratio_str: String::new(),
                    type_str: "Thư mục".into(),
                    modified_str: String::new(),
                    crc_str: String::new(),
                    archive_entry: Some(ArchiveEntry {
                        full_path: full, name: d, dir_path: self.archive_subpath.clone(), is_dir: true,
                        size: 0, packed_size: 0, modified: String::new(), attributes: "D".into(),
                        crc32: String::new(), method: String::new(), encrypted: false,
                    }),
                    fs_path: None,
                    is_dir: true,
                });
            }

            files.sort_by(|a, b| a.name.to_ascii_lowercase().cmp(&b.name.to_ascii_lowercase()));
            for e in files {
                if !filter_low.is_empty() && !e.name.to_ascii_lowercase().contains(&filter_low) { continue; }
                let ratio = if e.size > 0 && e.packed_size > 0 {
                    format!("{}%", ((e.packed_size as f64 / e.size as f64) * 100.0).round() as u32)
                } else { String::new() };
                let ext = Path::new(&e.name).extension().and_then(|s| s.to_str()).unwrap_or("");
                let icon = if e.encrypted { "🔒 " } else if find_by_extension(ext).is_some() { "📦 " } else { "📄 " };
                self.rows.push(RowItem {
                    is_up: false,
                    display_name: format!("{}{}", icon, e.name),
                    size_str: format_size(e.size),
                    packed_str: if e.packed_size > 0 { format_size(e.packed_size) } else { String::new() },
                    ratio_str: ratio,
                    type_str: if ext.is_empty() { "Tệp tin".into() } else { format!("Tệp {}", ext.to_ascii_uppercase()) },
                    modified_str: e.modified.clone(),
                    crc_str: if !e.crc32.is_empty() { e.crc32.clone() } else { e.method.clone() },
                    archive_entry: Some(e),
                    fs_path: None,
                    is_dir: false,
                });
            }
        } else {
            self.address_input = self.current_dir.to_string_lossy().into_owned();
            if self.current_dir.parent().is_some() {
                self.rows.push(RowItem {
                    is_up: true, display_name: "⬆ ..".into(), size_str: String::new(), packed_str: String::new(),
                    ratio_str: String::new(), type_str: "Thư mục cha".into(), modified_str: String::new(),
                    crc_str: String::new(), archive_entry: None, fs_path: None, is_dir: true,
                });
            }

            if let Ok(rd) = fs::read_dir(&self.current_dir) {
                let mut dirs = Vec::new();
                let mut files = Vec::new();
                for entry in rd.flatten() {
                    let p = entry.path();
                    let name = entry.file_name().to_string_lossy().into_owned();
                    if !filter_low.is_empty() && !name.to_ascii_lowercase().contains(&filter_low) { continue; }
                    if p.is_dir() { dirs.push((name, p)); } else { files.push((name, p)); }
                }
                dirs.sort_by(|a, b| a.0.to_ascii_lowercase().cmp(&b.0.to_ascii_lowercase()));
                files.sort_by(|a, b| a.0.to_ascii_lowercase().cmp(&b.0.to_ascii_lowercase()));

                for (name, p) in dirs {
                    self.rows.push(RowItem {
                        is_up: false, display_name: format!("📁 {}", name), size_str: String::new(), packed_str: String::new(),
                        ratio_str: String::new(), type_str: "Thư mục".into(), modified_str: String::new(),
                        crc_str: String::new(), archive_entry: None, fs_path: Some(p), is_dir: true,
                    });
                }
                for (name, p) in files {
                    let sz = fs::metadata(&p).map(|m| m.len()).unwrap_or(0);
                    let ext = p.extension().and_then(|s| s.to_str()).unwrap_or("");
                    let fmt = find_by_extension(ext);
                    self.rows.push(RowItem {
                        is_up: false,
                        display_name: format!("{}{}", if fmt.is_some() { "📦 " } else { "📄 " }, name),
                        size_str: format_size(sz),
                        packed_str: String::new(),
                        ratio_str: String::new(),
                        type_str: fmt.map(|f| f.description.to_string()).unwrap_or_else(|| format!("Tệp {}", ext.to_ascii_uppercase())),
                        modified_str: String::new(),
                        crc_str: String::new(),
                        archive_entry: None,
                        fs_path: Some(p),
                        is_dir: false,
                    });
                }
            }
        }
    }

    fn navigate_up(&mut self) {
        if self.open_archive.is_some() {
            if self.archive_subpath.is_empty() {
                self.open_archive = None;
                self.archive_entries.clear();
                self.archive_summary = None;
            } else if let Some(idx) = self.archive_subpath.rfind('\\') {
                self.archive_subpath.truncate(idx);
            } else {
                self.archive_subpath.clear();
            }
            self.refresh_rows();
        } else if let Some(parent) = self.current_dir.parent() {
            self.current_dir = parent.to_path_buf();
            self.refresh_rows();
        }
    }

    fn activate_row(&mut self, idx: usize) {
        let Some(row) = self.rows.get(idx) else { return; };
        if row.is_up {
            self.navigate_up();
            return;
        }
        if let Some(ae) = row.archive_entry.clone() {
            if ae.is_dir {
                self.archive_subpath = ae.full_path;
                self.refresh_rows();
            } else if let Some(arc) = self.open_archive.clone() {
                let tmp = std::env::temp_dir().join("WinZ_View").join(format!("{}", std::process::id()));
                let target_file = tmp.join(&ae.name);
                let res = extract_archive(&ExtractOptions {
                    archive_path: arc,
                    output_dir: tmp,
                    specific_entries: vec![ae.full_path],
                    keep_full_paths: false,
                    overwrite: OverwriteMode::OverwriteAll,
                    password: self.archive_password.clone(),
                    expected_bytes: ae.size,
                }, &TaskControl::new(), |_| {});
                if res.success && target_file.exists() {
                    let _ = Command::new("cmd").args(["/C", "start", "", &target_file.to_string_lossy()]).spawn();
                }
            }
        } else if let Some(p) = row.fs_path.clone() {
            if p.is_dir() {
                self.current_dir = p;
                self.filter.clear();
                self.refresh_rows();
            } else if is_archive_path(&p) {
                self.open_archive_file(p, None);
            } else {
                let _ = Command::new("cmd").args(["/C", "start", "", &p.to_string_lossy()]).spawn();
            }
        }
    }

    fn trigger_preview(&mut self, idx: usize) {
        if !self.settings.show_preview { return; }
        let Some(row) = self.rows.get(idx) else { return; };
        if row.is_up || row.is_dir {
            self.preview_text = None;
            self.preview_texture = None;
            return;
        }

        let (name, is_img, is_txt) = {
            let n = row.archive_entry.as_ref().map(|e| e.name.clone())
                .or_else(|| row.fs_path.as_ref().and_then(|p| p.file_name()).map(|s| s.to_string_lossy().into_owned()))
                .unwrap_or_default();
            let ext = Path::new(&n).extension().and_then(|s| s.to_str()).unwrap_or("").to_ascii_lowercase();
            let img = matches!(ext.as_str(), "png" | "jpg" | "jpeg" | "bmp" | "gif" | "webp" | "ico");
            let txt = matches!(ext.as_str(), "txt" | "md" | "json" | "xml" | "csv" | "log" | "ini" | "rs" | "cs" | "cpp" | "h" | "py" | "js" | "html" | "css" | "ps1" | "bat");
            (n, img, txt)
        };
        if !is_img && !is_txt {
            self.preview_text = None;
            self.preview_texture = None;
            return;
        }

        self.preview_header = format!("Đang tải: {}...", name);
        let (tx, rx) = mpsc::channel();
        self.preview_rx = Some(rx);

        if let (Some(arc), Some(ae)) = (self.open_archive.clone(), row.archive_entry.clone()) {
            let pwd = self.archive_password.clone();
            thread::spawn(move || {
                if let Some(bytes) = read_entry_for_preview(&arc, &ae.full_path, pwd.as_deref(), 4 * 1024 * 1024) {
                    let _ = tx.send(BgEvent::PreviewLoaded { name, bytes, is_image: is_img });
                }
            });
        } else if let Some(p) = row.fs_path.clone() {
            thread::spawn(move || {
                if let Ok(meta) = fs::metadata(&p) {
                    if meta.len() <= 4 * 1024 * 1024 {
                        if let Ok(bytes) = fs::read(&p) {
                            let _ = tx.send(BgEvent::PreviewLoaded { name, bytes, is_image: is_img });
                        }
                    }
                }
            });
        }
    }

    fn open_add_dialog(&mut self, sources: Vec<PathBuf>) {
        if sources.is_empty() { return; }
        let out_dir = sources[0].parent().map(Path::to_path_buf).unwrap_or_else(|| self.current_dir.clone());
        let base = suggest_archive_base_name(&sources);
        self.add_dialog = Some(AddDialogState {
            sources,
            archive_path: out_dir.join(format!("{}.7z", base)).to_string_lossy().into_owned(),
            format: "7z".into(),
            level: 5,
            split: String::new(),
            password: String::new(),
            show_pwd: false,
            encrypt_headers: false,
            solid: true,
            delete_after: false,
            tab: 0,
        });
    }

    fn open_extract_dialog(&mut self, archive: PathBuf, specific: Vec<String>) {
        let parent = archive.parent().map(Path::to_path_buf).unwrap_or_else(|| self.current_dir.clone());
        let stem = archive.file_stem().and_then(|s| s.to_str()).unwrap_or("Extracted");
        let dest = parent.join(stem).to_string_lossy().into_owned();
        self.extract_dialog = Some(ExtractDialogState {
            archive,
            specific,
            dest,
            overwrite: OverwriteMode::OverwriteAll,
            keep_paths: true,
            open_after: true,
            password: self.archive_password.clone().unwrap_or_default(),
            expected_bytes: self.archive_summary.as_ref().map(|s| s.total_uncompressed).unwrap_or(0),
        });
    }

    fn start_add_job(&mut self, opts: AddOptions, close_on_done: bool) {
        let (tx, rx) = mpsc::channel();
        let ctrl = TaskControl::new();
        let c2 = ctrl.clone();
        let name = opts.archive_path.file_name().and_then(|s| s.to_str()).unwrap_or("Archive").to_string();
        thread::spawn(move || {
            let res = add_to_archive(&opts, &c2, |p| { let _ = tx.send(BgEvent::Progress(p)); });
            let _ = tx.send(BgEvent::Done(res));
        });
        self.active_job = Some(ActiveJob {
            title: "Đang nén tệp...".into(),
            description: format!("Đang tạo {}", name),
            percent: 0.0,
            status: "Đang khởi tạo lõi 7-Zip...".into(),
            speed_mbps: 0.0,
            eta_secs: None,
            ctrl,
            rx,
            close_app_on_done: close_on_done,
            refresh_on_done: true,
            open_folder_on_done: None,
        });
    }

    fn start_extract_job(&mut self, opts: ExtractOptions, close_on_done: bool, open_after: Option<PathBuf>) {
        let (tx, rx) = mpsc::channel();
        let ctrl = TaskControl::new();
        let c2 = ctrl.clone();
        let name = opts.archive_path.file_name().and_then(|s| s.to_str()).unwrap_or("Archive").to_string();
        thread::spawn(move || {
            let res = extract_archive(&opts, &c2, |p| { let _ = tx.send(BgEvent::Progress(p)); });
            let _ = tx.send(BgEvent::Done(res));
        });
        self.active_job = Some(ActiveJob {
            title: "Đang giải nén...".into(),
            description: format!("Giải nén {}", name),
            percent: 0.0,
            status: "Đang kiểm tra bảo mật & khởi tạo lõi 7-Zip...".into(),
            speed_mbps: 0.0,
            eta_secs: None,
            ctrl,
            rx,
            close_app_on_done: close_on_done,
            refresh_on_done: false,
            open_folder_on_done: open_after,
        });
    }

    fn start_test_job(&mut self, archive: PathBuf, close_on_done: bool) {
        let (tx, rx) = mpsc::channel();
        let ctrl = TaskControl::new();
        let c2 = ctrl.clone();
        let pwd = self.archive_password.clone();
        let name = archive.file_name().and_then(|s| s.to_str()).unwrap_or("Archive").to_string();
        thread::spawn(move || {
            let res = test_archive(&archive, pwd.as_deref(), &c2, |p| { let _ = tx.send(BgEvent::Progress(p)); });
            let _ = tx.send(BgEvent::Done(res));
        });
        self.active_job = Some(ActiveJob {
            title: "Đang kiểm tra tệp nén...".into(),
            description: format!("Kiểm tra {}", name),
            percent: 0.0,
            status: "Đang kiểm tra toàn vẹn dữ liệu...".into(),
            speed_mbps: 0.0,
            eta_secs: None,
            ctrl,
            rx,
            close_app_on_done: close_on_done,
            refresh_on_done: false,
            open_folder_on_done: None,
        });
    }

    fn start_update_check(&mut self, silent: bool) {
        let (tx, rx) = mpsc::channel();
        self.update_rx = Some(rx);
        thread::spawn(move || {
            let res = check_latest_release();
            if !silent || matches!(&res, Ok(info) if info.is_newer) {
                let _ = tx.send(BgEvent::UpdateChecked(res));
            }
        });
    }

    fn poll_background(&mut self, ctx: &egui::Context) {
        if let Some(rx) = &self.preview_rx {
            while let Ok(ev) = rx.try_recv() {
                if let BgEvent::PreviewLoaded { name, bytes, is_image } = ev {
                    self.preview_header = format!("Xem nhanh: {}", name);
                    if is_image {
                        if let Ok(img) = image::load_from_memory(&bytes) {
                            let rgba = img.to_rgba8();
                            let size = [rgba.width() as usize, rgba.height() as usize];
                            let cimg = egui::ColorImage::from_rgba_unmultiplied(size, rgba.as_raw());
                            self.preview_texture = Some(ctx.load_texture("preview_img", cimg, egui::TextureOptions::LINEAR));
                            self.preview_text = None;
                        }
                    } else {
                        let s = String::from_utf8_lossy(&bytes[..bytes.len().min(65536)]).trim_start_matches('\u{feff}').to_string();
                        self.preview_text = Some(s);
                        self.preview_texture = None;
                    }
                }
            }
        }

        if let Some(rx) = &self.update_rx {
            if let Ok(BgEvent::UpdateChecked(res)) = rx.try_recv() {
                self.update_rx = None;
                match res {
                    Ok(info) if info.is_newer => self.pending_update = Some(info),
                    Ok(_) => self.info_message = Some(("Cập nhật WinZ".into(), format!("Bạn đang sử dụng phiên bản mới nhất (v{}).", CURRENT_VERSION))),
                    Err(e) => self.info_message = Some(("Cập nhật WinZ".into(), format!("Không thể kiểm tra cập nhật: {}", e))),
                }
            }
        }

        let mut finished: Option<(OperationResult, bool, bool, Option<PathBuf>, String)> = None;
        if let Some(job) = &mut self.active_job {
            ctx.request_repaint_after(std::time::Duration::from_millis(30));
            while let Ok(ev) = job.rx.try_recv() {
                match ev {
                    BgEvent::Progress(p) => {
                        if let Some(pct) = p.percent { job.percent = pct; }
                        if !p.status.is_empty() { job.status = p.status; }
                        if p.speed_mbps > 0.01 { job.speed_mbps = p.speed_mbps; }
                        if p.eta_secs.is_some() { job.eta_secs = p.eta_secs; }
                    }
                    BgEvent::Done(res) => {
                        finished = Some((res, job.close_app_on_done, job.refresh_on_done, job.open_folder_on_done.clone(), job.title.clone()));
                    }
                    _ => {}
                }
            }
        }

        if let Some((res, close_app, refresh, open_dir, title)) = finished {
            self.active_job = None;
            if res.success {
                if let Some(dir) = open_dir {
                    let _ = Command::new("explorer.exe").arg(dir).spawn();
                }
                if title.contains("kiểm tra") {
                    self.info_message = Some(("Kiểm tra thành công".into(), "Không tìm thấy lỗi nào trong tệp nén! Tệp hoàn toàn nguyên vẹn.".into()));
                }
                if refresh {
                    if let Some(arc) = self.open_archive.clone() {
                        self.open_archive_file(arc, self.archive_password.clone());
                    } else {
                        self.refresh_rows();
                    }
                }
                if close_app && self.info_message.is_none() {
                    ctx.send_viewport_cmd(egui::ViewportCommand::Close);
                }
            } else {
                self.info_message = Some(("Thông báo WinZ".into(), res.error));
            }
        }
    }
}

impl eframe::App for WinZApp {
    fn update(&mut self, ctx: &egui::Context, _frame: &mut eframe::Frame) {
        self.poll_background(ctx);

        // Compact progress-only window when invoked from right-click quick actions
        if self.compact_job_mode {
            egui::CentralPanel::default().show(ctx, |ui| {
                if let Some(job) = &self.active_job {
                    draw_progress_ui(ctx, ui, job, &self.settings.language);
                } else if let Some((title, msg)) = self.info_message.clone() {
                    ui.heading(&title);
                    ui.add_space(8.0);
                    ui.label(&msg);
                    ui.add_space(12.0);
                    if ui.button("Đóng").clicked() {
                        ctx.send_viewport_cmd(egui::ViewportCommand::Close);
                    }
                }
            });
            return;
        }

        // Handle dropped files
        let dropped: Vec<PathBuf> = ctx.input(|i| i.raw.dropped_files.iter().filter_map(|f| f.path.clone()).collect());
        if !dropped.is_empty() {
            if dropped.len() == 1 && dropped[0].is_file() && is_archive_path(&dropped[0]) {
                self.open_archive_file(dropped[0].clone(), None);
            } else {
                self.open_add_dialog(dropped);
            }
        }

        let lang = self.settings.language.clone();

        // Top Modern Fluent Toolbar
        egui::TopBottomPanel::top("toolbar").frame(
            egui::Frame::none()
                .fill(ctx.style().visuals.window_fill)
                .stroke(Stroke::new(1.0, ctx.style().visuals.widgets.noninteractive.bg_stroke.color))
                .inner_margin(egui::Margin::symmetric(12.0, 8.0))
        ).show(ctx, |ui| {
            let accent = Color32::from_rgb(0, 103, 192);
            ui.horizontal_wrapped(|ui| {
                let btn_open = egui::Button::new(RichText::new(format!("📂 {}", tr(&lang, "btn_open"))).strong());
                if ui.add(btn_open).clicked() {
                    if let Some(file) = rfd::FileDialog::new().pick_file() {
                        self.open_archive_file(file, None);
                    }
                }
                let btn_add = egui::Button::new(RichText::new(format!("➕ {}", tr(&lang, "tb_add"))).color(Color32::WHITE).strong()).fill(accent);
                if ui.add(btn_add).clicked() {
                    let sel: Vec<PathBuf> = self.selected_indices.iter().filter_map(|&i| self.rows.get(i)?.fs_path.clone()).collect();
                    if !sel.is_empty() {
                        self.open_add_dialog(sel);
                    } else if let Some(files) = rfd::FileDialog::new().pick_files() {
                        self.open_add_dialog(files);
                    }
                }
                let btn_ext = egui::Button::new(RichText::new(format!("📤 {}", tr(&lang, "tb_extract"))).color(Color32::WHITE).strong()).fill(Color32::from_rgb(16, 124, 65));
                if ui.add(btn_ext).clicked() {
                    if let Some(arc) = self.open_archive.clone() {
                        let spec: Vec<String> = self.selected_indices.iter().filter_map(|&i| self.rows.get(i)?.archive_entry.as_ref().map(|e| e.full_path.clone())).collect();
                        self.open_extract_dialog(arc, spec);
                    } else if let Some(arc) = self.selected_indices.iter().filter_map(|&i| self.rows.get(i)?.fs_path.clone()).find(|p| is_archive_path(p)) {
                        self.open_extract_dialog(arc, vec![]);
                    }
                }
                if ui.button(format!("✔ {}", tr(&lang, "tb_test"))).clicked() {
                    if let Some(arc) = self.open_archive.clone().or_else(|| self.selected_indices.iter().filter_map(|&i| self.rows.get(i)?.fs_path.clone()).find(|p| is_archive_path(p))) {
                        self.start_test_job(arc, false);
                    }
                }
                if ui.button(format!("🗑 {}", tr(&lang, "tb_delete"))).clicked() {
                    if let Some(arc) = self.open_archive.clone() {
                        let entries: Vec<String> = self.selected_indices.iter().filter_map(|&i| self.rows.get(i)?.archive_entry.as_ref().map(|e| e.full_path.clone())).collect();
                        if !entries.is_empty() {
                            let res = delete_from_archive(&arc, &entries, self.archive_password.as_deref(), &TaskControl::new(), |_| {});
                            if res.success { self.open_archive_file(arc, self.archive_password.clone()); }
                            else { self.info_message = Some(("WinZ".into(), res.error)); }
                        }
                    }
                }
                ui.separator();
                if ui.button(format!("ℹ {}", tr(&lang, "tb_info"))).clicked() {
                    if let Some(s) = &self.archive_summary {
                        let saved = if s.total_uncompressed > 0 { (1.0 - (s.physical_size as f64 / s.total_uncompressed as f64)) * 100.0 } else { 0.0 };
                        self.info_message = Some((tr(&lang, "tb_info").into(), format!(
                            "{}\n{} | {}\n{} / {} → {} ({:.1}%)",
                            s.file_path, s.archive_type, s.method, s.file_count,
                            format_size(s.total_uncompressed), format_size(s.physical_size), saved
                        )));
                    }
                }
                if ui.button(format!("🔑 {}", tr(&lang, "tb_password"))).clicked() {
                    self.password_dialog = Some((tr(&lang, "lbl_password").into(), self.archive_password.clone().unwrap_or_default(), None));
                }
                if ui.button(format!("⚙ {}", tr(&lang, "tb_settings"))).clicked() {
                    ui_theme::load_multilingual_fonts(ctx, &self.settings.language, true);
                    self.settings_dialog = Some(SettingsState {
                        tab: 0,
                        selected_exts: ALL_FORMATS.iter().map(|f| f.default_associate).collect(),
                        enable_menu: self.settings.enable_context_menu,
                        menu_style: self.settings.menu_style,
                        win11_classic: is_win11_classic_menu_active(),
                        theme: self.settings.theme,
                        language: self.settings.language.clone(),
                    });
                }
                if ui.button(format!("🔄 {}", tr(&lang, "tb_update"))).clicked() {
                    self.start_update_check(false);
                }
            });

            ui.add_space(6.0);
            // Modern Address Bar + Filter + Preview toggle
            ui.horizontal(|ui| {
                if ui.button(tr(&lang, "btn_up")).clicked() { self.navigate_up(); }
                if ui.button("⟳").clicked() {
                    if let Some(arc) = self.open_archive.clone() { self.open_archive_file(arc, self.archive_password.clone()); }
                    else { self.refresh_rows(); }
                }
                let addr_resp = ui.add_sized([ui.available_width() - 295.0, 26.0], egui::TextEdit::singleline(&mut self.address_input));
                if addr_resp.lost_focus() && ui.input(|i| i.key_pressed(egui::Key::Enter)) {
                    let p = PathBuf::from(self.address_input.trim());
                    self.navigate_to(&p);
                }
                if ui.add_sized([185.0, 26.0], egui::TextEdit::singleline(&mut self.filter).hint_text(tr(&lang, "filter_hint"))).changed() {
                    self.refresh_rows();
                }
                if ui.selectable_label(self.settings.show_preview, format!("👁 {}", tr(&lang, "btn_preview"))).clicked() {
                    self.settings.show_preview = !self.settings.show_preview;
                    self.settings.save();
                }
            });
        });

        // Status Bar
        egui::TopBottomPanel::bottom("status_bar").show(ctx, |ui| {
            ui.horizontal(|ui| {
                ui.label(format!("{}: {} {}", tr(&lang, "selected"), self.selected_indices.len(), tr(&lang, "items")));
                ui.separator();
                if let Some(s) = &self.archive_summary {
                    ui.label(format!("{} / {} ({} → {})", s.file_count, s.folder_count, format_size(s.total_uncompressed), format_size(s.physical_size)));
                    if s.has_encrypted {
                        ui.colored_label(Color32::from_rgb(31, 136, 61), "🔒 AES-256");
                    }
                } else {
                    ui.label(format!("{}: {} {}", tr(&lang, "current_folder"), self.rows.iter().filter(|r| !r.is_up).count(), tr(&lang, "items")));
                }
                ui.with_layout(egui::Layout::right_to_left(egui::Align::Center), |ui| {
                    let eng = if find_7z_exe().is_some() { tr(&lang, "engine_ready") } else { tr(&lang, "engine_missing") };
                    ui.label(format!("WinZ v{} (Rust) | {}", CURRENT_VERSION, eng));
                });
            });
        });

        // Optional Right Quick Preview Panel
        if self.settings.show_preview {
            egui::SidePanel::right("preview_panel").default_width(290.0).min_width(190.0).show(ctx, |ui| {
                ui.add_space(4.0);
                ui.heading(if self.preview_text.is_none() && self.preview_texture.is_none() { tr(&lang, "preview_title") } else { &self.preview_header });
                ui.separator();
                if let Some(tex) = &self.preview_texture {
                    let avail = ui.available_size();
                    let sz = tex.size_vec2();
                    let scale = (avail.x / sz.x).min(avail.y / sz.y).min(1.0);
                    ui.image((tex.id(), sz * scale));
                } else if let Some(txt) = &self.preview_text {
                    egui::ScrollArea::both().show(ui, |ui| {
                        ui.add(egui::TextEdit::multiline(&mut txt.clone()).font(egui::TextStyle::Monospace).desired_width(f32::INFINITY));
                    });
                } else {
                    ui.label(RichText::new(tr(&lang, "preview_empty")).weak());
                }
            });
        }

        // Main File List Table (Virtualized 60 FPS!)
        egui::CentralPanel::default().show(ctx, |ui| {
            let mut activate_idx: Option<usize> = None;
            let mut preview_idx: Option<usize> = None;

            egui::ScrollArea::vertical().auto_shrink([false; 2]).show_rows(ui, 24.0, self.rows.len(), |ui, range| {
                egui::Grid::new("file_table").striped(true).num_columns(6).min_col_width(68.0).show(ui, |ui| {
                    ui.strong(tr(&lang, "col_name"));
                    ui.strong(tr(&lang, "col_size"));
                    ui.strong(tr(&lang, "col_packed"));
                    ui.strong(tr(&lang, "col_ratio"));
                    ui.strong(tr(&lang, "col_type"));
                    ui.strong(tr(&lang, "col_modified"));
                    ui.end_row();

                    for idx in range {
                        let row = &self.rows[idx];
                        let selected = self.selected_indices.contains(&idx);
                        let resp = ui.selectable_label(selected, &row.display_name);
                        if resp.clicked() {
                            if !ui.input(|i| i.modifiers.ctrl) {
                                self.selected_indices.clear();
                            }
                            self.selected_indices.insert(idx);
                            preview_idx = Some(idx);
                        }
                        if resp.double_clicked() {
                            activate_idx = Some(idx);
                        }
                        ui.label(&row.size_str);
                        ui.label(&row.packed_str);
                        ui.label(&row.ratio_str);
                        ui.label(&row.type_str);
                        ui.label(&row.modified_str);
                        ui.end_row();
                    }
                });
            });

            if let Some(i) = preview_idx { self.trigger_preview(i); }
            if let Some(i) = activate_idx { self.activate_row(i); }
        });

        // Drag & Drop Overlay
        if ctx.input(|i| !i.raw.hovered_files.is_empty()) {
            egui::Area::new("drop_overlay".into()).fixed_pos(egui::pos2(0.0, 0.0)).show(ctx, |ui| {
                let rect = ctx.screen_rect();
                ui.painter().rect_filled(rect, 0.0, Color32::from_rgba_unmultiplied(24, 58, 118, 200));
                ui.allocate_ui_at_rect(rect, |ui| {
                    ui.centered_and_justified(|ui| {
                        ui.heading(RichText::new("📦 Thả tệp hoặc thư mục vào đây để mở hoặc nén với WinZ").color(Color32::WHITE).size(22.0));
                    });
                });
            });
        }

        // Modal Dialogs
        self.draw_modals(ctx);
    }
}

impl WinZApp {
    fn draw_modals(&mut self, ctx: &egui::Context) {
        if let Some(job) = &self.active_job {
            egui::Window::new(&job.title).collapsible(false).resizable(false).anchor(egui::Align2::CENTER_CENTER, Vec2::ZERO).fixed_size([480.0, 175.0]).show(ctx, |ui| {
                draw_progress_ui(ctx, ui, job, &self.settings.language);
            });
        }

        // Add Archive Dialog (2 Tabs: General + Advanced)
        let mut start_add: Option<AddOptions> = None;
        let mut close_add = false;
        if let Some(dlg) = &mut self.add_dialog {
            egui::Window::new("Tên tệp nén và tùy chọn nén").collapsible(false).resizable(false).anchor(egui::Align2::CENTER_CENTER, Vec2::ZERO).fixed_size([500.0, 340.0]).show(ctx, |ui| {
                ui.horizontal(|ui| {
                    ui.selectable_value(&mut dlg.tab, 0, "Chung");
                    ui.selectable_value(&mut dlg.tab, 1, "Nâng cao");
                });
                ui.separator();
                if dlg.tab == 0 {
                    ui.label("Tên tệp nén:");
                    ui.horizontal(|ui| {
                        ui.add_sized([395.0, 24.0], egui::TextEdit::singleline(&mut dlg.archive_path));
                        if ui.button("Duyệt...").clicked() {
                            if let Some(p) = rfd::FileDialog::new().save_file() { dlg.archive_path = p.to_string_lossy().into_owned(); }
                        }
                    });
                    ui.add_space(6.0);
                    ui.horizontal(|ui| {
                        ui.label("Định dạng:");
                        for fmt in ["7z", "zip", "tar", "gzip", "xz", "wim"] {
                            if ui.selectable_value(&mut dlg.format, fmt.to_string(), fmt.to_ascii_uppercase()).clicked() {
                                let ext = if fmt == "gzip" { "gz" } else { fmt };
                                let p = PathBuf::from(&dlg.archive_path).with_extension(ext);
                                dlg.archive_path = p.to_string_lossy().into_owned();
                            }
                        }
                    });
                    ui.horizontal(|ui| {
                        ui.label("Mức nén:");
                        egui::ComboBox::from_id_salt("lvl").selected_text(format!("Mức {}", dlg.level)).show_ui(ui, |ui| {
                            for (v, lbl) in [(0, "0 - Không nén"), (1, "1 - Rất nhanh"), (3, "3 - Nhanh"), (5, "5 - Bình thường"), (7, "7 - Tối đa"), (9, "9 - Siêu nén")] {
                                ui.selectable_value(&mut dlg.level, v, lbl);
                            }
                        });
                        ui.label("Chia tệp:");
                        ui.add_sized([90.0, 22.0], egui::TextEdit::singleline(&mut dlg.split).hint_text("VD: 100m"));
                    });
                    ui.add_space(6.0);
                    ui.horizontal(|ui| {
                        ui.label("Mật khẩu AES-256:");
                        ui.add_sized([220.0, 22.0], egui::TextEdit::singleline(&mut dlg.password).password(!dlg.show_pwd));
                        ui.checkbox(&mut dlg.show_pwd, "Hiện");
                    });
                    if dlg.format == "7z" {
                        ui.checkbox(&mut dlg.encrypt_headers, "Mã hóa cả tên tệp bên trong (.7z)");
                    }
                } else {
                    ui.checkbox(&mut dlg.solid, "Bật nén khối đặc (Solid — tối ưu dung lượng .7z)");
                    ui.checkbox(&mut dlg.delete_after, "Xóa tệp nguồn sau khi nén xong");
                }
                ui.add_space(16.0);
                ui.horizontal(|ui| {
                    if ui.button("Bắt đầu nén").clicked() {
                        start_add = Some(AddOptions {
                            archive_path: PathBuf::from(dlg.archive_path.trim()),
                            sources: dlg.sources.clone(),
                            format: dlg.format.clone(),
                            level: dlg.level,
                            split_volume: if dlg.split.trim().is_empty() { None } else { Some(dlg.split.trim().to_string()) },
                            password: if dlg.password.is_empty() { None } else { Some(dlg.password.clone()) },
                            encrypt_headers: dlg.encrypt_headers,
                            solid: dlg.solid,
                            delete_after: dlg.delete_after,
                        });
                        close_add = true;
                    }
                    if ui.button("Hủy bỏ").clicked() { close_add = true; }
                });
            });
        }
        if close_add { self.add_dialog = None; }
        if let Some(opts) = start_add { self.start_add_job(opts, false); }

        // Extract Dialog
        let mut start_ext: Option<(ExtractOptions, Option<PathBuf>)> = None;
        let mut close_ext = false;
        if let Some(dlg) = &mut self.extract_dialog {
            egui::Window::new("Đường dẫn và tùy chọn giải nén").collapsible(false).resizable(false).anchor(egui::Align2::CENTER_CENTER, Vec2::ZERO).fixed_size([480.0, 270.0]).show(ctx, |ui| {
                ui.label("Thư mục đích:");
                ui.horizontal(|ui| {
                    ui.add_sized([375.0, 24.0], egui::TextEdit::singleline(&mut dlg.dest));
                    if ui.button("Duyệt...").clicked() {
                        if let Some(p) = rfd::FileDialog::new().pick_folder() { dlg.dest = p.to_string_lossy().into_owned(); }
                    }
                });
                ui.add_space(6.0);
                ui.horizontal(|ui| {
                    ui.radio_value(&mut dlg.overwrite, OverwriteMode::OverwriteAll, "Ghi đè tất cả");
                    ui.radio_value(&mut dlg.overwrite, OverwriteMode::SkipExisting, "Bỏ qua tệp có sẵn");
                    ui.radio_value(&mut dlg.overwrite, OverwriteMode::RenameExtracted, "Đổi tên mới");
                });
                ui.checkbox(&mut dlg.keep_paths, "Giữ nguyên cấu trúc thư mục");
                ui.checkbox(&mut dlg.open_after, "Mở thư mục sau khi giải nén xong");
                ui.horizontal(|ui| {
                    ui.label("Mật khẩu (nếu có):");
                    ui.add_sized([220.0, 22.0], egui::TextEdit::singleline(&mut dlg.password).password(true));
                });
                ui.add_space(12.0);
                ui.horizontal(|ui| {
                    if ui.button("Giải nén").clicked() {
                        let out = PathBuf::from(dlg.dest.trim());
                        let open = if dlg.open_after { Some(out.clone()) } else { None };
                        start_ext = Some((ExtractOptions {
                            archive_path: dlg.archive.clone(),
                            output_dir: out,
                            specific_entries: dlg.specific.clone(),
                            keep_full_paths: dlg.keep_paths,
                            overwrite: dlg.overwrite,
                            password: if dlg.password.is_empty() { None } else { Some(dlg.password.clone()) },
                            expected_bytes: dlg.expected_bytes,
                        }, open));
                        close_ext = true;
                    }
                    if ui.button("Hủy bỏ").clicked() { close_ext = true; }
                });
            });
        }
        if close_ext { self.extract_dialog = None; }
        if let Some((opts, open)) = start_ext { self.start_extract_job(opts, false, open); }

        // Settings Dialog
        let mut close_set = false;
        let mut apply_set = false;
        let lang = self.settings.language.clone();
        if let Some(dlg) = &mut self.settings_dialog {
            egui::Window::new(tr(&lang, "dlg_set_title")).collapsible(false).resizable(false).anchor(egui::Align2::CENTER_CENTER, Vec2::ZERO).fixed_size([560.0, 430.0]).show(ctx, |ui| {
                ui.horizontal(|ui| {
                    ui.selectable_value(&mut dlg.tab, 0, tr(&lang, "tab_formats"));
                    ui.selectable_value(&mut dlg.tab, 1, tr(&lang, "tab_ctxmenu"));
                    ui.selectable_value(&mut dlg.tab, 2, tr(&lang, "tab_lang_theme"));
                });
                ui.separator();
                match dlg.tab {
                    0 => {
                        ui.horizontal(|ui| {
                            if ui.button(tr(&lang, "btn_sel_all")).clicked() { dlg.selected_exts.fill(true); }
                            if ui.button(tr(&lang, "btn_sel_pop")).clicked() {
                                for (i, f) in ALL_FORMATS.iter().enumerate() { dlg.selected_exts[i] = f.default_associate; }
                            }
                            if ui.button(tr(&lang, "btn_clear_all")).clicked() { dlg.selected_exts.fill(false); }
                        });
                        egui::ScrollArea::vertical().max_height(280.0).show(ui, |ui| {
                            for (i, f) in ALL_FORMATS.iter().enumerate() {
                                ui.checkbox(&mut dlg.selected_exts[i], format!("{}  —  {}", f.extension.to_ascii_uppercase(), f.description));
                            }
                        });
                    }
                    1 => {
                        ui.checkbox(&mut dlg.enable_menu, tr(&lang, "chk_enable_menu"));
                        ui.radio_value(&mut dlg.menu_style, ContextMenuStyle::Cascading, tr(&lang, "rb_cascade"));
                        ui.radio_value(&mut dlg.menu_style, ContextMenuStyle::Flat, tr(&lang, "rb_flat"));
                        ui.separator();
                        ui.label(RichText::new("Windows 11:").strong());
                        ui.radio_value(&mut dlg.win11_classic, false, tr(&lang, "rb_win11_def"));
                        ui.radio_value(&mut dlg.win11_classic, true, tr(&lang, "rb_win11_cls"));
                        if ui.button(tr(&lang, "btn_restart_exp")).clicked() {
                            set_win11_classic_menu(dlg.win11_classic);
                            restart_explorer();
                        }
                    }
                    _ => {
                        ui.label(RichText::new(tr(&lang, "lbl_theme")).strong());
                        ui.horizontal(|ui| {
                            ui.radio_value(&mut dlg.theme, ThemeMode::System, tr(&lang, "theme_sys"));
                            ui.radio_value(&mut dlg.theme, ThemeMode::Light, tr(&lang, "theme_light"));
                            ui.radio_value(&mut dlg.theme, ThemeMode::Dark, tr(&lang, "theme_dark"));
                        });
                        ui.separator();
                        ui.label(RichText::new(tr(&lang, "lbl_lang_list")).strong());
                        egui::ScrollArea::vertical().max_height(220.0).show(ui, |ui| {
                            for l in SUPPORTED_LANGUAGES {
                                ui.radio_value(&mut dlg.language, l.code.to_string(), format!("{} — {}", l.native, l.english));
                            }
                        });
                    }
                }
                ui.add_space(10.0);
                ui.horizontal(|ui| {
                    if ui.button(RichText::new(tr(&lang, "btn_apply")).strong()).clicked() { apply_set = true; }
                    if ui.button(tr(&lang, "btn_unreg")).clicked() { unregister_all(); }
                    if ui.button(tr(&lang, "btn_close")).clicked() { close_set = true; }
                });
            });
        }
        if apply_set {
            if let Some(dlg) = &self.settings_dialog {
                self.settings.language = dlg.language.clone();
                self.settings.theme = dlg.theme;
                self.settings.enable_context_menu = dlg.enable_menu;
                self.settings.menu_style = dlg.menu_style;
                self.settings.win11_classic_menu = dlg.win11_classic;
                self.settings.save();
                ui_theme::load_multilingual_fonts(ctx, &self.settings.language, false);
                ui_theme::apply_fluent_theme(ctx, dlg.theme);
                let exts: Vec<String> = ALL_FORMATS.iter().enumerate().filter(|(i, _)| dlg.selected_exts[*i]).map(|(_, f)| f.extension.to_string()).collect();
                let _count = register_associations(&exts, &self.settings.language, dlg.enable_menu, dlg.menu_style, Some(dlg.win11_classic), None);
                self.info_message = Some(("WinZ".into(), tr(&self.settings.language, "msg_applied").into()));
            }
        }
        if close_set { self.settings_dialog = None; }

        // Password Dialog
        let mut pwd_submit: Option<(String, Option<PathBuf>)> = None;
        let mut close_pwd = false;
        if let Some((prompt, pwd, reopen)) = &mut self.password_dialog {
            egui::Window::new("Nhập mật khẩu").collapsible(false).resizable(false).anchor(egui::Align2::CENTER_CENTER, Vec2::ZERO).show(ctx, |ui| {
                ui.label(prompt.as_str());
                ui.add(egui::TextEdit::singleline(pwd).password(true));
                ui.horizontal(|ui| {
                    if ui.button("Đồng ý").clicked() { pwd_submit = Some((pwd.clone(), reopen.clone())); close_pwd = true; }
                    if ui.button("Hủy bỏ").clicked() { close_pwd = true; }
                });
            });
        }
        if close_pwd { self.password_dialog = None; }
        if let Some((pwd, reopen)) = pwd_submit {
            let p = if pwd.is_empty() { None } else { Some(pwd) };
            self.archive_password = p.clone();
            if let Some(arc) = reopen { self.open_archive_file(arc, p); }
        }

        // Update Available Dialog
        let mut do_update: Option<String> = None;
        let mut close_upd = false;
        if let Some(upd) = &self.pending_update {
            egui::Window::new("Có bản cập nhật WinZ mới").collapsible(false).resizable(false).anchor(egui::Align2::CENTER_CENTER, Vec2::ZERO).show(ctx, |ui| {
                ui.label(format!("Phiên bản mới: {} (bạn đang dùng v{}).", upd.tag_name, CURRENT_VERSION));
                ui.label("Bạn có muốn tải về và cập nhật tự động ngay không?");
                ui.add_space(8.0);
                ui.horizontal(|ui| {
                    if ui.button("Cập nhật ngay").clicked() {
                        if let Some(url) = &upd.download_url { do_update = Some(url.clone()); }
                        else { let _ = Command::new("cmd").args(["/C", "start", "", &upd.html_url]).spawn(); }
                        close_upd = true;
                    }
                    if ui.button("Để sau").clicked() { close_upd = true; }
                });
            });
        }
        if close_upd { self.pending_update = None; }
        if let Some(url) = do_update {
            let (tx, rx) = mpsc::channel();
            thread::spawn(move || {
                let res = match download_and_launch_update(&url, |p| { let _ = tx.send(BgEvent::Progress(p)); }) {
                    Ok(()) => OperationResult { success: true, exit_code: 0, error: String::new() },
                    Err(e) => OperationResult { success: false, exit_code: -1, error: e },
                };
                let _ = tx.send(BgEvent::Done(res));
            });
            self.active_job = Some(ActiveJob {
                title: "Đang tải bản cập nhật...".into(),
                description: "Tải WinZ từ GitHub Releases".into(),
                percent: 0.0,
                status: "Đang kết nối GitHub...".into(),
                speed_mbps: 0.0,
                eta_secs: None,
                ctrl: TaskControl::new(),
                rx,
                close_app_on_done: true,
                refresh_on_done: false,
                open_folder_on_done: None,
            });
        }

        // Info Message Dialog
        let mut close_info = false;
        if let Some((title, msg)) = &self.info_message {
            egui::Window::new(title).collapsible(false).resizable(false).anchor(egui::Align2::CENTER_CENTER, Vec2::ZERO).show(ctx, |ui| {
                ui.label(msg);
                ui.add_space(8.0);
                if ui.button("Đóng").clicked() { close_info = true; }
            });
        }
        if close_info { self.info_message = None; }
    }
}

fn draw_progress_ui(ctx: &egui::Context, ui: &mut egui::Ui, job: &ActiveJob, lang: &str) {
    ui.label(RichText::new(&job.description).strong().size(14.0));
    ui.label(RichText::new(&job.status).weak());
    ui.add_space(8.0);

    // Butter-smooth 60 FPS animated progress bar!
    let smooth = ctx.animate_value_with_time(egui::Id::new("winz_prog_smooth"), job.percent / 100.0, 0.22);
    ui.add(egui::ProgressBar::new(smooth).desired_height(18.0).animate(true).text(format!("{}%", job.percent.round() as u32)));
    ui.add_space(8.0);

    ui.horizontal(|ui| {
        let spd = if job.speed_mbps > 0.01 { format!("{} {:.1} MB/s", tr(lang, "lbl_speed"), job.speed_mbps) } else { format!("{} {}", tr(lang, "lbl_speed"), tr(lang, "calculating")) };
        let eta = match job.eta_secs {
            Some(s) => format!("{} {:02}:{:02}", tr(lang, "lbl_eta"), s / 60, s % 60),
            None => format!("{} {}", tr(lang, "lbl_eta"), tr(lang, "calculating")),
        };
        ui.label(spd);
        ui.separator();
        ui.label(eta);
    });
    ui.add_space(12.0);

    ui.horizontal(|ui| {
        if ui.button(tr(lang, "btn_background")).clicked() {
            ctx.send_viewport_cmd(egui::ViewportCommand::Minimized(true));
        }
        ui.with_layout(egui::Layout::right_to_left(egui::Align::Center), |ui| {
            if ui.button(tr(lang, "btn_cancel")).clicked() { job.ctrl.cancel(); }
            let paused = job.ctrl.paused.load(std::sync::atomic::Ordering::SeqCst);
            if ui.button(if paused { tr(lang, "btn_resume") } else { tr(lang, "btn_pause") }).clicked() {
                job.ctrl.toggle_pause();
            }
        });
    });
}

fn apply_theme(ctx: &egui::Context, mode: ThemeMode) {
    ui_theme::apply_fluent_theme(ctx, mode);
}
