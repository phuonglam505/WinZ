use serde::{Deserialize, Serialize};
use std::fs;
use std::path::PathBuf;

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub enum ContextMenuStyle {
    Cascading,
    Flat,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub enum ThemeMode {
    System,
    Light,
    Dark,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(default)]
pub struct AppSettings {
    pub language: String,
    pub theme: ThemeMode,
    pub enable_context_menu: bool,
    pub menu_style: ContextMenuStyle,
    pub win11_classic_menu: bool,
    pub show_preview: bool,
    pub recent_archives: Vec<String>,
}

impl Default for AppSettings {
    fn default() -> Self {
        Self {
            language: "en".into(),
            theme: ThemeMode::System,
            enable_context_menu: true,
            menu_style: ContextMenuStyle::Cascading,
            win11_classic_menu: false,
            show_preview: true,
            recent_archives: Vec::new(),
        }
    }
}

impl AppSettings {
    pub fn settings_path() -> PathBuf {
        let base = std::env::var("APPDATA")
            .map(PathBuf::from)
            .unwrap_or_else(|_| PathBuf::from("."));
        base.join("WinZ").join("settings.json")
    }

    pub fn load() -> Self {
        let path = Self::settings_path();
        fs::read_to_string(&path)
            .ok()
            .and_then(|s| serde_json::from_str(&s).ok())
            .unwrap_or_default()
    }

    pub fn save(&self) {
        let path = Self::settings_path();
        if let Some(dir) = path.parent() {
            let _ = fs::create_dir_all(dir);
        }
        if let Ok(json) = serde_json::to_string_pretty(self) {
            let _ = fs::write(path, json);
        }
    }

    pub fn add_recent(&mut self, archive_path: &str) {
        self.recent_archives.retain(|r| !r.eq_ignore_ascii_case(archive_path));
        self.recent_archives.insert(0, archive_path.to_string());
        self.recent_archives.truncate(12);
        self.save();
    }
}
