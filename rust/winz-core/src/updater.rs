use std::fs::File;
use std::io::{Read, Write};
use std::path::PathBuf;
use std::process::Command;
use std::time::Instant;

use serde::Deserialize;

use crate::sevenzip::{format_size, TransferProgress};

pub const CURRENT_VERSION: &str = "3.0.0";
const LATEST_RELEASE_API: &str = "https://api.github.com/repos/phuonglam505/WinZ/releases/latest";

#[derive(Debug, Clone)]
pub struct UpdateInfo {
    pub tag_name: String,
    pub download_url: Option<String>,
    pub html_url: String,
    pub is_newer: bool,
}

#[derive(Deserialize)]
struct GhRelease {
    tag_name: String,
    html_url: String,
    assets: Vec<GhAsset>,
}

#[derive(Deserialize)]
struct GhAsset {
    name: String,
    browser_download_url: String,
}

fn parse_ver(s: &str) -> (u32, u32, u32) {
    let clean = s.trim().trim_start_matches(['v', 'V']);
    let mut parts = clean.split('.').map(|p| p.parse::<u32>().unwrap_or(0));
    (parts.next().unwrap_or(0), parts.next().unwrap_or(0), parts.next().unwrap_or(0))
}

pub fn check_latest_release() -> Result<UpdateInfo, String> {
    let resp = ureq::get(LATEST_RELEASE_API)
        .set("User-Agent", "WinZ-Updater/3.0.0")
        .set("Accept", "application/vnd.github+json")
        .call()
        .map_err(|e| e.to_string())?;

    let rel: GhRelease = resp.into_json().map_err(|e| e.to_string())?;
    let download_url = rel
        .assets
        .into_iter()
        .find(|a| a.name.to_ascii_lowercase().ends_with(".exe"))
        .map(|a| a.browser_download_url);

    let is_newer = parse_ver(&rel.tag_name) > parse_ver(CURRENT_VERSION);
    Ok(UpdateInfo {
        tag_name: rel.tag_name,
        download_url,
        html_url: rel.html_url,
        is_newer,
    })
}

pub fn download_and_launch_update<F>(url: &str, mut on_progress: F) -> Result<(), String>
where
    F: FnMut(TransferProgress),
{
    let resp = ureq::get(url)
        .set("User-Agent", "WinZ-Updater/3.0.0")
        .call()
        .map_err(|e| e.to_string())?;

    let total: u64 = resp
        .header("Content-Length")
        .and_then(|s| s.parse().ok())
        .unwrap_or(0);

    let dest: PathBuf = std::env::temp_dir().join("WinZ-Setup-Update.exe");
    let mut file = File::create(&dest).map_err(|e| e.to_string())?;
    let mut reader = resp.into_reader();
    let mut buf = [0u8; 65536];
    let mut downloaded: u64 = 0;
    let started = Instant::now();

    loop {
        let n = reader.read(&mut buf).map_err(|e| e.to_string())?;
        if n == 0 {
            break;
        }
        file.write_all(&buf[..n]).map_err(|e| e.to_string())?;
        downloaded += n as u64;

        let pct = if total > 0 { ((downloaded as f32 / total as f32) * 100.0).min(100.0) } else { 0.0 };
        let secs = started.elapsed().as_secs_f64();
        let mbps = if secs > 0.15 { (downloaded as f64 / 1_048_576.0) / secs } else { 0.0 };
        let eta = if total > 0 && mbps > 0.01 && downloaded < total {
            Some((((total - downloaded) as f64 / 1_048_576.0) / mbps) as u64)
        } else {
            None
        };

        on_progress(TransferProgress {
            percent: Some(pct),
            status: format!("Đang tải {} / {}", format_size(downloaded), format_size(total)),
            speed_mbps: mbps,
            eta_secs: eta,
        });
    }
    drop(file);

    Command::new(&dest).spawn().map_err(|e| e.to_string())?;
    Ok(())
}
