fn main() {
    if std::env::var("CARGO_CFG_TARGET_OS").unwrap_or_default() == "windows" {
        let mut res = winresource::WindowsResource::new();
        res.set_icon("../../assets/icons/WinZ.ico");
        res.set("ProductName", "WinZ");
        res.set("FileDescription", "WinZ — Trình quản lý nén & giải nén lõi 7-Zip (Rust)");
        res.set("CompanyName", "WinZ Open Source (phuonglam505)");
        let _ = res.compile();
    }
}
