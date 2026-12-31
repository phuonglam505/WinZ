#![windows_subsystem = "windows"]

use std::ffi::OsStr;
use std::fs::{self, File};
use std::io::{self, Cursor};
use std::os::windows::ffi::OsStrExt;
use std::os::windows::process::CommandExt;
use std::path::{Path, PathBuf};
use std::process::Command;
use std::sync::mpsc::{self, Receiver};
use std::thread;

use eframe::egui::{self, Color32, FontData, FontDefinitions, FontFamily, RichText};
use windows_sys::Win32::System::Registry::*;

const CREATE_NO_WINDOW: u32 = 0x08000000;
const PAYLOAD_ZIP: &[u8] = include_bytes!("../../../dist/WinZPayload.zip");

const LANGUAGES: &[(&str, &str)] = &[
    ("en", "English (Default)"),
    ("vi", "Tiếng Việt (Vietnamese)"),
    ("zh-CN", "中文 (简体)"),
    ("ja", "日本語"),
    ("ko", "한국어"),
    ("fr", "Français"),
    ("de", "Deutsch"),
    ("es", "Español"),
    ("pt", "Português"),
    ("ru", "Русский"),
];

fn tr(lang: &str, key: &str) -> &'static str {
    let vi = lang.eq_ignore_ascii_case("vi");
    match key {
        "title_in"   => if vi { "Cài đặt WinZ v3.0.0 (Rust)" } else { "WinZ v3.0.0 Setup (Rust Native)" },
        "sub_in"     => if vi { "Siêu nhẹ, siêu mượt • Lõi 7-Zip • 60 Biểu tượng • Không cần .NET" } else { "Ultra-fast Rust Native • 7-Zip Core • 60 Icons • Zero .NET Required" },
        "lang"       => if vi { "Ngôn ngữ cài đặt & ứng dụng:" } else { "Setup & App Language:" },
        "dir"        => if vi { "Thư mục cài đặt:" } else { "Destination folder:" },
        "browse"     => if vi { "Duyệt..." } else { "Browse..." },
        "opt_icons"  => if vi { "Đặt lại 60 biểu tượng tệp nén & ảnh đĩa (.zip, .rar, .7z, .iso, .wim...)" } else { "Reset 60 archive & disk image icons (.zip, .rar, .7z, .iso, .wim...)" },
        "opt_menu"   => if vi { "Thêm trình đơn chuột phải hợp nhất 'WinZ ►' (Giải nén & Nén, 0ms)" } else { "Add unified 'WinZ ►' context menu (Extract & Compress, 0ms)" },
        "opt_win11"  => if vi { "Windows 11: Hiển thị trực tiếp trình đơn đầy đủ ngay khi nhấp phải" } else { "Windows 11: Show full classic context menu directly on right-click" },
        "opt_short"  => if vi { "Tạo lối tắt trên Màn hình chính và Trình đơn Bắt đầu" } else { "Create Desktop and Start Menu shortcuts" },
        "opt_launch" => if vi { "Mở WinZ ngay sau khi cài đặt hoàn tất" } else { "Launch WinZ after installation completes" },
        "btn_in"     => if vi { "Cài đặt ngay" } else { "Install" },
        "btn_cancel" => if vi { "Hủy bỏ" } else { "Cancel" },
        "btn_close"  => if vi { "Hoàn tất" } else { "Finish" },
        "done_in"    => if vi { "Cài đặt WinZ v3.0.0 thành công!" } else { "WinZ v3.0.0 has been installed successfully!" },
        "title_un"   => if vi { "Gỡ cài đặt WinZ v3.0.0" } else { "Uninstall WinZ v3.0.0" },
        "sub_un"     => if vi { "Gỡ bỏ hoàn toàn WinZ, liên kết tệp nén và trình đơn chuột phải" } else { "Completely remove WinZ, file associations, and context menus" },
        "desc_un"    => if vi { "Nhấn 'Gỡ cài đặt' để xóa sạch WinZ khỏi máy tính và khôi phục biểu tượng mặc định của Windows." } else { "Click 'Uninstall' to cleanly remove WinZ from your PC and restore default Windows archive icons." },
        "opt_cfg"    => if vi { "Xóa luôn tệp cấu hình người dùng (%APPDATA%\\WinZ)" } else { "Also remove user settings (%APPDATA%\\WinZ)" },
        "btn_un"     => if vi { "Gỡ cài đặt" } else { "Uninstall" },
        "done_un"    => if vi { "Đã gỡ cài đặt WinZ hoàn toàn khỏi máy tính!" } else { "WinZ has been completely uninstalled!" },
        _ => "",
    }
}

fn main() {
    let is_uninstall = std::env::args().any(|a| a.eq_ignore_ascii_case("--uninstall"));
    let size = if is_uninstall { [500.0, 300.0] } else { [560.0, 440.0] };
    let options = eframe::NativeOptions {
        viewport: egui::ViewportBuilder::default()
            .with_inner_size(size)
            .with_resizable(false)
            .with_title(if is_uninstall { "Uninstall WinZ v3.0.0" } else { "WinZ v3.0.0 Setup" }),
        ..Default::default()
    };

    let _ = eframe::run_native(
        "WinZ Setup",
        options,
        Box::new(move |cc| {
            let mut fonts = FontDefinitions::default();
            if let Ok(bytes) = fs::read(r"C:\Windows\Fonts\segoeui.ttf") {
                fonts.font_data.insert("segoe".into(), FontData::from_owned(bytes));
                fonts.families.entry(FontFamily::Proportional).or_default().insert(0, "segoe".into());
                cc.egui_ctx.set_fonts(fonts);
            }
            cc.egui_ctx.set_visuals(egui::Visuals::light());
            Ok(Box::new(SetupApp::new(is_uninstall)))
        }),
    );
}

enum StepMsg {
    Progress(f32, String),
    Finished(Result<String, String>),
}

struct SetupApp {
    is_uninstall: bool,
    lang: String,
    install_dir: String,
    reset_icons: bool,
    add_menu: bool,
    win11_classic: bool,
    shortcuts: bool,
    launch_after: bool,
    delete_settings: bool,
    progress: f32,
    status: String,
    running: bool,
    done: bool,
    rx: Option<Receiver<StepMsg>>,
}

impl SetupApp {
    fn new(is_uninstall: bool) -> Self {
        let default_dir = std::env::var("LOCALAPPDATA")
            .map(|l| PathBuf::from(l).join("Programs").join("WinZ"))
            .unwrap_or_else(|_| PathBuf::from(r"C:\WinZ"))
            .to_string_lossy()
            .into_owned();
        Self {
            is_uninstall,
            lang: "en".into(), // Default: English!
            install_dir: default_dir,
            reset_icons: true,
            add_menu: true,
            win11_classic: false,
            shortcuts: true,
            launch_after: true,
            delete_settings: false,
            progress: 0.0,
            status: String::new(),
            running: false,
            done: false,
            rx: None,
        }
    }

    fn start_install(&mut self) {
        self.running = true;
        let (tx, rx) = mpsc::channel();
        self.rx = Some(rx);

        let dir = PathBuf::from(self.install_dir.trim());
        let lang = self.lang.clone();
        let reset_icons = self.reset_icons;
        let add_menu = self.add_menu;
        let win11 = self.win11_classic;
        let shortcuts = self.shortcuts;
        let launch = self.launch_after;

        thread::spawn(move || {
            let _ = Command::new("taskkill").creation_flags(CREATE_NO_WINDOW).args(["/F", "/IM", "WinZ.exe"]).status();
            let _ = tx.send(StepMsg::Progress(0.20, "Extracting WinZ (Rust), 7-Zip engine & 60 icons...".into()));

            if let Err(e) = extract_payload(&dir) {
                let _ = tx.send(StepMsg::Finished(Err(e)));
                return;
            }

            // Copy self as Uninstall-WinZ.exe
            if let Ok(self_exe) = std::env::current_exe() {
                let uninst_exe = dir.join("Uninstall-WinZ.exe");
                if self_exe != uninst_exe {
                    let _ = fs::copy(&self_exe, &uninst_exe);
                }
            }

            let exe_path = dir.join("WinZ.exe");
            let ico_path = dir.join("Icons").join("WinZ.ico");
            let uninst_path = dir.join("Uninstall-WinZ.exe");

            if reset_icons || add_menu {
                let _ = tx.send(StepMsg::Progress(0.65, "Registering 60 archive icons & unified context menu...".into()));
                let mut cmd = Command::new(&exe_path);
                cmd.creation_flags(CREATE_NO_WINDOW)
                    .arg("--register-icons")
                    .arg("--silent")
                    .arg(format!("--lang={}", lang));
                if !add_menu { cmd.arg("--no-context-menu"); }
                cmd.arg(if win11 { "--win11-classic" } else { "--win11-modern" });
                let _ = cmd.status();
            }

            let _ = tx.send(StepMsg::Progress(0.85, "Creating shortcuts & registering uninstaller...".into()));
            if shortcuts {
                create_shortcuts(&dir, &exe_path, &ico_path, &uninst_path);
            }
            register_uninstaller(&dir, &ico_path, &uninst_path);

            let _ = tx.send(StepMsg::Progress(1.0, tr(&lang, "done_in").into()));
            if launch && exe_path.exists() {
                let _ = Command::new(&exe_path).spawn();
            }
            let _ = tx.send(StepMsg::Finished(Ok(tr(&lang, "done_in").into())));
        });
    }

    fn start_uninstall(&mut self) {
        self.running = true;
        let (tx, rx) = mpsc::channel();
        self.rx = Some(rx);
        let dir = PathBuf::from(self.install_dir.trim());
        let del_cfg = self.delete_settings;
        let lang = self.lang.clone();

        thread::spawn(move || {
            let _ = tx.send(StepMsg::Progress(0.25, "Removing file associations & context menus...".into()));
            let _ = Command::new("taskkill").creation_flags(CREATE_NO_WINDOW).args(["/F", "/IM", "WinZ.exe"]).status();
            let exe = dir.join("WinZ.exe");
            if exe.exists() {
                let _ = Command::new(&exe).creation_flags(CREATE_NO_WINDOW).arg("--unregister-icons").status();
            }

            let _ = tx.send(StepMsg::Progress(0.65, "Removing shortcuts & registry entries...".into()));
            if let Ok(profile) = std::env::var("USERPROFILE") {
                let _ = fs::remove_file(PathBuf::from(&profile).join("Desktop").join("WinZ.lnk"));
            }
            if let Ok(appdata) = std::env::var("APPDATA") {
                let _ = fs::remove_dir_all(PathBuf::from(&appdata).join("Microsoft\\Windows\\Start Menu\\Programs\\WinZ"));
                if del_cfg {
                    let _ = fs::remove_dir_all(PathBuf::from(&appdata).join("WinZ"));
                }
            }
            reg_delete_tree(r"Software\Microsoft\Windows\CurrentVersion\Uninstall\WinZ");

            // Schedule folder cleanup after exit
            let _ = Command::new("cmd.exe")
                .creation_flags(CREATE_NO_WINDOW)
                .args(["/C", &format!("timeout /t 2 /nobreak >nul & rmdir /s /q \"{}\"", dir.to_string_lossy())])
                .spawn();

            let _ = tx.send(StepMsg::Progress(1.0, tr(&lang, "done_un").into()));
            let _ = tx.send(StepMsg::Finished(Ok(tr(&lang, "done_un").into())));
        });
    }
}

impl eframe::App for SetupApp {
    fn update(&mut self, ctx: &egui::Context, _frame: &mut eframe::Frame) {
        if let Some(rx) = &self.rx {
            ctx.request_repaint_after(std::time::Duration::from_millis(30));
            while let Ok(msg) = rx.try_recv() {
                match msg {
                    StepMsg::Progress(p, s) => { self.progress = p; self.status = s; }
                    StepMsg::Finished(Ok(s)) => { self.running = false; self.done = true; self.status = s; }
                    StepMsg::Finished(Err(e)) => { self.running = false; self.status = format!("Error: {}", e); }
                }
            }
        }

        let lang = self.lang.clone();

        // Top Banner
        egui::TopBottomPanel::top("banner").show(ctx, |ui| {
            let color = if self.is_uninstall { Color32::from_rgb(148, 36, 46) } else { Color32::from_rgb(24, 58, 118) };
            egui::Frame::none().fill(color).inner_margin(16.0).show(ui, |ui| {
                ui.set_min_width(ui.available_width());
                ui.label(RichText::new(if self.is_uninstall { tr(&lang, "title_un") } else { tr(&lang, "title_in") }).color(Color32::WHITE).size(19.0).strong());
                ui.label(RichText::new(if self.is_uninstall { tr(&lang, "sub_un") } else { tr(&lang, "sub_in") }).color(Color32::from_rgb(220, 232, 255)).size(12.0));
            });
        });

        egui::CentralPanel::default().show(ctx, |ui| {
            ui.add_space(6.0);
            ui.horizontal(|ui| {
                ui.label(tr(&lang, "lang"));
                egui::ComboBox::from_id_salt("setup_lang")
                    .selected_text(LANGUAGES.iter().find(|(c, _)| *c == self.lang).map(|(_, l)| *l).unwrap_or("English"))
                    .show_ui(ui, |ui| {
                        for &(code, label) in LANGUAGES {
                            ui.selectable_value(&mut self.lang, code.to_string(), label);
                        }
                    });
            });
            ui.add_space(8.0);

            if !self.is_uninstall {
                ui.label(tr(&lang, "dir"));
                ui.horizontal(|ui| {
                    ui.add_enabled(!self.running, egui::TextEdit::singleline(&mut self.install_dir).desired_width(430.0));
                    if ui.add_enabled(!self.running, egui::Button::new(tr(&lang, "browse"))).clicked() {
                        if let Some(p) = rfd::FileDialog::new().pick_folder() {
                            self.install_dir = p.to_string_lossy().into_owned();
                        }
                    }
                });
                ui.add_space(8.0);
                ui.add_enabled(!self.running, egui::Checkbox::new(&mut self.reset_icons, tr(&lang, "opt_icons")));
                ui.add_enabled(!self.running, egui::Checkbox::new(&mut self.add_menu, tr(&lang, "opt_menu")));
                ui.add_enabled(!self.running, egui::Checkbox::new(&mut self.win11_classic, tr(&lang, "opt_win11")));
                ui.add_enabled(!self.running, egui::Checkbox::new(&mut self.shortcuts, tr(&lang, "opt_short")));
                ui.add_enabled(!self.running, egui::Checkbox::new(&mut self.launch_after, tr(&lang, "opt_launch")));
            } else {
                ui.label(tr(&lang, "desc_un"));
                ui.add_space(8.0);
                ui.add_enabled(!self.running, egui::Checkbox::new(&mut self.delete_settings, tr(&lang, "opt_cfg")));
            }

            ui.add_space(12.0);
            if !self.status.is_empty() {
                ui.label(&self.status);
            }
            let smooth = ctx.animate_value_with_time(egui::Id::new("setup_prog"), self.progress, 0.2);
            ui.add(egui::ProgressBar::new(smooth).desired_height(16.0).animate(self.running));

            ui.add_space(12.0);
            ui.with_layout(egui::Layout::right_to_left(egui::Align::Center), |ui| {
                if self.done {
                    if ui.button(tr(&lang, "btn_close")).clicked() {
                        ctx.send_viewport_cmd(egui::ViewportCommand::Close);
                    }
                } else {
                    if ui.add_enabled(!self.running, egui::Button::new(tr(&lang, "btn_cancel"))).clicked() {
                        ctx.send_viewport_cmd(egui::ViewportCommand::Close);
                    }
                    let btn_lbl = if self.is_uninstall { tr(&lang, "btn_un") } else { tr(&lang, "btn_in") };
                    if ui.add_enabled(!self.running, egui::Button::new(RichText::new(btn_lbl).strong())).clicked() {
                        if self.is_uninstall { self.start_uninstall(); } else { self.start_install(); }
                    }
                }
            });
        });
    }
}

fn extract_payload(dest: &Path) -> Result<(), String> {
    fs::create_dir_all(dest).map_err(|e| e.to_string())?;
    let mut archive = zip::ZipArchive::new(Cursor::new(PAYLOAD_ZIP)).map_err(|e| e.to_string())?;
    for i in 0..archive.len() {
        let mut file = archive.by_index(i).map_err(|e| e.to_string())?;
        let Some(rel) = file.enclosed_name() else { continue; };
        let out_path = dest.join(rel);
        if file.is_dir() {
            fs::create_dir_all(&out_path).map_err(|e| e.to_string())?;
        } else {
            if let Some(p) = out_path.parent() { fs::create_dir_all(p).map_err(|e| e.to_string())?; }
            let mut out_f = File::create(&out_path).map_err(|e| e.to_string())?;
            io::copy(&mut file, &mut out_f).map_err(|e| e.to_string())?;
        }
    }
    Ok(())
}

fn create_shortcuts(dir: &Path, exe: &Path, ico: &Path, uninst: &Path) {
    let esc = |p: &Path| p.to_string_lossy().replace('\'', "''");
    let script = format!(
        "$ws = New-Object -ComObject WScript.Shell; \
         $d = Join-Path ([Environment]::GetFolderPath('Desktop')) 'WinZ.lnk'; \
         $s1 = $ws.CreateShortcut($d); $s1.TargetPath='{exe}'; $s1.WorkingDirectory='{dir}'; $s1.IconLocation='{ico},0'; $s1.Save(); \
         $sm = Join-Path ([Environment]::GetFolderPath('Programs')) 'WinZ'; New-Item -ItemType Directory -Path $sm -Force | Out-Null; \
         $s2 = $ws.CreateShortcut((Join-Path $sm 'WinZ.lnk')); $s2.TargetPath='{exe}'; $s2.WorkingDirectory='{dir}'; $s2.IconLocation='{ico},0'; $s2.Save(); \
         $s3 = $ws.CreateShortcut((Join-Path $sm 'Uninstall WinZ.lnk')); $s3.TargetPath='{uninst}'; $s3.Arguments='--uninstall'; $s3.WorkingDirectory='{dir}'; $s3.IconLocation='{ico},0'; $s3.Save();",
        exe = esc(exe), dir = esc(dir), ico = esc(ico), uninst = esc(uninst)
    );
    let _ = Command::new("powershell.exe")
        .creation_flags(CREATE_NO_WINDOW)
        .args(["-NoProfile", "-Command", &script])
        .status();
}

fn to_wide(s: &str) -> Vec<u16> { OsStr::new(s).encode_wide().chain(std::iter::once(0)).collect() }

fn reg_set_sz(subkey: &str, name: &str, value: &str) {
    let key_w = to_wide(subkey);
    let mut hkey: HKEY = std::ptr::null_mut();
    unsafe {
        if RegCreateKeyW(HKEY_CURRENT_USER, key_w.as_ptr(), &mut hkey) == 0 {
            let n = to_wide(name);
            let v = to_wide(value);
            RegSetValueExW(hkey, n.as_ptr(), 0, REG_SZ, v.as_ptr() as *const u8, (v.len() * 2) as u32);
            RegCloseKey(hkey);
        }
    }
}

fn reg_delete_tree(subkey: &str) {
    let k = to_wide(subkey);
    unsafe { RegDeleteTreeW(HKEY_CURRENT_USER, k.as_ptr()); }
}

fn register_uninstaller(dir: &Path, ico: &Path, uninst: &Path) {
    let k = r"Software\Microsoft\Windows\CurrentVersion\Uninstall\WinZ";
    reg_set_sz(k, "DisplayName", "WinZ");
    reg_set_sz(k, "DisplayVersion", "3.0.0");
    reg_set_sz(k, "Publisher", "WinZ Open Source (phuonglam505)");
    reg_set_sz(k, "DisplayIcon", &ico.to_string_lossy());
    reg_set_sz(k, "InstallLocation", &dir.to_string_lossy());
    reg_set_sz(k, "UninstallString", &format!("\"{}\" --uninstall", uninst.to_string_lossy()));
}
