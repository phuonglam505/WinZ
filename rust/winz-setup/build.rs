fn main() {
    println!("cargo:rerun-if-changed=../../dist/WinZPayload.zip");
    if std::env::var("CARGO_CFG_TARGET_OS").unwrap_or_default() == "windows" {
        let mut res = winresource::WindowsResource::new();
        res.set_icon("../../assets/icons/WinZ.ico");
        res.set("ProductName", "WinZ Setup");
        res.set("FileDescription", "WinZ v3.0.0 Installer (Rust Native)");
        let _ = res.compile();
    }
}
