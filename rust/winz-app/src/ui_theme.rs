use std::fs;

use eframe::egui::{self, Color32, FontData, FontDefinitions, FontFamily, Rounding, Stroke, Vec2, Visuals};
use winz_core::settings::ThemeMode;

/// Loads Windows native fonts for the active language (plus optional all-script mode for language picker)
/// so Vietnamese, Chinese (SC/TC), Japanese, Korean, Thai, Hindi, and Arabic render with zero tofu boxes.
pub fn load_multilingual_fonts(ctx: &egui::Context, lang: &str, include_picker_scripts: bool) {
    let mut fonts = FontDefinitions::default();
    let mut chain: Vec<String> = Vec::new();

    let mut add_font = |name: &str, path: &str| {
        if let Ok(bytes) = fs::read(path) {
            fonts.font_data.insert(name.to_string(), FontData::from_owned(bytes));
            chain.push(name.to_string());
        }
    };

    // Base Latin + Vietnamese + Cyrillic
    add_font("segoe_ui", r"C:\Windows\Fonts\segoeui.ttf");

    let low = lang.to_ascii_lowercase();
    if low == "th" || include_picker_scripts {
        add_font("thai_ui", r"C:\Windows\Fonts\LeelawUI.ttf");
    }
    if low == "hi" || include_picker_scripts {
        add_font("hindi_ui", r"C:\Windows\Fonts\Nirmala.ttf");
    }
    if low == "zh-cn" || include_picker_scripts {
        add_font("zh_cn", r"C:\Windows\Fonts\msyh.ttc");
    }
    if low == "zh-tw" {
        add_font("zh_tw", r"C:\Windows\Fonts\msjh.ttc");
    }
    if low == "ja" || include_picker_scripts {
        add_font("jp_ui", r"C:\Windows\Fonts\YuGothR.ttc");
    }
    if low == "ko" || include_picker_scripts {
        add_font("ko_ui", r"C:\Windows\Fonts\malgun.ttf");
    }
    if low == "ar" || include_picker_scripts {
        add_font("ar_ui", r"C:\Windows\Fonts\tahoma.ttf");
    }

    let prop = fonts.families.entry(FontFamily::Proportional).or_default();
    for (idx, name) in chain.into_iter().enumerate() {
        prop.insert(idx, name);
    }

    if let Ok(bytes) = fs::read(r"C:\Windows\Fonts\consola.ttf") {
        fonts.font_data.insert("win_mono".into(), FontData::from_owned(bytes));
        fonts.families.entry(FontFamily::Monospace).or_default().insert(0, "win_mono".into());
    }

    ctx.set_fonts(fonts);
}

/// Applies a sleek, modern Windows 11 Fluent visual theme (Light or Dark).
pub fn apply_fluent_theme(ctx: &egui::Context, mode: ThemeMode) {
    let dark = matches!(mode, ThemeMode::Dark);
    let mut visuals = if dark { Visuals::dark() } else { Visuals::light() };

    let accent = if dark { Color32::from_rgb(76, 194, 255) } else { Color32::from_rgb(0, 103, 192) };
    let panel_bg = if dark { Color32::from_rgb(30, 32, 36) } else { Color32::from_rgb(243, 245, 249) };
    let card_bg = if dark { Color32::from_rgb(40, 43, 48) } else { Color32::from_rgb(255, 255, 255) };
    let stroke_col = if dark { Color32::from_rgb(62, 66, 74) } else { Color32::from_rgb(218, 224, 232) };
    let hover_bg = if dark { Color32::from_rgb(52, 56, 64) } else { Color32::from_rgb(233, 239, 248) };

    visuals.window_rounding = Rounding::same(10.0);
    visuals.menu_rounding = Rounding::same(8.0);
    visuals.panel_fill = panel_bg;
    visuals.window_fill = card_bg;
    visuals.extreme_bg_color = card_bg;
    visuals.faint_bg_color = if dark { Color32::from_rgb(35, 38, 43) } else { Color32::from_rgb(248, 250, 252) };
    visuals.selection.bg_fill = Color32::from_rgba_unmultiplied(accent.r(), accent.g(), accent.b(), if dark { 70 } else { 42 });
    visuals.selection.stroke = Stroke::new(1.0, accent);

    visuals.widgets.noninteractive.bg_fill = card_bg;
    visuals.widgets.noninteractive.bg_stroke = Stroke::new(1.0, stroke_col);
    visuals.widgets.noninteractive.rounding = Rounding::same(6.0);

    visuals.widgets.inactive.bg_fill = card_bg;
    visuals.widgets.inactive.weak_bg_fill = card_bg;
    visuals.widgets.inactive.bg_stroke = Stroke::new(1.0, stroke_col);
    visuals.widgets.inactive.rounding = Rounding::same(6.0);

    visuals.widgets.hovered.bg_fill = hover_bg;
    visuals.widgets.hovered.weak_bg_fill = hover_bg;
    visuals.widgets.hovered.bg_stroke = Stroke::new(1.0, accent);
    visuals.widgets.hovered.rounding = Rounding::same(6.0);

    visuals.widgets.active.bg_fill = accent;
    visuals.widgets.active.rounding = Rounding::same(6.0);

    ctx.set_visuals(visuals);

    let mut style = (*ctx.style()).clone();
    style.spacing.item_spacing = Vec2::new(8.0, 6.0);
    style.spacing.button_padding = Vec2::new(12.0, 6.0);
    style.spacing.window_margin = egui::Margin::same(14.0);
    ctx.set_style(style);
}
