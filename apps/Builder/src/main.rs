#![windows_subsystem = "windows"]

use gpui::App;
use gpui::*;
use gpui_platform::application;
#[cfg(windows)]
use std::os::windows::process::CommandExt;
use std::path::PathBuf;
use std::sync::mpsc as std_mpsc;
use std::thread;
use tokio::sync::mpsc as tokio_mpsc;

const CREATE_NO_WINDOW: u32 = 0x08000000;

mod dism;
pub mod download;
mod fido;
mod hardware;
mod hash_catalog;
mod iso;
mod iso_build;
mod logger;
mod manifest;
mod operation;
mod pipeline;
mod servicing;
mod tweaks;

use dism::{WimImageInfo, WimInspectionResult, inspect_esd_file, inspect_iso_install_wim};
use download::{
    DownloadError, DownloadLanguage, DownloadProgress, DownloadSource, EsdCatalogEntry,
    HashAlgorithm, download_esd, fetch_esd_catalog, find_esd_entry, verify_esd_hash,
};
use hardware::HardwareInfo;
use hash_catalog::{
    DownloadState, HashCatalog, HashLanguage, HashStatus, HashVerification, verify_hash,
};
use iso::{IsoInspection, compute_inspection};
use operation::OperationState;
use pipeline::{PipelinePlan, StepStatus};
use tweaks::{TweakCategory, TweakSelection, generate_autounattend_xml};

fn cat_label_str(cat: TweakCategory) -> &'static str {
    cat.label()
}

// ═══════════════════════════════════════════════════════════════════════════
// DESIGN TOKENS — Premium Luxury Czech Cosmic Theme
// ═══════════════════════════════════════════════════════════════════════════

// Base palette
const COLOR_BG_DEEPEST: u32 = 0x0A0A0F; // Near-black base
const COLOR_BG_DEEP: u32 = 0x11111A; // Card/surface base
const COLOR_BG_ELEVATED: u32 = 0x181824; // Elevated surfaces
const COLOR_BG_HOVER: u32 = 0x1E1E2E; // Hover state
const COLOR_BG_ACTIVE: u32 = 0x242438; // Active/selected state

// Glassmorphism
const COLOR_GLASS_WHITE: u32 = 0xFFFFFF;
const COLOR_GLASS_VIOLET: u32 = 0x9257E8;
const COLOR_GLASS_CYAN: u32 = 0x00D4FF;
const COLOR_GLASS_GREEN: u32 = 0x42B883;
const COLOR_GLASS_AMBER: u32 = 0xF6AD55;
const COLOR_GLASS_RED: u32 = 0xE53E3E;

// Text
const COLOR_TEXT_PRIMARY: u32 = 0xF5F3FA; // Pure white with warmth
const COLOR_TEXT_SECONDARY: u32 = 0xA8A8C0; // Muted silver
const COLOR_TEXT_MUTED: u32 = 0x7A7A9A; // Subtle
const COLOR_TEXT_DISABLED: u32 = 0x5A5A72; // Disabled

// Borders
const COLOR_BORDER_SUBTLE: u32 = 0x2A2A3A; // Hairline borders
const COLOR_BORDER_DEFAULT: u32 = 0x3A3A4E; // Standard borders
const COLOR_BORDER_ACCENT: u32 = 0x9257E8; // Accent borders (violet)
const COLOR_BORDER_SUCCESS: u32 = 0x42B883; // Success borders (green)
const COLOR_BORDER_WARNING: u32 = 0xF6AD55; // Warning borders (amber)
const COLOR_BORDER_ERROR: u32 = 0xE53E3E; // Error borders (red)

// Gradients
const GRADIENT_COSMIC_START: u32 = 0x9257E8; // Deep violet
const GRADIENT_COSMIC_MID: u32 = 0x6D28D9; // Mid violet
const GRADIENT_COSMIC_END: u32 = 0x4C1D95; // Deep purple
const GRADIENT_CYAN_START: u32 = 0x00D4FF; // Bright cyan
const GRADIENT_CYAN_END: u32 = 0x0099CC; // Deep cyan
const GRADIENT_GREEN_START: u32 = 0x42B883; // Emerald
const GRADIENT_GREEN_END: u32 = 0x2E7D32; // Deep emerald
const GRADIENT_AMBER_START: u32 = 0xF6AD55; // Amber
const GRADIENT_AMBER_END: u32 = 0xD97706; // Deep amber

// Spacing scale (8px base)
const SPACE_XS: f32 = 4.0;
const SPACE_SM: f32 = 8.0;
const SPACE_MD: f32 = 16.0;
const SPACE_LG: f32 = 24.0;
const SPACE_XL: f32 = 32.0;
const SPACE_2XL: f32 = 48.0;

// Border radius
const RADIUS_SM: f32 = 6.0;
const RADIUS_MD: f32 = 10.0;
const RADIUS_LG: f32 = 16.0;
const RADIUS_XL: f32 = 24.0;
const RADIUS_FULL: f32 = 9999.0;

// Typography
const TEXT_XS: f32 = 10.0;
const TEXT_SM: f32 = 12.0;
const TEXT_BASE: f32 = 13.0;
const TEXT_LG: f32 = 14.0;
const TEXT_XL: f32 = 16.0;
const TEXT_2XL: f32 = 20.0;
const TEXT_3XL: f32 = 24.0;
const TEXT_4XL: f32 = 32.0;

// Shadow layers
fn shadow_subtle() -> Vec<BoxShadow> {
    vec![BoxShadow {
        color: rgba(0x00000033).into(),
        offset: point(px(0.0), px(1.0)),
        blur_radius: px(2.0),
        spread_radius: px(0.0),
        inset: false,
    }]
}
fn shadow_soft() -> Vec<BoxShadow> {
    vec![BoxShadow {
        color: rgba(0x00000044).into(),
        offset: point(px(0.0), px(4.0)),
        blur_radius: px(12.0),
        spread_radius: px(-2.0),
        inset: false,
    }]
}
fn shadow_medium() -> Vec<BoxShadow> {
    vec![BoxShadow {
        color: rgba(0x00000055).into(),
        offset: point(px(0.0), px(8.0)),
        blur_radius: px(24.0),
        spread_radius: px(-4.0),
        inset: false,
    }]
}
fn shadow_glow_violet() -> Vec<BoxShadow> {
    vec![BoxShadow {
        color: rgba(0x9257E844).into(),
        offset: point(px(0.0), px(0.0)),
        blur_radius: px(24.0),
        spread_radius: px(0.0),
        inset: false,
    }]
}
fn shadow_glow_cyan() -> Vec<BoxShadow> {
    vec![BoxShadow {
        color: rgba(0x00D4FF44).into(),
        offset: point(px(0.0), px(0.0)),
        blur_radius: px(24.0),
        spread_radius: px(0.0),
        inset: false,
    }]
}

/// Convert 0xRRGGBB or 0xRRGGBBAA to Rgba
fn rgba(hex: u32) -> Rgba {
    let r = ((hex >> 24) & 0xFF) as f32 / 255.0;
    let g = ((hex >> 16) & 0xFF) as f32 / 255.0;
    let b = ((hex >> 8) & 0xFF) as f32 / 255.0;
    let a = (hex & 0xFF) as f32 / 255.0;
    Rgba { r, g, b, a }
}

/// Convert 0xRRGGBB to opaque Rgba (alpha = 1.0)
fn rgb(hex: u32) -> Rgba {
    rgba((hex << 8) | 0xFF)
}

/// Convert 0xRRGGBB to Rgba with custom alpha
fn rgb_a(hex: u32, alpha: f32) -> Rgba {
    let r = ((hex >> 16) & 0xFF) as f32 / 255.0;
    let g = ((hex >> 8) & 0xFF) as f32 / 255.0;
    let b = (hex & 0xFF) as f32 / 255.0;
    Rgba { r, g, b, a: alpha }
}

#[derive(Clone, Copy, PartialEq, Eq)]
enum WizardStep {
    Home,
    SourceChoice,
    Inspection,
    Tweaks,
    Build,
    Completion,
    Settings,
    About,
}

#[derive(Clone, Debug, PartialEq, Eq)]
struct DebugElement {
    id: String,
    class: Option<String>,
    name: String,
    step: String,
}

#[derive(Clone)]
struct IsoSelection {
    path: Option<PathBuf>,
    name: Option<String>,
    size_bytes: Option<u64>,
    error: Option<String>,
    inspection: Option<IsoInspection>,
}

impl IsoSelection {
    fn empty() -> Self {
        Self {
            path: None,
            name: None,
            size_bytes: None,
            error: None,
            inspection: None,
        }
    }
    fn is_valid(&self) -> bool {
        self.path.is_some() && self.error.is_none()
    }
}

#[derive(Clone, serde::Serialize, serde::Deserialize, Default)]
struct AppSettings {
    #[serde(default)]
    debug_mode: bool,
    #[serde(default)]
    work_dir: String,
    #[serde(default = "default_prep_lang")]
    prep_language: String,
}

fn default_prep_lang() -> String { "cs-CZ".to_string() }

impl AppSettings {
    fn path() -> std::path::PathBuf {
        let base = dirs::data_local_dir().unwrap_or_else(|| std::path::PathBuf::from("."));
        base.join("NØVA OS").join("settings.json")
    }
    fn load() -> Self {
        let p = Self::path();
        if let Ok(data) = std::fs::read_to_string(&p) {
            serde_json::from_str(&data).unwrap_or_default()
        } else {
            Self::default()
        }
    }
    fn save(&self) {
        let p = Self::path();
        if let Some(parent) = p.parent() { let _ = std::fs::create_dir_all(parent); }
        if let Ok(json) = serde_json::to_string_pretty(self) { let _ = std::fs::write(&p, json); }
    }
}

struct NovaBuilderApp {
    current_step: WizardStep,
    iso: IsoSelection,
    tweak_selection: TweakSelection,
    plan_message: Option<String>,
    hw: Option<HardwareInfo>,
    hw_loading: bool,
    hw_requested: bool,
    iso_loading: bool,
    hw_receiver: Option<std_mpsc::Receiver<HardwareInfo>>,
    sha_receiver: Option<std_mpsc::Receiver<IsoInspection>>,
    dism_receiver: Option<std_mpsc::Receiver<WimInspectionResult>>,
    catalog: Option<HashCatalog>,
    hash_verification: Option<HashVerification>,
    download_state: DownloadState,
    language: HashLanguage,
    operation: OperationState,
    // Download state
    download_progress: Option<DownloadProgress>,
    download_progress_rx: Option<tokio_mpsc::Receiver<DownloadProgress>>,
    download_cancel_tx: Option<tokio_mpsc::Sender<()>>,
    download_lang: DownloadLanguage,
    download_blocked: bool,
    download_blocked_reason: Option<String>,
    download_url: Option<String>,
    download_source: DownloadSource,
    // ESD state
    esd_catalog: Option<Vec<EsdCatalogEntry>>,
    esd_catalog_error: Option<String>,
    esd_selected_entry: Option<EsdCatalogEntry>,
    esd_catalog_loading: bool,
    esd_lang_menu_open: bool,
    // DISM inspection state
    dism_inspection_loading: bool,
    dism_esd_result: Option<WimInspectionResult>,
    dism_iso_result: Option<WimInspectionResult>,
    dism_error: Option<String>,
    // Auto-inspection state
    iso_inspection_complete: bool,
    dism_inspection_complete: bool,
    source_ready: bool,
    // TPM bypass
    tpm_ok: bool,
    tpm_bypass_enabled: bool,
    tpm_bypass_popup: bool,
    uac_helper_status: Option<String>,
    uac_helper_rx: Option<std_mpsc::Receiver<String>>,
    // Debug mode
    debug_mode: bool,
    debug_mouse: Option<(f32, f32)>,
    debug_last: Option<String>,
}

impl NovaBuilderApp {
    fn validate_iso_path(&mut self, path: PathBuf, _cx: &mut Context<Self>) {
        logger::info("iso", "validate_iso_path", "start", None, None, None);
        self.hash_verification = None;
        self.iso_inspection_complete = false;
        self.dism_inspection_complete = false;
        self.source_ready = false;
        self.dism_iso_result = None;
        self.dism_error = None;

        if !path.exists() {
            self.iso = IsoSelection {
                path: Some(path),
                name: None,
                size_bytes: None,
                error: Some("Soubor neexistuje.".to_string()),
                inspection: None,
            };
            return;
        }
        if !path.is_file() {
            self.iso = IsoSelection {
                path: Some(path),
                name: None,
                size_bytes: None,
                error: Some("Vybraná cesta není soubor.".to_string()),
                inspection: None,
            };
            return;
        }
        let ext = path
            .extension()
            .and_then(|e| e.to_str())
            .unwrap_or("")
            .to_lowercase();
        if ext != "iso" {
            self.iso = IsoSelection {
                path: Some(path),
                name: None,
                size_bytes: None,
                error: Some("Soubor nemá příponu .iso.".to_string()),
                inspection: None,
            };
            return;
        }
        let name = path
            .file_name()
            .and_then(|n| n.to_str())
            .unwrap_or("unknown.iso")
            .to_string();
        match std::fs::metadata(&path) {
            Ok(m) => {
                self.iso = IsoSelection {
                    path: Some(path.clone()),
                    name: Some(name),
                    size_bytes: Some(m.len()),
                    error: None,
                    inspection: None,
                };
                self.iso_loading = true;
                self.operation = OperationState::running();
                let (tx, rx) = std_mpsc::channel();
                self.sha_receiver = Some(rx);
                let path_worker = path.clone();
                thread::spawn(move || {
                    let started = std::time::Instant::now();
                    let inspection = compute_inspection(&path_worker);
                    logger::info(
                        "iso",
                        "compute_inspection",
                        "ok",
                        Some(started.elapsed().as_millis()),
                        None,
                        None,
                    );
                    let _ = tx.send(inspection);
                });
            }
            Err(e) => {
                self.iso = IsoSelection {
                    path: Some(path),
                    name: None,
                    size_bytes: None,
                    error: Some(format!("Nelze přečíst soubor: {}", e)),
                    inspection: None,
                };
                self.operation =
                    OperationState::fail(operation::OperationError::new("io_error", e.to_string()));
            }
        }
    }

    fn begin_hw_check(&mut self) {
        if self.hw_requested {
            return;
        }
        self.hw_requested = true;
        self.hw_loading = true;
        logger::info("hw", "check_start", "started", None, None, None);
        let (tx, rx) = std_mpsc::channel();
        self.hw_receiver = Some(rx);
        thread::spawn(move || {
            let started = std::time::Instant::now();
            let hw = HardwareInfo::gather();
            let total = started.elapsed().as_millis();
            logger::info("hw", "cpu", "ok", Some(total / 6), None, None);
            logger::info("hw", "ram", "ok", Some(total / 6), None, None);
            logger::info("hw", "disk", "ok", Some(total / 6), None, None);
            logger::info("hw", "tpm", "ok", Some(total / 6), None, None);
            logger::info("hw", "secure_boot", "ok", Some(total / 6), None, None);
            logger::info("hw", "uefi", "ok", Some(total / 6), None, None);
            logger::info("hw", "check_end", "ok", Some(total), None, None);
            let _ = tx.send(hw);
        });
    }

    fn format_size(bytes: u64) -> String {
        if bytes >= 1024 * 1024 * 1024 {
            format!("{:.2} GB", bytes as f64 / (1024.0 * 1024.0 * 1024.0))
        } else if bytes >= 1024 * 1024 {
            format!("{:.1} MB", bytes as f64 / (1024.0 * 1024.0))
        } else {
            format!("{} B", bytes)
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // COMPONENT BUILDERS — Reusable UI primitives
    // ═══════════════════════════════════════════════════════════════════════════

    fn glass_card(&self, elevated: bool) -> Div {
        let bg = if elevated {
            rgb(COLOR_BG_ELEVATED)
        } else {
            rgb(COLOR_BG_DEEP)
        };
        div()
            .bg(bg)
            .rounded_md() // Subtle roundness
            .border(px(1.0))
            .border_color(rgb(COLOR_BORDER_SUBTLE)) // Jemnější okraje
            .shadow(shadow_subtle()) // Jemnější stíny
    }

    fn glass_card_accent(&self, accent_color: u32) -> Div {
        div()
            .bg(rgb(COLOR_BG_DEEP))
            .rounded_md()
            .border(px(1.0))
            .border_color(rgba(accent_color))
            .shadow(shadow_subtle())
    }

    fn section_header(
        &self,
        title: impl Into<String>,
        subtitle: Option<impl Into<String>>,
    ) -> impl IntoElement {
        let title = title.into();
        let subtitle = subtitle.map(|s| s.into());
        div()
            .flex()
            .flex_col()
            .gap(px(SPACE_XS))
            .child(
                div()
                    .text_size(px(TEXT_2XL))
                    .font_weight(FontWeight::BOLD)
                    .text_color(rgb(COLOR_TEXT_PRIMARY))
                    .child(title),
            )
            .child(if let Some(sub) = subtitle {
                div()
                    .text_size(px(TEXT_BASE))
                    .text_color(rgb(COLOR_TEXT_SECONDARY))
                    .whitespace_normal()
                    .child(sub)
                    .into_any_element()
            } else {
                div().into_any_element()
            })
    }

    fn badge(&self, text: impl Into<String>, variant: BadgeVariant) -> impl IntoElement {
        let text = text.into();
        let (bg, border, text_color) = match variant {
            BadgeVariant::Success => (
                rgb_a(COLOR_GLASS_GREEN, 0.15),
                rgb_a(COLOR_BORDER_SUCCESS, 0.5),
                rgb(COLOR_GLASS_GREEN),
            ),
            BadgeVariant::Warning => (
                rgb_a(COLOR_GLASS_AMBER, 0.15),
                rgb_a(COLOR_BORDER_WARNING, 0.5),
                rgb(COLOR_GLASS_AMBER),
            ),
            BadgeVariant::Error => (
                rgb_a(COLOR_GLASS_RED, 0.15),
                rgb_a(COLOR_BORDER_ERROR, 0.5),
                rgb(COLOR_GLASS_RED),
            ),
            BadgeVariant::Info => (
                rgb_a(COLOR_GLASS_CYAN, 0.15),
                rgb_a(COLOR_GLASS_CYAN, 0.5),
                rgb(COLOR_GLASS_CYAN),
            ),
            BadgeVariant::Violet => (
                rgb_a(COLOR_GLASS_VIOLET, 0.15),
                rgb_a(COLOR_BORDER_ACCENT, 0.5),
                rgb(COLOR_GLASS_VIOLET),
            ),
            BadgeVariant::Neutral => (
                rgb(COLOR_BG_HOVER),
                rgb(COLOR_BORDER_DEFAULT),
                rgb(COLOR_TEXT_SECONDARY),
            ),
            BadgeVariant::Primary => (
                rgb_a(COLOR_GLASS_VIOLET, 0.2),
                rgb(COLOR_BORDER_ACCENT),
                rgb(COLOR_TEXT_PRIMARY),
            ),
        };
        div()
            .px(px(SPACE_MD))
            .py(px(SPACE_XS))
            .bg(bg)
            .rounded_full()
            .border(px(1.0))
            .border_color(border)
            .text_size(px(TEXT_XS))
            .font_weight(FontWeight::BOLD)
            .text_color(text_color)
            .child(text)
    }

    fn btn_primary(&self, label: impl Into<String>, disabled: bool) -> Div {
        let label = label.into();
        if disabled {
            div()
                .px(px(SPACE_LG))
                .py(px(SPACE_MD))
                .rounded_lg()
                .bg(rgb(COLOR_BG_HOVER))
                .border(px(1.0))
                .border_color(rgb(COLOR_BORDER_DEFAULT))
                .text_color(rgb(COLOR_TEXT_DISABLED))
                .font_weight(FontWeight::BOLD)
                .text_size(px(TEXT_BASE))
                .cursor_pointer()
                .child(label)
        } else {
            div()
                .px(px(SPACE_LG))
                .py(px(SPACE_MD))
                .rounded_lg()
                .bg(rgb(COLOR_GLASS_VIOLET))
                .shadow(shadow_glow_violet())
                .text_color(rgb(COLOR_TEXT_PRIMARY))
                .font_weight(FontWeight::BOLD)
                .text_size(px(TEXT_BASE))
                .cursor_pointer()
                .hover(|s| s.opacity(0.92))
                .child(label)
        }
    }

    fn btn_secondary(&self, label: impl Into<String>, disabled: bool) -> Div {
        let label = label.into();
        if disabled {
            div()
                .px(px(SPACE_LG))
                .py(px(SPACE_MD))
                .rounded_lg()
                .bg(rgb(COLOR_BG_HOVER))
                .border(px(1.0))
                .border_color(rgb(COLOR_BORDER_DEFAULT))
                .text_color(rgb(COLOR_TEXT_DISABLED))
                .font_weight(FontWeight::BOLD)
                .text_size(px(TEXT_BASE))
                .cursor_pointer()
                .child(label)
        } else {
            div()
                .px(px(SPACE_LG))
                .py(px(SPACE_MD))
                .rounded_lg()
                .bg(rgb(COLOR_BG_ELEVATED))
                .border(px(1.0))
                .border_color(rgb(COLOR_BORDER_DEFAULT))
                .text_color(rgb(COLOR_TEXT_PRIMARY))
                .font_weight(FontWeight::BOLD)
                .text_size(px(TEXT_BASE))
                .cursor_pointer()
                .hover(|s| {
                    s.bg(rgb(COLOR_BG_HOVER))
                        .border_color(rgb(COLOR_BORDER_ACCENT))
                })
                .child(label)
        }
    }

    fn btn_ghost(&self, label: impl Into<String>, disabled: bool) -> Div {
        let label = label.into();
        if disabled {
            div()
                .px(px(SPACE_MD))
                .py(px(SPACE_SM))
                .rounded_md()
                .font_weight(FontWeight::MEDIUM)
                .text_size(px(TEXT_SM))
                .cursor_pointer()
                .text_color(rgb(COLOR_TEXT_DISABLED))
                .child(label)
        } else {
            div()
                .px(px(SPACE_MD))
                .py(px(SPACE_SM))
                .rounded_md()
                .font_weight(FontWeight::MEDIUM)
                .text_size(px(TEXT_SM))
                .cursor_pointer()
                .text_color(rgb(COLOR_TEXT_SECONDARY))
                .hover(|s| {
                    s.bg(rgb(COLOR_BG_HOVER))
                        .text_color(rgb(COLOR_TEXT_PRIMARY))
                })
                .child(label)
        }
    }

    fn progress_bar(&self, percent: f64, accent_color: u32) -> impl IntoElement {
        let pct = percent.min(100.0).max(0.0) as f32;
        div()
            .flex()
            .flex_col()
            .gap(px(SPACE_XS))
            .child(
                div()
                    .flex()
                    .flex_row()
                    .justify_between()
                    .child(
                        div()
                            .text_size(px(TEXT_XS))
                            .font_weight(FontWeight::BOLD)
                            .text_color(rgb(COLOR_TEXT_PRIMARY))
                            .child(format!("{:.1}%", percent)),
                    )
                    .child(
                        div()
                            .text_size(px(TEXT_XS))
                            .text_color(rgb(COLOR_TEXT_MUTED))
                            .child("PROGRES"),
                    ),
            )
            .child(
                div()
                    .h(px(6.0))
                    .bg(rgb(COLOR_BG_DEEPEST))
                    .rounded_full()
                    .overflow_hidden()
                    .child(
                        div()
                            .h_full()
                            .w(px((pct / 100.0) * 100.0))
                            .bg(linear_gradient(
                                90.0,
                                linear_color_stop(rgba(accent_color), 0.0),
                                linear_color_stop(rgba(accent_color).alpha(0.7), 1.0),
                            ))
                            .rounded_full(),
                    ),
            )
    }

    fn info_row(&self, label: impl Into<String>, value: impl Into<String>) -> impl IntoElement {
        let label = label.into();
        let value = value.into();
        div()
            .flex()
            .flex_row()
            .items_center()
            .justify_between()
            .py(px(SPACE_SM))
            .child(
                div()
                    .text_size(px(TEXT_SM))
                    .text_color(rgb(COLOR_TEXT_MUTED))
                    .child(label),
            )
            .child(
                div()
                    .text_size(px(TEXT_SM))
                    .font_weight(FontWeight::MEDIUM)
                    .text_color(rgb(COLOR_TEXT_PRIMARY))
                    .whitespace_normal()
                    .child(value),
            )
    }

    fn divider(&self) -> impl IntoElement {
        div()
            .h(px(1.0))
            .bg(rgb(COLOR_BORDER_SUBTLE))
            .my(px(SPACE_SM))
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // STEP RENDERERS
    // ═══════════════════════════════════════════════════════════════════════════

    fn render_home_step(&self) -> impl IntoElement {
        div()
            .flex()
            .flex_col()
            .gap(px(SPACE_LG))
            .w_full()
            .min_w_0()
            .child(
                div()
                    .flex()
                    .flex_col()
                    .gap(px(SPACE_XS))
                    
                    .child(div().text_size(px(TEXT_2XL)).font_weight(FontWeight::BOLD).text_color(rgb(COLOR_TEXT_PRIMARY)).child("Domů"))
                            .child(div().text_size(px(TEXT_BASE)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child("Offline nástroj pro úpravu instalačních ISO operačního systému Windows 11 Pro x64. Your setup. Your experience."))
                    .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_MUTED)).whitespace_normal().child("Úprava ISO probíhá přes elevovaný helper (UAC) s DISM mount/commit/export; tweaky a debloat se aplikují po potvrzení. Původní ISO je vždy zachováno."))
            )
            .child(
                self.glass_card(true)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_SM))
                            .child(self.section_header("Kontrola hardwaru (HW check)", None::<String>))
                            .child(self.divider())
                            .child(
                                div()
                                    .flex()
                                    .flex_col()
                                    .gap(px(SPACE_SM))
                                    .children([
                                        self.render_hw_row("CPU", &self.format_hw_cpu(), self.hw_cpu_ok()),
                                        self.render_hw_row("RAM", &self.format_hw_ram(), self.hw_ram_ok()),
                                        self.render_hw_row("Disk", &self.format_hw_disk(), self.hw_disk_ok()),
                                        self.render_hw_row("TPM 2.0", &self.format_hw_tpm(), self.hw_tpm_ok()),
                                        self.render_hw_row("Secure Boot", &self.format_hw_secure_boot(), self.hw_secure_boot_ok()),
                                        self.render_hw_row("UEFI", &self.format_hw_uefi(), self.hw_uefi_ok()),
                                    ])
                            )
                    )
            )
            .child(
                self.glass_card(false)
                    .p(px(SPACE_LG))
                    .text_size(px(TEXT_SM))
                    .text_color(rgb(COLOR_TEXT_SECONDARY))
                    .whitespace_normal()
                    .child(
                        if self.hw_loading {
                            "Spouštím HW check… (CPU, RAM, disk, TPM, Secure Boot, UEFI — asynchronně, obrazovka zůstane odpovědná).".to_string()
                        } else if !self.hw_requested {
                            "HW check dosud nebyl spuštěn. Spustí se při dalším zobrazení této obrazovky.".to_string()
                        } else if let Some(note) = &self.hw.as_ref().and_then(|h| h.note.clone()) {
                            format!("HW check: {}", note)
                        } else {
                            "HW check dokončen — hodnoty jsou z vašeho systému, ne statické údaje.".to_string()
                        }
                    )
            )
    }

    fn format_hw_cpu(&self) -> String {
        self.hw.as_ref().map_or("—".to_string(), |h| h.format_cpu())
    }
    fn format_hw_ram(&self) -> String {
        self.hw.as_ref().map_or("—".to_string(), |h| h.format_ram())
    }
    fn format_hw_disk(&self) -> String {
        self.hw
            .as_ref()
            .map_or("—".to_string(), |h| h.format_disk())
    }
    fn format_hw_tpm(&self) -> String {
        self.hw.as_ref().map_or("—".to_string(), |h| h.format_tpm())
    }
    fn format_hw_secure_boot(&self) -> String {
        self.hw
            .as_ref()
            .map_or("—".to_string(), |h| h.format_secure_boot())
    }
    fn format_hw_uefi(&self) -> String {
        self.hw
            .as_ref()
            .map_or("—".to_string(), |h| h.format_uefi())
    }
    fn hw_cpu_ok(&self) -> bool {
        self.hw.as_ref().map_or(false, |h| h.cpu_ok())
    }
    fn hw_ram_ok(&self) -> bool {
        self.hw.as_ref().map_or(false, |h| h.ram_ok())
    }
    fn hw_disk_ok(&self) -> bool {
        self.hw.as_ref().map_or(false, |h| h.disk_ok())
    }
    fn hw_tpm_ok(&self) -> bool {
        self.hw.as_ref().map_or(false, |h| h.tpm_ok())
    }
    fn hw_secure_boot_ok(&self) -> bool {
        self.hw.as_ref().map_or(false, |h| h.secure_boot_ok())
    }
    fn hw_uefi_ok(&self) -> bool {
        self.hw.as_ref().map_or(false, |h| h.uefi_ok())
    }

    fn render_hw_row(
        &self,
        label: impl Into<String>,
        value: impl Into<String>,
        ok: bool,
    ) -> impl IntoElement {
        let label = label.into();
        let value = value.into();
        div()
            .flex()
            .flex_row()
            .items_center()
            .justify_between()
            .px(px(SPACE_MD))
            .py(px(SPACE_SM))
            .bg(rgb(COLOR_BG_DEEP))
            .rounded_md()
            .border(px(1.0))
            .border_color(rgb(COLOR_BORDER_SUBTLE))
            .child(
                div()
                    .flex()
                    .flex_row()
                    .items_center()
                    .gap(px(SPACE_MD))
                    .min_w_0()
                    .child(
                        // Status tečka
                        div().size(px(8.0)).rounded_full().bg(if ok {
                            rgb(COLOR_GLASS_GREEN)
                        } else {
                            rgb(COLOR_TEXT_MUTED)
                        }),
                    )
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .min_w_0()
                            .child(
                                div()
                                    .text_size(px(TEXT_BASE))
                                    .font_weight(FontWeight::BOLD)
                                    .text_color(rgb(COLOR_TEXT_PRIMARY))
                                    .child(label),
                            )
                            .child(
                                div()
                                    .text_size(px(TEXT_SM))
                                    .text_color(rgb(COLOR_TEXT_SECONDARY))
                                    .whitespace_nowrap()
                                    .overflow_hidden()
                                    .text_ellipsis()
                                    .child(value),
                            ),
                    ),
            )
    }

    fn render_source_choice_step(&mut self, cx: &mut Context<Self>) -> impl IntoElement {
        // Auto-load ESD catalog on first render if not loaded
        if self.esd_catalog.is_none() && !self.esd_catalog_loading {
            self.esd_catalog_loading = true;
            let (tx, rx) = tokio::sync::oneshot::channel();
            std::thread::spawn(move || {
                let started = std::time::Instant::now();
                let result = (|| {
                    let rt = tokio::runtime::Runtime::new()
                        .map_err(|e| download::DownloadError::NetworkError(format!("Tokio runtime: {e}")))?;
                    let client = reqwest::Client::builder()
                        .user_agent("NVA-OS-Builder/0.1 (+offline build tool)")
                        .timeout(std::time::Duration::from_secs(30))
                        .build()
                        .map_err(|e| download::DownloadError::NetworkError(format!("HTTP klient se nepodařilo vytvořit: {e}")))?;
                    rt.block_on(download::fetch_esd_catalog(&client))
                })();
                logger::info(
                    "esd",
                    "fetch_catalog",
                    "ok",
                    Some(started.elapsed().as_millis()),
                    None,
                    None,
                );
                let _ = tx.send(result);
            });
            let task = cx.spawn(async move |this, cx| {
                let result = rx.await;
                this.update(cx, |this, cx| {
                    this.esd_catalog_loading = false;
                    match result {
                        Ok(Ok(catalog)) => {
                            this.esd_catalog = Some(catalog.clone());
                            this.esd_catalog_error = None;
                            if this.esd_selected_entry.is_none() {
                                if let Some(entry) = catalog.iter().find(|e| e.language.eq_ignore_ascii_case("cs-cz")) {
                                    this.esd_selected_entry = Some(entry.clone());
                                    this.download_url = Some(entry.esd_url.clone());
                                }
                            }
                        }
                        Ok(Err(e)) => this.esd_catalog_error = Some(e.to_string()),
                        Err(_) => this.esd_catalog_error = Some("Katalog se nepodařilo načíst.".to_string()),
                    }
                    cx.notify();
                });
            });
            task.detach();
        }

        let iso = self.iso.clone();
        let has_iso = iso.name.is_some();

        div()
            .flex()
            .flex_col()
            .gap(px(SPACE_LG))
            .w_full()
            .min_w_0()
            .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_MUTED)).whitespace_normal().child("Vyber existující Windows 11 ISO soubor nebo stáhněte oficiální build z Microsoftu. Inspekce a hash proběhne v samostatném kroku."))
            .child(
                self.glass_card(true)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_MD))
                            .child(self.section_header("Lokální ISO soubor", None::<String>))
                            .child(
                                div()
                                    .flex()
                                    .flex_row()
                                    .gap(px(SPACE_MD))
                                    .flex_wrap()
                                    .child(
                                        self.btn_primary("Vybrat ISO soubor…", false)
                                            .id("pick-iso-btn")
                                            .on_click(cx.listener(move |this, _, _, cx| { open_iso_dialog(this, cx); cx.notify(); }))
                                    )
                                    .child(
                                        if let (Some(name), Some(size)) = (&iso.name, iso.size_bytes) {
                                            div()
                                                .flex()
                                                .flex_row()
                                                .items_center()
                                                .gap(px(SPACE_MD))
                                                .flex_1()
                                                .min_w_0()
                                                .px(px(SPACE_MD))
                                                .py(px(SPACE_SM))
                                                .bg(rgb_a(COLOR_GLASS_VIOLET, 0.1))
                                                .rounded_lg()
                                                .border(px(1.0))
                                                .border_color(rgb_a(COLOR_BORDER_ACCENT, 0.5))
                                                .text_color(rgb(COLOR_GLASS_VIOLET))
                                                .font_weight(FontWeight::BOLD)
                                                .text_size(px(TEXT_BASE))
                                                .child(format!("Vybráno: {} ({})", name, NovaBuilderApp::format_size(size)))
                                                .into_any_element()
                                        } else {
                                            div().child("Žádné ISO není vybráno.").text_color(rgb(COLOR_TEXT_MUTED)).into_any_element()
                                        }
                                    ),
                            )
                    )
            )
            .child(
                self.glass_card(true)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_MD))
                            .child(self.section_header("Stáhnout oficiální build z Microsoftu", None::<String>))
                            .child(div().text_size(px(TEXT_BASE)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child("Stáhneme Windows 11 Pro x64 v zvoleném jazyce. Zdroj je vždy oficiální Microsoft; hash zkontrolujeme automaticky. Soubor se uloží do složky Stažené soubory."))
                            // Auto-load ESD catalog
                            .child(
                                if self.esd_catalog_loading {
                                    div().text_color(rgb(COLOR_TEXT_SECONDARY)).child("Načítání ESD katalogu z Microsoftu…").into_any_element()
                                } else if let Some(catalog) = &self.esd_catalog {
                                    div().text_color(rgb(COLOR_GLASS_GREEN)).child(format!("Katalog načten ({} položek).", catalog.len())).into_any_element()
                                } else {
                                    // trigger auto-load
                                    div().text_color(rgb(COLOR_TEXT_MUTED)).child("Načítám ESD katalog…").into_any_element()
                                }
                            )
                            .children(self.esd_catalog_error.iter().map(|error| {
                                div().text_color(rgb(COLOR_GLASS_RED)).whitespace_normal().child(format!("Katalog se nepodařilo načíst: {error}"))
                            }))
                            // Language dropdown buttons
                            .child(
                                if let Some(catalog) = &self.esd_catalog {
                                    let mut langs: Vec<String> = catalog.iter().map(|e| e.language.clone()).collect();
                                    langs.sort();
                                    langs.dedup();
                                    let selected_language = self.esd_selected_entry.as_ref().map(|e| e.language.clone()).unwrap_or_else(|| "cs-cz".to_string());
                                    let open = self.esd_lang_menu_open;
                                    div()
                                        .flex()
                                        .flex_col()
                                        .gap(px(SPACE_MD))
                                        // Dropdown trigger
                                        .child(
                                            div()
                                                .id("lang-dropdown-trigger")
                                                .px(px(SPACE_LG))
                                                .py(px(SPACE_MD))
                                                .bg(rgb(COLOR_BG_ELEVATED))
                                                .rounded_lg()
                                                .border(px(1.0))
                                                .border_color(rgb(COLOR_BORDER_DEFAULT))
                                                .text_color(rgb(COLOR_TEXT_PRIMARY))
                                                .font_weight(FontWeight::BOLD)
                                                .cursor_pointer()
                                                .hover(|s| s.bg(rgb_a(COLOR_GLASS_VIOLET, 0.1)))
                                                .on_click(cx.listener(|this, _, _, cx| {
                                                    this.esd_lang_menu_open = !this.esd_lang_menu_open;
                                                    cx.notify();
                                                }))
                                                .child(format!("{} ▾", language_display(&selected_language)))
                                                .into_any_element()
                                        )
                                        // Dropdown menu list
                                        .child(
                                            if open {
                                                div()
                                                    .id("esd-lang-menu")
                                                    .flex()
                                                    .flex_col()
                                                    .gap(px(SPACE_XS))
                                                    .p(px(SPACE_SM))
                                                    .max_h(px(300.0))
                                                    .overflow_y_scroll()
                                                    .bg(rgb(COLOR_BG_ELEVATED))
                                                    .rounded_lg()
                                                    .border(px(1.0))
                                                    .border_color(rgb(COLOR_BORDER_DEFAULT))
                                                    .children(
                                                        langs.iter().map(|lang| {
                                                            let active = selected_language.as_str() == lang.as_str();
                                                            let lang_clone = lang.clone();
                                                            div()
                                                                .px(px(SPACE_MD))
                                                                .py(px(SPACE_SM))
                                                                .rounded_md()
                                                                .text_color(if active { rgb(COLOR_TEXT_PRIMARY) } else { rgb(COLOR_TEXT_SECONDARY) })
                                                                .font_weight(if active { FontWeight::BOLD } else { FontWeight::NORMAL })
                                                                .bg(if active { rgb_a(COLOR_GLASS_VIOLET, 0.15) } else { rgb(COLOR_BG_ELEVATED) })
                                                                .cursor_pointer()
                                                                .hover(|s| s.bg(rgb_a(COLOR_GLASS_VIOLET, 0.1)))
                                                                .id(format!("lang-{}", lang))
                                                                .on_click(cx.listener(move |this, _, _, cx| {
                                                                    if let Some(catalog) = &this.esd_catalog {
                                                                        if let Some(entry) = catalog.iter().find(|e| e.language == lang_clone) {
                                                                            this.esd_selected_entry = Some(entry.clone());
                                                                            this.download_url = Some(entry.esd_url.clone());
                                                                        }
                                                                    }
                                                                    this.esd_lang_menu_open = false;
                                                                    cx.notify();
                                                                }))
                                                                .child(language_display(lang))
                                                                .into_any_element()
                                                        }).collect::<Vec<_>>()
                                                    )
                                                    .into_any_element()
                                            } else {
                                                div().into_any_element()
                                            }
                                        )
                                        .child(
                                            if self.esd_selected_entry.is_some() {
                                                self.btn_primary("Stáhnout Windows 11", false)
                                                    .id("start-download-btn")
                                                    .on_click(cx.listener(|this, _, _, cx| {
                                                        this.start_download_esd(cx);
                                                        cx.notify();
                                                    }))
                                                    .into_any_element()
                                            } else {
                                                div().into_any_element()
                                            }
                                        )
                                        .into_any_element()
                                } else {
                                    div().into_any_element()
                                }
                            )
                    )
            )
            .child(
                if has_iso {
                    self.btn_primary("Pokračovat k inspekci →", false)
                        .id("source-to-inspection-btn")
                        .on_click(cx.listener(|this, _, _, cx| {
                            this.current_step = WizardStep::Inspection;
                            cx.notify();
                        }))
                        .into_any_element()
                } else {
                    div().into_any_element()
                }
            )
    }

    fn render_inspection_step(&mut self, cx: &mut Context<Self>) -> impl IntoElement {
        let iso = self.iso.clone();
        let sha_loading = self.sha_receiver.is_some() || self.iso_loading;
        let dism_loading = self.dism_inspection_loading || self.dism_receiver.is_some();

        div()
            .flex()
            .flex_col()
            .gap(px(SPACE_LG))
            .w_full()
            .min_w_0()
            .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_MUTED)).whitespace_normal().child("Read-only inspekce ISO: SHA-256, porovnání s katalogem Microsoftu. DISM metadata (edice, build, architektura, jazyk) se načte po explicitním souhlasu s read-only mountem ISO."))
            // ISO inspection (SHA-256 + structure)
            .child(
                self.glass_card(true)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_MD))
                            .child(self.section_header("ISO inspekce (SHA-256)", None::<String>))
                            .child(if sha_loading {
                                div()
                                    .text_color(rgb(COLOR_TEXT_SECONDARY))
                                    .child("Počítám SHA-256 a analyzuji ISO strukturu…")
                                    .into_any_element()
                            } else if let Some(insp) = &iso.inspection {
                                div()
                                    .flex()
                                    .flex_col()
                                    .gap(px(SPACE_SM))
                                    .child(self.info_row("SHA-256", &insp.sha256.clone().unwrap_or_else(|| "—".to_string())))
                                    .child(self.info_row("Windows médium", if insp.is_windows_media { "Ano" } else { "Ne (nebylo potvrzeno)" }))
                                    .child(self.info_row("setup.exe", if insp.has_setup_exe { "Nalezen" } else { "Nenalezen" }))
                                    .child(self.info_row("boot.wim", if insp.has_boot_wim { "Nalezen" } else { "Nenalezen" }))
                                    .child(self.info_row("install.wim", if insp.has_install_wim { "Nalezen" } else { "Nenalezen" }))
                                    .child(self.info_row("install.esd", if insp.has_install_esd { "Nalezen" } else { "Nenalezen" }))
                                    .child(if let Some(note) = &insp.content_note {
                                        div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child(note.clone()).into_any_element()
                                    } else {
                                        div().into_any_element()
                                    })
                                    .child(if let Some(note) = &insp.parse_note {
                                        div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_GLASS_AMBER)).whitespace_normal().child(note.clone()).into_any_element()
                                    } else {
                                        div().into_any_element()
                                    })
                                    .into_any_element()
                            } else {
                                div()
                                    .text_color(rgb(COLOR_TEXT_MUTED))
                                    .child("Inspekce nebyla provedena.")
                                    .into_any_element()
                            }),
                    ),
            )
            // Hash verification
            .child(if let Some(hv) = &self.hash_verification {
                let (bg, border, title_color, title) = match hv.status {
                    HashStatus::Verified => (rgb_a(COLOR_GLASS_GREEN, 0.1), rgb_a(COLOR_BORDER_SUCCESS, 0.5), rgb(COLOR_GLASS_GREEN), "Ověřeno proti aktuálnímu katalogu"),
                    HashStatus::NotVerified if hv.downloaded => (rgb_a(COLOR_GLASS_RED, 0.1), rgb_a(COLOR_BORDER_ERROR, 0.5), rgb(COLOR_GLASS_RED), "Neshoda s oficiálním hashem"),
                    HashStatus::NotVerified => (rgb_a(COLOR_GLASS_VIOLET, 0.1), rgb_a(COLOR_BORDER_ACCENT, 0.5), rgb(COLOR_GLASS_VIOLET), "Neověřeno proti aktuálnímu katalogu"),
                    HashStatus::OutdatedCatalog => (rgb_a(COLOR_GLASS_AMBER, 0.1), rgb_a(COLOR_BORDER_WARNING, 0.5), rgb(COLOR_GLASS_AMBER), "Katalog je zastaralý"),
                };
                self.glass_card(false)
                    .bg(bg)
                    .border_color(border)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_SM))
                            .child(div().text_size(px(TEXT_BASE)).font_weight(FontWeight::BOLD).text_color(title_color).child(title))
                            .child(self.info_row("SHA-256 souboru", &hv.sha256.clone().unwrap_or_else(|| "—".to_string())))
                            .child(self.info_row("SHA-256 katalogu", &hv.catalog_hash.clone().unwrap_or_else(|| "—".to_string())))
                            .child(self.info_row("Jazyk / Datum", &format!("{} | {}", hv.language.label(), hv.catalog_date)))
                            .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_PRIMARY)).whitespace_normal().child(hv.message.clone().unwrap_or_default())),
                    )
                    .into_any_element()
            } else {
                self.glass_card(false)
                    .p(px(SPACE_LG))
                    .text_size(px(TEXT_BASE))
                    .text_color(rgb(COLOR_TEXT_SECONDARY))
                    .whitespace_normal()
                    .child("SHA-256 ještě nebyl porovnán s katalogem.")
                    .into_any_element()
            })
            // DISM inspection (read-only, mount ISO)
            .child(
                self.glass_card(true)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_MD))
                            .child(self.section_header("DISM inspekce (read-only)", None::<String>))
                            .child(if dism_loading {
                                div()
                                    .text_color(rgb(COLOR_TEXT_SECONDARY))
                                    .child("Spouštím read-only DISM inspekci (mount ISO, Get-WimInfo)…")
                                    .into_any_element()
                            } else if let Some(result) = &self.dism_iso_result {
                                if let Some(err) = &result.error {
                                    div()
                                        .text_color(rgb(COLOR_GLASS_RED))
                                        .whitespace_normal()
                                        .child(format!("Chyba DISM inspekce: {}", err))
                                        .into_any_element()
                                } else {
                                    div()
                                        .flex()
                                        .flex_col()
                                        .gap(px(SPACE_SM))
                                        .child(self.info_row("Soubor", &result.wim_path))
                                        .child(self.info_row("Počet edic (indexů)", &result.image_count.to_string()))
                                        .children(
                                            result
                                                .images
                                                .iter()
                                                .map(|img| {
                                                    div()
                                                        .p(px(SPACE_MD))
                                                        .bg(rgb(COLOR_BG_ELEVATED))
                                                        .rounded_lg()
                                                        .border(px(1.0))
                                                        .border_color(rgb(COLOR_BORDER_DEFAULT))
                                                        .child(
                                                            div()
                                                                .flex()
                                                                .flex_col()
                                                                .gap(px(SPACE_XS))
                                                                .child(div().font_weight(FontWeight::BOLD).text_color(rgb(COLOR_TEXT_PRIMARY)).child(format!("Index {}: {}", img.index, img.name)))
                                                                .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child(format!("Edice: {} | Arch: {} | Build: {} | Jazyk: {}", img.edition, img.architecture, img.build, img.language)))
                                                                .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_SECONDARY)).child(format!("Velikost: {}", NovaBuilderApp::format_size(img.size_bytes)))),
                                                        )
                                                        .into_any_element()
                                                })
                                                .collect::<Vec<_>>(),
                                        )
                                        .child(if let Some(pro) = result.images.iter().find(|i| i.is_pro) {
                                            div()
                                                .p(px(SPACE_MD))
                                                .bg(rgb_a(COLOR_GLASS_GREEN, 0.15))
                                                .rounded_lg()
                                                .border(px(1.0))
                                                .border_color(rgb_a(COLOR_BORDER_SUCCESS, 0.5))
                                                .text_size(px(TEXT_BASE))
                                                .font_weight(FontWeight::BOLD)
                                                .text_color(rgb(COLOR_GLASS_GREEN))
                                                .whitespace_normal()
                                                .child(format!("Windows 11 Pro x64 nalezen na indexu {} (Build {}, Jazyk {}, Architektura {})", pro.index, pro.build, pro.language, pro.architecture))
                                                .into_any_element()
                                        } else {
                                            div()
                                                .p(px(SPACE_MD))
                                                .bg(rgb_a(COLOR_GLASS_RED, 0.1))
                                                .rounded_lg()
                                                .border(px(1.0))
                                                .border_color(rgb_a(COLOR_BORDER_ERROR, 0.5))
                                                .text_size(px(TEXT_BASE))
                                                .font_weight(FontWeight::BOLD)
                                                .text_color(rgb(COLOR_GLASS_RED))
                                                .whitespace_normal()
                                                .child("Windows 11 Pro x64 NEBYL nalezen v ISO. Zdroj není vhodný.")
                                                .into_any_element()
                                        })
                                        .into_any_element()
                                }
                            } else {
                                div()
                                    .flex()
                                    .flex_col()
                                    .gap(px(SPACE_MD))
                                    .child(div().text_color(rgb(COLOR_TEXT_MUTED)).whitespace_normal().child("DISM inspekce (read-only) nebyla spuštěna. Pro zobrazení edicí/indexů je nutné připojit ISO jako read-only obraz (Mount-DiskImage) a spustit Get-WimInfo."))
                                    .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_MUTED)).whitespace_normal().child("DISM inspekce je dostupná po explicitním UAC souhlasu (mount ISO read-only + Get-WimInfo)."))
                                    .into_any_element()
                            }),
                    ),
            )
    }

    fn render_tweaks_step(&mut self, cx: &mut Context<Self>) -> impl IntoElement {
        div()
            .flex()
            .flex_col()
            .gap(px(SPACE_LG))
            .w_full()
            .min_w_0()
            .child(self.section_header("Windows Configuration — Základní tweaky", Some("Základní offline úpravy pro Windows 11 Pro x64. Každá položka má popisek účinku, výchozí stav a fázi aplikace. Compatibility bypass je samostatná opt-in kategorie. Výběr se ukládá do manifestu a tweaky se aplikují přes elevovaný helper (UAC).")))
            .child(
                div()
                    .flex()
                    .flex_col()
                    .gap(px(SPACE_MD))
                    .children(
                        TweakCategory::all().iter().map(|cat| {
                            let is_sel = self.tweak_selection.is_enabled(*cat);
                            let cat_key = *cat;
                            let bg = if is_sel { rgb_a(COLOR_GLASS_VIOLET, 0.1) } else { rgb(COLOR_BG_ELEVATED) };
                            let border = if is_sel { rgb_a(COLOR_BORDER_ACCENT, 0.5) } else { rgb(COLOR_BORDER_DEFAULT) };
                            let cat_label = cat_label_str(*cat);
                            let cat_id = format!("tweak-{}", cat_label);
                            self.glass_card(false)
                                .bg(bg)
                                .border_color(border)
                                .p(px(SPACE_LG))
                                .cursor_pointer()
                                .hover(|s| s.bg(rgb(COLOR_BG_HOVER)))
                                .id(cat_id)
                                .on_click(cx.listener(move |this, _, _, cx| {
                                    this.tweak_selection.set_enabled(cat_key, !is_sel);
                                    cx.notify();
                                }))
                                .child(
                                    div()
                                        .flex()
                                        .flex_row()
                                        .items_center()
                                        .justify_between()
                                        .min_w_0()
                                        .child(
                                            div()
                                                .flex()
                                                .flex_col()
                                                .gap(px(SPACE_XS))
                                                .min_w_0()
                                                .flex_1()
                                                .child(
                                                    div()
                                                        .text_size(px(TEXT_BASE))
                                                        .font_weight(FontWeight::BOLD)
                                                        .text_color(rgb(COLOR_TEXT_PRIMARY))
                                                        .whitespace_normal()
                                                        .child(cat_label),
                                                )
                                                .child(
                                                    div()
                                                        .text_size(px(TEXT_SM))
                                                        .text_color(rgb(COLOR_TEXT_SECONDARY))
                                                        .whitespace_normal()
                                                        .child(cat.description()),
                                                ),
                                        )
                                        .child(
                                            div()
                                                .flex()
                                                .flex_row()
                                                .items_center()
                                                .gap(px(SPACE_MD))
                                                .child(
                                                    self.badge(cat.implementation_status(), if cat.is_implemented() { BadgeVariant::Success } else { BadgeVariant::Violet })
                                                )
                                                .child(
                                                    div()
                                                        .px(px(SPACE_MD))
                                                        .py(px(SPACE_XS))
                                                        .bg(if is_sel { rgb_a(COLOR_GLASS_VIOLET, 0.15) } else { rgb(COLOR_BG_HOVER) })
                                                        .rounded_full()
                                                        .border(px(1.0))
                                                        .border_color(if is_sel { rgb_a(COLOR_BORDER_ACCENT, 0.5) } else { rgb(COLOR_BORDER_DEFAULT) })
                                                        .text_size(px(TEXT_XS))
                                                        .font_weight(FontWeight::BOLD)
                                                        .text_color(if is_sel { rgb(COLOR_GLASS_VIOLET) } else { rgb(COLOR_TEXT_SECONDARY) })
                                                        .child(if is_sel { "Zapnuto" } else { "Vypnuto" }),
                                                ),
                                        ),
                                )
                                .into_any_element()
                        }).collect::<Vec<_>>()
                    ),
            )
            .child(
                self.glass_card_accent(COLOR_BORDER_ACCENT)
                    .p(px(SPACE_LG))
                    .text_size(px(TEXT_SM))
                    .text_color(rgb(COLOR_TEXT_PRIMARY))
                    .whitespace_normal()
                    .child("Tweaky se aplikují do ISO přes elevovaný helper (UAC) v kroku Sestavení média. Výběr se ukládá do manifestu a generuje Unattend náhled.")
            )
    }

    fn render_build_step(&mut self, cx: &mut Context<Self>) -> impl IntoElement {
        let iso = &self.iso;
        let enabled_cats = self.tweak_selection.enabled_list();
        let tweaks_display = if enabled_cats.is_empty() {
            "Žádné".to_string()
        } else {
            enabled_cats
                .iter()
                .map(|c| cat_label_str(*c))
                .collect::<Vec<_>>()
                .join(", ")
        };

        let hash_status_str = self.hash_verification.as_ref().map(|hv| match hv.status {
            HashStatus::Verified => "Verified",
            HashStatus::NotVerified if hv.downloaded => "NotVerifiedDownloaded",
            HashStatus::NotVerified => "NotVerified",
            HashStatus::OutdatedCatalog => "OutdatedCatalog",
        });
        let tweak_map: std::collections::HashMap<TweakCategory, bool> = TweakCategory::all()
            .iter()
            .map(|c| (*c, self.tweak_selection.is_enabled(*c)))
            .collect();
        let plan = PipelinePlan::generate(
            iso.is_valid(),
            iso.inspection
                .as_ref()
                .map(|i| i.is_windows_media)
                .unwrap_or(false),
            hash_status_str,
            &tweak_map,
        );

        div()
            .flex()
            .flex_col()
            .gap(px(SPACE_LG))
            .w_full()
            .min_w_0()
            .child(self.section_header("Pipeline Planner — Dry-Run (§11, §12)", Some("Plánování image processing pipeline bez DISM/mount/úprav. Blokace a varování podle předpokladů (ISO, hash, tweaky).")))

            // Overall status banner
            .child(
                if plan.blocked {
                    self.glass_card_accent(COLOR_BORDER_ERROR)
                        .p(px(SPACE_LG))
                        .child(
                            div()
                                .flex()
                                .flex_col()
                                .gap(px(SPACE_MD))
                                .child(div().text_size(px(TEXT_XL)).font_weight(FontWeight::BOLD).text_color(rgb(COLOR_GLASS_RED)).child("🚫 PLÁN ZABLOKOVÁN — Nelze pokračovat v sestavení"))
                                .child(div().text_size(px(TEXT_BASE)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child(
                                    plan.blocking_reasons.iter().map(|r| format!("• {}", r)).collect::<Vec<_>>().join("\n")
                                ))
                        )
                        .into_any_element()
                } else {
                    self.glass_card_accent(COLOR_BORDER_ACCENT)
                        .p(px(SPACE_MD))
                        .child(
                            div()
                                .flex()
                                .flex_col()
                                .gap(px(SPACE_SM))
                                .child(div().text_size(px(TEXT_BASE)).font_weight(FontWeight::BOLD).text_color(rgb(COLOR_GLASS_VIOLET)).child("Dry-run plán zkontrolován"))
                                .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child(
                                    if plan.warnings.is_empty() {
                                        "ISO se v této verzi neupravuje ani nevytváří.".to_string()
                                    } else {
                                        format!("Varování: {}", plan.warnings.join("; "))
                                    }
                                ))
                        )
                        .into_any_element()
                }
            )

            // Source ISO info
            .child(
                self.glass_card(true)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_MD))
                            .child(self.section_header("Zdroj ISO", None::<String>))
                            .child(self.info_row("Název", &iso.name.clone().unwrap_or_else(|| "—".to_string())))
                            .child(self.info_row("Velikost", &iso.size_bytes.map(NovaBuilderApp::format_size).unwrap_or_else(|| "—".to_string())))
                            .child(self.info_row("Cesta", &iso.path.as_ref().map(|p| p.display().to_string()).unwrap_or_default())),
                    )
            )

            // ISO inspection
            .child(
                self.glass_card_accent(COLOR_BORDER_ACCENT)
                    .p(px(SPACE_LG))
                    .text_size(px(TEXT_BASE))
                    .text_color(rgb(COLOR_TEXT_PRIMARY))
                    .whitespace_normal()
                    .child(match &iso.inspection {
                        Some(insp) => format!("Inspekce ISO (read-only): SHA-256 {} — {} Edice a architektura nebyly vymyšleny; WIM/setup soubory nejsou bez mountu spolehlivě detekovatelné.", insp.sha256.clone().unwrap_or_else(|| "—".to_string()), if insp.is_windows_media { "vypadá jako Windows instalační médium." } else { "Windows médium nebylo potvrzeno — zkontrolujte soubor nebo zvolte platné Windows ISO." }),
                        None => "Inspekce ISO nebyla provedena.".to_string(),
                    })
            )

            // Hash verification
            .child(
                if let Some(hv) = &self.hash_verification {
                    let (bg, border, title_color, title) = match hv.status {
                        HashStatus::Verified => (rgb_a(COLOR_GLASS_GREEN, 0.1), rgb_a(COLOR_BORDER_SUCCESS, 0.5), rgb(COLOR_GLASS_GREEN), "Ověřeno proti aktuálnímu katalogu"),
                        HashStatus::NotVerified if hv.downloaded => (rgb_a(COLOR_GLASS_RED, 0.1), rgb_a(COLOR_BORDER_ERROR, 0.5), rgb(COLOR_GLASS_RED), "Neshoda s oficiálním hashem — chyba integrity stažení, pokračovat nelze"),
                        HashStatus::NotVerified => (rgb_a(COLOR_GLASS_VIOLET, 0.1), rgb_a(COLOR_BORDER_ACCENT, 0.5), rgb(COLOR_GLASS_VIOLET), "Neověřeno proti aktuálnímu katalogu"),
                        HashStatus::OutdatedCatalog => (rgb_a(COLOR_GLASS_AMBER, 0.1), rgb_a(COLOR_BORDER_WARNING, 0.5), rgb(COLOR_GLASS_AMBER), "Katalog je zastaralý — výsledek může neodpovídat novému ISO"),
                    };
                    self.glass_card(false)
                        .bg(bg)
                        .border_color(border)
                        .p(px(SPACE_LG))
                        .child(
                            div()
                                .flex()
                                .flex_col()
                                .gap(px(SPACE_SM))
                                .child(div().text_size(px(TEXT_BASE)).font_weight(FontWeight::BOLD).text_color(title_color).child(title))
                                .child(self.info_row("SHA-256 souboru", &hv.sha256.clone().unwrap_or_else(|| "—".to_string())))
                                .child(self.info_row("SHA-256 katalogu", &hv.catalog_hash.clone().unwrap_or_else(|| "—".to_string())))
                                .child(self.info_row("Jazyk / Datum / Stáří", &format!("{} | {} | {:.1} h.", hv.language.label(), hv.catalog_date, hv.catalog_age_hours)))
                                .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_PRIMARY)).whitespace_normal().child(hv.message.clone().unwrap_or_default())),
                        )
                        .into_any_element()
                } else {
                    self.glass_card(false)
                        .p(px(SPACE_LG))
                        .text_size(px(TEXT_BASE))
                        .text_color(rgb(COLOR_TEXT_SECONDARY))
                        .whitespace_normal()
                        .child("SHA-256 ještě nebyl porovnán s katalogem. Zvolte ISO na kroku Zdroj Windows.")
                        .into_any_element()
                }
            )

            // Tweaks summary
            .child(
                self.glass_card(true)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_MD))
                            .child(self.section_header("Vybrané tweaky", None::<String>))
                            .child(div().text_size(px(TEXT_BASE)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child(tweaks_display)),
                    )
            )

            // Pipeline steps
            .child(
                self.glass_card_accent(COLOR_BORDER_ACCENT)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_LG))
                            .child(self.section_header("Kroky Image Processing Pipeline", Some("Pořadí podle §11: Debloat → Unattend/OOBE → Offline Windows Config → Branding → Compatibility Tweaks → Edition Reduction")))
                            .child(
                                div()
                                    .flex()
                                    .flex_col()
                                    .gap(px(SPACE_MD))
                                    .children(
                                        plan.steps.iter().enumerate().map(|(i, step)| {
                                            let (status_icon, bg_color, border_color, risk_color) = match step.status {
                                                StepStatus::Blocked => ("🚫", rgb_a(COLOR_GLASS_RED, 0.1), rgb_a(COLOR_BORDER_ERROR, 0.5), rgb(COLOR_GLASS_RED)),
                                                StepStatus::Skipped => ("⏭️", rgb_a(COLOR_GLASS_VIOLET, 0.1), rgb_a(COLOR_BORDER_ACCENT, 0.5), rgb(COLOR_GLASS_VIOLET)),
                                                StepStatus::NotImplemented => ("📝", rgb_a(COLOR_GLASS_AMBER, 0.1), rgb_a(COLOR_BORDER_WARNING, 0.5), rgb(COLOR_GLASS_AMBER)),
                                                StepStatus::Implemented => ("✅", rgb_a(COLOR_GLASS_GREEN, 0.1), rgb_a(COLOR_BORDER_SUCCESS, 0.5), rgb(COLOR_GLASS_GREEN)),
                                                StepStatus::Warning => ("⚠️", rgb_a(COLOR_GLASS_AMBER, 0.1), rgb_a(COLOR_BORDER_WARNING, 0.5), rgb(COLOR_GLASS_AMBER)),
                                                StepStatus::Planned => ("📋", rgb(COLOR_BG_ELEVATED), rgb(COLOR_BORDER_DEFAULT), rgb(COLOR_TEXT_SECONDARY)),
                                            };
                                            let _risk_hex = match step.risk {
                                                crate::pipeline::StepRisk::Critical => COLOR_GLASS_RED,
                                                crate::pipeline::StepRisk::High => 0xDD6B20,
                                                crate::pipeline::StepRisk::Medium => COLOR_GLASS_AMBER,
                                                crate::pipeline::StepRisk::Low => COLOR_TEXT_SECONDARY,
                                                crate::pipeline::StepRisk::None => COLOR_TEXT_SECONDARY,
                                            };
                                            let impl_badge = if step.implemented { "IMPLEMENTED" } else { "PLANNED/NOT IMPLEMENTED" };
                                            div()
                                                .p(px(SPACE_MD))
                                                .bg(bg_color)
                                                .rounded_lg()
                                                .border(px(1.0))
                                                .border_color(border_color)
                                                .child(
                                                    div()
                                                        .flex()
                                                        .flex_col()
                                                        .gap(px(SPACE_SM))
                                                        .child(
                                                            div()
                                                                .flex()
                                                                .flex_row()
                                                                .items_center()
                                                                .gap(px(SPACE_MD))
                                                                .flex_wrap()
                                                                .child(div().text_size(px(TEXT_BASE)).font_weight(FontWeight::BOLD).text_color(rgb(COLOR_TEXT_PRIMARY)).child(format!("{}. {} {}", i + 1, status_icon, step.name)))
                                                                .child(self.badge(&format!("Risk: {:?}", step.risk), BadgeVariant::Neutral))
                                                                .child(self.badge(impl_badge, BadgeVariant::Neutral)),
                                                        )
                                                .child(div().text_size(px(TEXT_XS)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child(step.description.clone()))
                                                        .child(
                                                            if let Some(reason) = &step.blocked_reason {
                                                                div().p(px(SPACE_SM)).bg(rgb_a(COLOR_GLASS_RED, 0.1)).rounded_md().border(px(1.0)).border_color(rgb_a(COLOR_BORDER_ERROR, 0.5)).text_size(px(TEXT_XS)).text_color(rgb(COLOR_GLASS_RED)).child(format!("Blokováno: {}", reason)).into_any_element()
                                                            } else if let Some(reason) = &step.warning_reason {
                                                                div().p(px(SPACE_SM)).bg(rgb_a(COLOR_GLASS_AMBER, 0.1)).rounded_md().border(px(1.0)).border_color(rgb_a(COLOR_BORDER_WARNING, 0.5)).text_size(px(TEXT_XS)).text_color(rgb(COLOR_GLASS_AMBER)).child(format!("Varování: {}", reason)).into_any_element()
                                                            } else {
                                                                div().into_any_element()
                                                            }
                                                        ),
                                                )
                                                .into_any_element()
                                        }).collect::<Vec<_>>()
                                    ),
                            ),
                    )
            )

            // Unattend preview
            .child(
                self.glass_card_accent(COLOR_BORDER_ACCENT)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_MD))
                            .child(self.section_header("Unattend náhled (Autounattend.xml)", Some("Podle §4.2: pouze telemetry setup setting, žádné předvyplnění jazyka/regionu/klávesnice/timezone, žádný bypass OOBE.")))
                            .child(
                                div()
                                    .p(px(SPACE_MD))
                                    .bg(rgb_a(COLOR_BG_DEEPEST, 0.8))
                                    .rounded_lg()
                                    .border(px(1.0))
                                    .border_color(rgb(COLOR_BORDER_SUBTLE))
                                    .font_family("Consolas")
                                    .text_size(px(TEXT_XS))
                                    .text_color(rgb(COLOR_TEXT_SECONDARY))
                                    .whitespace_normal()
                                    .max_h(px(300.0))
                                                                        .child(generate_autounattend_xml(&self.tweak_selection)),
                            ),
                    )
            )

            // Warning
            .child(
                self.glass_card_accent(COLOR_BORDER_ACCENT)
                    .p(px(SPACE_LG))
                    .text_size(px(TEXT_BASE))
                    .text_color(rgb(COLOR_TEXT_PRIMARY))
                    .whitespace_normal()
                    .child("Úprava ISO probíhá přes elevovaný helper (UAC) s DISM mount/commit/export; tweaky a debloat se aplikují po potvrzení. Původní ISO je vždy zachováno. Zbylé tweaky a volitelné aplikace řeší NØVA Welcome po OOBE.")
            )

            // UAC panel
            .child(
                self.glass_card_accent(COLOR_BORDER_ACCENT)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_MD))
                            .child(div().text_size(px(TEXT_XL)).font_weight(FontWeight::BOLD).text_color(rgb(COLOR_TEXT_PRIMARY)).child("Pro dokončení sestavení média je potřeba oprávnění správce"))
                            .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child("Důvod: DISM mount a offline úpravy install.wim/boot.wim. Původní ISO zůstane nezměněné (pracujeme na kopii). Výsledek se uloží do pracovní složky."))
                            .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_MUTED)).whitespace_normal().child(format!("Stav: {}", self.uac_helper_status.clone().unwrap_or_else(|| "Zatím nespuštěno.".to_string()))))
                            .child(
                                div().flex().flex_row().gap(px(SPACE_MD)).flex_wrap()
                                    .child(self.btn_primary("Pokračovat s UAC", false).id("uac-continue-btn").on_click(cx.listener(|this, _, _, cx| {
                                        // Write params JSON
                                        let work = std::env::temp_dir().join("nova-builder-work");
                                        let _ = std::fs::create_dir_all(&work);
                                        let source = this.iso.path.clone().unwrap_or_default();
                                        let output = work.join("NØVA-OS-output.iso");
                                        let mut tweak_map = std::collections::HashMap::new();
                                        for c in crate::tweaks::TweakCategory::all() {
                                            tweak_map.insert(format!("{:?}", c), this.tweak_selection.is_enabled(*c));
                                        }
                                        let params = serde_json::json!({
                                            "source_iso": source.display().to_string(),
                                            "work_dir": work.display().to_string(),
                                            "output_iso": output.display().to_string(),
                                            "tweak_enabled": tweak_map,
                                            "labconfig_opt_in": this.tpm_bypass_enabled,
                                            "labconfig_disclaimer_ack": this.tpm_bypass_enabled,
                                        });
                                        let params_path = work.join("params.json");
                                        let log_path = work.join("helper.log");
                                        let _ = std::fs::write(&params_path, params.to_string());
                                        match crate::servicing::launch_elevated_helper(&params_path, &log_path) {
                                            Ok(()) => { this.uac_helper_status = Some("UAC dialog otevřen, čekám na dokončení…".to_string()); }
                                            Err(e) => { this.uac_helper_status = Some(format!("UAC selhalo/odmítnuto: {} — zkuste znovu. Celá aplikace nebyla povýšena.", e)); }
                                        }
                                        let log_path2 = log_path.clone();
                                        cx.spawn(async move |this, cx| {
                                            for _ in 0..60 {
                                                tokio::time::sleep(std::time::Duration::from_secs(1)).await;
                                                if let Ok(txt) = std::fs::read_to_string(&log_path2) {
                                                    let t = txt.trim().to_string();
                                                    if !t.is_empty() {
                                                        this.update(cx, |this, cx| { this.uac_helper_status = Some(t.clone()); cx.notify(); });
                                                        if t.starts_with("OK:") || t.starts_with("BLOKACE:") || t.starts_with("CHYBA:") { break; }
                                                    }
                                                }
                                            }
                                        }).detach();
                                        cx.notify();
                                    })))
                                    .child(self.btn_secondary("Zrušit", false).id("uac-cancel-btn").on_click(cx.listener(|this, _, _, cx| {
                                        this.uac_helper_status = Some("Zrušeno uživatelem.".to_string());
                                        cx.notify();
                                    })))
                            )
                    )
            )
            // Action buttons
            .child(
                div()
                    .flex()
                    .flex_row()
                    .gap(px(SPACE_MD))
                    .flex_wrap()
                    .child(
                        if plan.blocked {
                            self.btn_secondary("Uložit log (blokováno)", true).into_any_element()
                        } else {
                            self.btn_primary("Uložit dry-run log do manifestu", false)
                                .id("show-plan-btn")
                                .on_click(cx.listener(move |this, _, _, cx| {
                                    let name = this.iso.name.clone().unwrap_or_else(|| "—".to_string());
                                    let size = NovaBuilderApp::format_size(this.iso.size_bytes.unwrap_or(0));
                                    let enabled = this.tweak_selection.enabled_list();
                                    let tweaks = if enabled.is_empty() { "žádné".to_string() } else { enabled.iter().map(|c| cat_label_str(*c)).collect::<Vec<_>>().join(", ") };
                                    let hash_status = if this.hash_verification.as_ref().map(|hv| hv.status == HashStatus::Verified).unwrap_or(false) { "OVĚŘEN" } else { "NEOVĚŘEN/VAROVÁNÍ" };
                                    let plan_blocked = this.iso.path.is_some() && this.iso.error.is_none() && this.iso.inspection.as_ref().map(|i| i.is_windows_media).unwrap_or(false) && this.hash_verification.as_ref().map(|hv| hv.status == HashStatus::Verified).unwrap_or(false);
                                    let log = format!("=== LOG ===\nISO: {} ({})\nSHA-256: {}\nZákladní tweaky: {}\nBlokace: {}\nÚprava ISO: přes elevovaný helper (UAC) s DISM mount/commit/export.", name, size, hash_status, tweaks, if plan_blocked { "ANO" } else { "NE" });
                                    this.plan_message = Some(log);
                                    cx.notify();
                                }))
                                .into_any_element()
                        }
                    )
                    .child(
                        if let Some(msg) = &self.plan_message {
                            div()
                                .flex()
                                .flex_col()
                                .flex_1()
                                .min_w_0()
                                .p(px(SPACE_MD))
                                .bg(rgb_a(COLOR_BG_ELEVATED, 0.8))
                                .rounded_lg()
                                .border(px(1.0))
                                .border_color(rgb(COLOR_BORDER_DEFAULT))
                                .text_color(rgb(COLOR_TEXT_SECONDARY))
                                .max_h(px(120.0))
                                .font_family("Consolas")
                                .text_size(px(TEXT_XS))
                                .whitespace_normal()
                                                                .child(msg.clone())
                                .into_any_element()
                        } else {
                            div().into_any_element()
                        }
                    ),
            )
    }

    fn render_completion_step(&self) -> impl IntoElement {
        div()
            .flex()
            .flex_col()
            .justify_center()
            .items_center()
            .size_full()
            .gap(px(SPACE_LG))
            .child(div().text_size(px(TEXT_3XL)).font_weight(FontWeight::BOLD).text_color(rgb(COLOR_TEXT_PRIMARY)).child("Kontrola dokončena"))
            .child(div().text_size(px(TEXT_BASE)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().text_center().child("V této verzi se upravený instalační soubor ještě nevytváří. Vybrané ISO a volby zůstávají pouze v tomto běhu aplikace."))
            .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_MUTED)).whitespace_normal().text_center().child("Zbylé tweaky a volitelné aplikace řeší NØVA Welcome po OOBE."))
    }

    fn render_settings_step(&mut self, cx: &mut Context<Self>) -> impl IntoElement {
        div()
            .flex()
            .flex_col()
            .gap(px(SPACE_LG))
            .w_full()
            .min_w_0()
            .child(self.section_header("Nastavení", None::<String>))
            .child(div().text_size(px(TEXT_BASE)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child("Zatím zde nejsou skutečné volby. Plánované nastavení Builderu podle dokumentace:"))
            .child(
                self.glass_card(true)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_MD))
                            .child(self.info_row("Pracovní složka", &format!("{}/NØVA OS", std::env::temp_dir().display())))
                            .child(self.info_row("Multilang příprava", "cs-CZ, sk-SK, en-US"))
                            .child(self.info_row("Zdrojové ISO", "Výběr v kroku Zdroj Windows"))
                            .child(self.info_row("Cesta k builder.log", &logger::log_path().display().to_string())),
                    )
            )
            .child(
                self.glass_card_accent(COLOR_BORDER_ACCENT)
                    .p(px(SPACE_LG))
                    .text_size(px(TEXT_SM))
                    .text_color(rgb(COLOR_TEXT_PRIMARY))
                    .whitespace_normal()
                    .child(format!("Pracovní složka: {}. Cesta k builder.log: {}. Debug přepínač je funkční (F12 / Ctrl+Shift+D).", std::env::temp_dir().join("NØVA OS").display(), logger::log_path().display()))
            )
            .child(
                self.glass_card(true)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_SM))
                            .child(div().text_size(px(TEXT_BASE)).font_weight(FontWeight::BOLD).text_color(rgb(COLOR_TEXT_PRIMARY)).child("Debug režim (inspektor prvků)"))
                            .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child("Zobrazí overlay s class/id prvku, názvem kroku, textem a souřadnicemi. Lze zapnout/vypnout také klávesou F12 nebo Ctrl+Shift+D. Výchozí vypnuto."))
                            .child(
                                div()
                                    .px(px(SPACE_LG))
                                    .py(px(SPACE_MD))
                                    .rounded_lg()
                                    .bg(if self.debug_mode { rgb(COLOR_GLASS_VIOLET) } else { rgb(COLOR_BG_ELEVATED) })
                                    .border(px(1.0))
                                    .border_color(if self.debug_mode { rgb(COLOR_BORDER_ACCENT) } else { rgb(COLOR_BORDER_DEFAULT) })
                                    .text_color(rgb(COLOR_TEXT_PRIMARY))
                                    .font_weight(FontWeight::BOLD)
                                    .cursor_pointer()
                                    .id("debug-toggle-btn")
                                    .on_click(cx.listener(|this, _, _, cx| {
                                        this.debug_mode = !this.debug_mode;
                                        let s = AppSettings { debug_mode: this.debug_mode, work_dir: std::env::temp_dir().join("NØVA OS").display().to_string(), prep_language: "cs-CZ".to_string() };
                                        s.save();
                                        logger::info("settings", "save", "ok", None, None, None);
                                        logger::info("debug", "toggle", if this.debug_mode { "on" } else { "off" }, None, None, None);
                                        cx.notify();
                                    }))
                                    .child(if self.debug_mode { "Debug: ZAPNUTO" } else { "Debug: VYPNUTO" })
                            )
                    )
            )
    }

    fn render_about_step(&self) -> impl IntoElement {
        div()
            .flex()
            .flex_col()
            .gap(px(SPACE_LG))
            .w_full()
            .min_w_0()
            .child(self.section_header("O NØVA OS™", Some("Your setup. Your experience.")))
            .child(
                self.glass_card(true)
                    .p(px(SPACE_LG))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_MD))
                            .child(div().text_size(px(TEXT_BASE)).text_color(rgb(COLOR_TEXT_PRIMARY)).whitespace_normal().child("NØVA OS™ Builder připravuje instalační médium Windows 11 Pro x64. ISO je univerzální — nepoužívá profily."))
                            .child(div().text_size(px(TEXT_BASE)).text_color(rgb(COLOR_TEXT_SECONDARY)).whitespace_normal().child("Builder aplikuje základní univerzální tweaky v ISO vrstvě. Zbylé tweaky a volitelné aplikace řeší NØVA Welcome po OOBE."))
                            .child(div().text_size(px(TEXT_SM)).text_color(rgb(COLOR_TEXT_MUTED)).child("Rust + GPUI. Verze 0.1.0.")),
                    )
            )
    }

    fn start_download_esd(&mut self, cx: &mut Context<Self>) {
        self.download_blocked = false;
        self.download_blocked_reason = None;
        self.download_url = None;
        self.download_source = DownloadSource::Esd;
        // Sync download_lang with selected ESD entry language
        if let Some(entry) = &self.esd_selected_entry {
            self.download_lang = match entry.language.to_lowercase().as_str() {
                "cs-cz" => DownloadLanguage::Czech,
                "sk-sk" => DownloadLanguage::Slovak,
                "en-us" => DownloadLanguage::English,
                _ => self.download_lang,
            };
        }
        self.download_progress = Some(DownloadProgress {
            downloaded_bytes: 0,
            total_bytes: None,
            speed_bytes_per_sec: 0.0,
            percent: 0.0,
            cancelled: false,
            error: None,
            finished: false,
            file_path: None,
        });

        let (progress_tx, progress_rx) = tokio_mpsc::channel(100);
        let (cancel_tx, cancel_rx) = tokio_mpsc::channel(1);

        self.download_progress_rx = Some(progress_rx);
        self.download_cancel_tx = Some(cancel_tx);

        let lang = self.download_lang;
        let client = reqwest::Client::builder()
            .user_agent("NVA-OS-Builder/0.1 (+offline build tool)")
            .build()
            .expect("HTTP client");

        logger::info("download", "esd_start", "started", None, None, Some(0.0));

        cx.spawn(async move |this, cx| {
            // 1. První pokus: ESD katalog z Microsoftu
            let esd_result = (async {
                let catalog = download::fetch_esd_catalog(&client).await?;
                let entry = download::find_esd_entry(&catalog, lang).map_err(|e| {
                    DownloadError::NoMatchingEntry(format!("ESD položka nenalezena: {}", e))
                })?;
                Ok::<(download::EsdCatalogEntry, String), DownloadError>((
                    entry.clone(),
                    entry.esd_url.clone(),
                ))
            })
            .await;

            match esd_result {
                Ok((entry, _url)) => {
                    this.update(cx, |this, _cx| {
                        this.esd_selected_entry = Some(entry.clone());
                        this.download_url = Some(entry.esd_url.clone());
                    });

                    let download_result =
                        download::download_esd(client, &entry, progress_tx, cancel_rx).await;
                    match download_result {
                        Ok(_path) => { logger::info("download", "esd_end", "ok", None, None, Some(100.0)); }
                        Err(e) => {
                            logger::error("download", "esd_error", "error", None, Some(&e.to_string()), None);
                            this.update(cx, |this, _cx| {
                                this.download_progress = Some(DownloadProgress {
                                    downloaded_bytes: 0,
                                    total_bytes: None,
                                    speed_bytes_per_sec: 0.0,
                                    percent: 0.0,
                                    cancelled: matches!(e, download::DownloadError::Cancelled),
                                    error: Some(e.to_string()),
                                    finished: false,
                                    file_path: None,
                                });
                                if matches!(e, download::DownloadError::MicrosoftBlocked(_)) {
                                    this.download_blocked = true;
                                    this.download_blocked_reason = Some(e.to_string());
                                }
                            });
                        }
                    }
                }
                Err(e) => {
                    // 2. Fido fallback: skutečný Fido.ps1 (pbatard/Fido, GPL-3.0), skrytě
                    let script_path = "assets/Fido.ps1";
                    let fb_result = tokio::task::spawn_blocking(move || {
                        fido::run_fido(script_path, lang.microsoft_code())
                    })
                    .await
                    .unwrap_or_else(|e| Err(format!("spawn_blocking selhal: {}", e)));
                    match fb_result {
                        Ok(url) => {
                            this.update(cx, |this, _cx| {
                                this.download_url = Some(url.clone());
                            });
                            let info = download::IsoDownloadInfo {
                                url,
                                filename: format!("Windows11_{}.iso", lang.microsoft_code()),
                                language: lang,
                            };
                            let download_result =
                                download::download_iso(client, info, progress_tx, cancel_rx).await;
                            match download_result {
                                Ok(_path) => { logger::info("download", "fido_end", "ok", None, None, Some(100.0)); }
                                Err(e) => {
                                    logger::error("download", "fido_error", "error", None, Some(&e.to_string()), None);
                                    this.update(cx, |this, _cx| {
                                        this.download_progress = Some(DownloadProgress {
                                            downloaded_bytes: 0,
                                            total_bytes: None,
                                            speed_bytes_per_sec: 0.0,
                                            percent: 0.0,
                                            cancelled: matches!(
                                                e,
                                                download::DownloadError::Cancelled
                                            ),
                                            error: Some(e.to_string()),
                                            finished: false,
                                            file_path: None,
                                        });
                                        if matches!(e, download::DownloadError::MicrosoftBlocked(_))
                                        {
                                            this.download_blocked = true;
                                            this.download_blocked_reason = Some(e.to_string());
                                        }
                                    });
                                }
                            }
                        }
                        Err(e) => {
                            this.update(cx, |this, _cx| {
                                this.download_blocked = true;
                                this.download_blocked_reason =
                                    Some(format!("ESD katalog i Fido fallback selhaly: {}", e));
                            });
                        }
                    }
                }
            }
        });
    }

    fn start_download(&mut self, cx: &mut Context<Self>) {
        self.download_blocked = false;
        self.download_blocked_reason = None;
        self.download_url = None;
        self.download_progress = Some(DownloadProgress {
            downloaded_bytes: 0,
            total_bytes: None,
            speed_bytes_per_sec: 0.0,
            percent: 0.0,
            cancelled: false,
            error: None,
            finished: false,
            file_path: None,
        });

        let (progress_tx, progress_rx) = tokio_mpsc::channel(100);
        let (cancel_tx, cancel_rx) = tokio_mpsc::channel(1);

        self.download_progress_rx = Some(progress_rx);
        self.download_cancel_tx = Some(cancel_tx);

        let lang = self.download_lang;
        let source = self.download_source;
        let client = reqwest::Client::builder()
            .user_agent("NVA-OS-Builder/0.1 (+offline build tool)")
            .build()
            .expect("HTTP client");

        cx.spawn(async move |this, cx| {
            match source {
                DownloadSource::Iso => {
                    let download_result = download::fetch_download_info(&client, lang).await;
                    match download_result {
                        Ok(info) => {
                            this.update(cx, |this, _cx| {
                                this.download_url = Some(info.url.clone());
                            });

                            let download_result =
                                download::download_iso(client, info, progress_tx, cancel_rx).await;
                            match download_result {
                                Ok(_path) => {
                                    // Download completed, progress will be updated by the channel
                                }
                                Err(e) => {
                                    this.update(cx, |this, _cx| {
                                        this.download_progress = Some(DownloadProgress {
                                            downloaded_bytes: 0,
                                            total_bytes: None,
                                            speed_bytes_per_sec: 0.0,
                                            percent: 0.0,
                                            cancelled: matches!(
                                                e,
                                                download::DownloadError::Cancelled
                                            ),
                                            error: Some(e.to_string()),
                                            finished: false,
                                            file_path: None,
                                        });
                                        if matches!(e, download::DownloadError::MicrosoftBlocked(_))
                                        {
                                            this.download_blocked = true;
                                            this.download_blocked_reason = Some(e.to_string());
                                        }
                                    });
                                }
                            }
                        }
                        Err(e) => {
                            this.update(cx, |this, _cx| {
                                this.download_progress = Some(DownloadProgress {
                                    downloaded_bytes: 0,
                                    total_bytes: None,
                                    speed_bytes_per_sec: 0.0,
                                    percent: 0.0,
                                    cancelled: false,
                                    error: Some(e.to_string()),
                                    finished: false,
                                    file_path: None,
                                });
                                if matches!(e, download::DownloadError::MicrosoftBlocked(_)) {
                                    this.download_blocked = true;
                                    this.download_blocked_reason = Some(e.to_string());
                                }
                            });
                        }
                    }
                }
                DownloadSource::Esd => {
                    this.update(cx, |this, _cx| {
                        this.esd_catalog_loading = true;
                    });

                    let catalog_result = download::fetch_esd_catalog(&client).await;
                    match catalog_result {
                        Ok(catalog) => {
                            let entry_opt = download::find_esd_entry(&catalog, lang).ok();
                            let catalog_clone = catalog.clone();

                            this.update(cx, |this, _cx| {
                                this.esd_catalog = Some(catalog_clone);
                                this.esd_catalog_loading = false;

                                if let Some(entry) = entry_opt.clone() {
                                    this.esd_selected_entry = Some(entry.clone());
                                    this.download_url = Some(entry.esd_url.clone());
                                }
                            });

                            if let Some(entry) = entry_opt {
                                let download_result =
                                    download::download_esd(client, &entry, progress_tx, cancel_rx)
                                        .await;
                                match download_result {
                                    Ok(_path) => {}
                                    Err(e) => {
                                        this.update(cx, |this, _cx| {
                                            this.download_progress = Some(DownloadProgress {
                                                downloaded_bytes: 0,
                                                total_bytes: None,
                                                speed_bytes_per_sec: 0.0,
                                                percent: 0.0,
                                                cancelled: matches!(
                                                    e,
                                                    download::DownloadError::Cancelled
                                                ),
                                                error: Some(e.to_string()),
                                                finished: false,
                                                file_path: None,
                                            });
                                            if matches!(
                                                e,
                                                download::DownloadError::MicrosoftBlocked(_)
                                            ) {
                                                this.download_blocked = true;
                                                this.download_blocked_reason = Some(e.to_string());
                                            }
                                        });
                                    }
                                }
                            }
                        }
                        Err(e) => {
                            this.update(cx, |this, _cx| {
                                this.esd_catalog_loading = false;
                                this.download_progress = Some(DownloadProgress {
                                    downloaded_bytes: 0,
                                    total_bytes: None,
                                    speed_bytes_per_sec: 0.0,
                                    percent: 0.0,
                                    cancelled: false,
                                    error: Some(e.to_string()),
                                    finished: false,
                                    file_path: None,
                                });
                                if matches!(e, download::DownloadError::MicrosoftBlocked(_)) {
                                    this.download_blocked = true;
                                    this.download_blocked_reason = Some(e.to_string());
                                }
                            });
                        }
                    }
                }
            }
        });
    }

    fn render_nav_item(
        &self,
        label: &str,
        target: WizardStep,
        current: WizardStep,
        cx: &mut gpui::Context<Self>,
        enabled: bool,
    ) -> impl IntoElement {
        let active = target == current && enabled;
        let bg = if active {
            rgb_a(COLOR_GLASS_VIOLET, 0.2)
        } else {
            rgb(COLOR_BG_ELEVATED)
        };
        let border = if active {
            rgb(COLOR_BORDER_ACCENT)
        } else {
            rgb(COLOR_BORDER_DEFAULT)
        };
        let text_color = if !enabled {
            rgb(COLOR_TEXT_DISABLED)
        } else if active {
            rgb(COLOR_TEXT_PRIMARY)
        } else {
            rgb(COLOR_TEXT_SECONDARY)
        };
        let base = div()
            .flex()
            .flex_row()
            .items_center()
            .gap(px(SPACE_SM))
            .px(px(SPACE_MD))
            .py(px(SPACE_SM))
            .bg(bg)
            .rounded_lg()
            .border(px(1.0))
            .border_color(border)
            .text_color(text_color)
            .font_weight(if active {
                FontWeight::BOLD
            } else {
                FontWeight::NORMAL
            })
            .text_size(px(TEXT_SM))
            .id(label.to_string())
            .child(label.to_string());
        if enabled {
            base.cursor_pointer()
                .hover(|s| s.bg(rgb_a(COLOR_GLASS_VIOLET, 0.1)))
                .on_click(cx.listener(move |this, _, _, cx| {
                    this.current_step = target;
                    cx.notify();
                }))
        } else {
            base
        }
    }

    // Static DISM rendering
    fn render_dism_inspection_result_static(result: &WimInspectionResult) -> Vec<AnyElement> {
        let mut elements = Vec::new();

        if let Some(err) = &result.error {
            elements.push(
                div()
                    .text_size(px(TEXT_BASE))
                    .text_color(rgb(COLOR_GLASS_RED))
                    .whitespace_normal()
                    .child(format!("Chyba: {}", err))
                    .into_any_element(),
            );
            return elements;
        }

        elements.push(
            div()
                .text_size(px(TEXT_BASE))
                .text_color(rgb(COLOR_TEXT_SECONDARY))
                .whitespace_normal()
                .child(format!("Soubor: {}", result.wim_path))
                .into_any_element(),
        );

        elements.push(
            div()
                .text_size(px(TEXT_BASE))
                .text_color(rgb(COLOR_TEXT_SECONDARY))
                .whitespace_normal()
                .child(format!("Počet edic (indexů): {}", result.image_count))
                .into_any_element(),
        );

        for img in &result.images {
            elements.push(
                div()
                    .p(px(SPACE_MD))
                    .bg(rgb(COLOR_BG_ELEVATED))
                    .rounded_lg()
                    .border(px(1.0))
                    .border_color(rgb(COLOR_BORDER_DEFAULT))
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .gap(px(SPACE_SM))
                            .child(
                                div()
                                    .flex()
                                    .flex_row()
                                    .items_center()
                                    .gap(px(SPACE_MD))
                                    .flex_wrap()
                                    .child(
                                        div()
                                            .font_weight(FontWeight::BOLD)
                                            .text_color(rgb(COLOR_TEXT_PRIMARY))
                                            .child(format!("Index {}: {}", img.index, img.name)),
                                    )
                                    .child(if img.is_pro {
                                        div()
                                            .px(px(SPACE_MD))
                                            .py(px(SPACE_XS))
                                            .bg(rgb_a(COLOR_GLASS_VIOLET, 0.15))
                                            .rounded_md()
                                            .border(px(1.0))
                                            .border_color(rgb_a(COLOR_BORDER_ACCENT, 0.5))
                                            .text_size(px(TEXT_XS))
                                            .font_weight(FontWeight::BOLD)
                                            .text_color(rgb(COLOR_GLASS_VIOLET))
                                            .child("Pro")
                                            .into_any_element()
                                    } else {
                                        div().into_any_element()
                                    }),
                            )
                            .child(
                                div()
                                    .text_size(px(TEXT_SM))
                                    .text_color(rgb(COLOR_TEXT_SECONDARY))
                                    .whitespace_normal()
                                    .child(format!(
                                        "Edice: {} | Popis: {}",
                                        img.edition, img.description
                                    )),
                            )
                            .child(
                                div()
                                    .text_size(px(TEXT_SM))
                                    .text_color(rgb(COLOR_TEXT_SECONDARY))
                                    .whitespace_normal()
                                    .child(format!(
                                        "Architektura: {} | Build: {} | Verze: {} | Jazyk: {}",
                                        img.architecture, img.build, img.version, img.language
                                    )),
                            )
                            .child(
                                div()
                                    .text_size(px(TEXT_SM))
                                    .text_color(rgb(COLOR_TEXT_SECONDARY))
                                    .whitespace_normal()
                                    .child(format!(
                                        "Velikost: {}",
                                        NovaBuilderApp::format_size(img.size_bytes)
                                    )),
                            ),
                    )
                    .into_any_element(),
            );
        }

        if let Some(pro_img) = result.images.iter().find(|img| img.is_pro) {
            elements.push(
                div()
                    .p(px(SPACE_MD))
                    .bg(rgb_a(COLOR_GLASS_GREEN, 0.15))
                    .rounded_lg()
                    .border(px(1.0))
                    .border_color(rgb_a(COLOR_BORDER_SUCCESS, 0.5))
                    .text_size(px(TEXT_BASE))
                    .font_weight(FontWeight::BOLD)
                    .text_color(rgb(COLOR_GLASS_GREEN))
                    .whitespace_normal()
                    .child(format!("🎯 Windows 11 Pro x64 nalezen na indexu {} (Build {}, Jazyk {}, Architektura {})", pro_img.index, pro_img.build, pro_img.language, pro_img.architecture))
                    .into_any_element()
            );
        }

        elements
    }
}

impl Render for NovaBuilderApp {
    fn render(&mut self, _window: &mut Window, cx: &mut Context<Self>) -> impl IntoElement {
        let step = self.current_step;

        if step == WizardStep::Home && !self.hw_requested {
            self.begin_hw_check();
        }
        if let Some(rx) = &self.hw_receiver {
            if let Ok(hw) = rx.try_recv() {
                let tpm_ok = hw.tpm_ok();
                self.hw = Some(hw);
                self.hw_loading = false;
                self.hw_receiver = None;
                if !tpm_ok {
                    self.tpm_bypass_popup = true;
                }
            }
        }
        if let Some(rx) = &self.sha_receiver {
            if let Ok(inspection) = rx.try_recv() {
                let looks_like_windows = inspection.is_windows_media;
                self.iso.inspection = Some(inspection);
                self.iso_loading = false;
                self.sha_receiver = None;
                if !looks_like_windows {
                    self.iso.error = Some("Soubor sice má příponu .iso, ale nedetekujeme v něm Windows instalační médium. Pokud je to opravdu Windows ISO, soubor může být poškozený nebo nestandardní formát.".to_string());
                    self.iso_inspection_complete = true;
                    self.source_ready = false;
                } else {
                    self.iso_inspection_complete = true;
                    let catalog = HashCatalog::load_or_fetch();
                    self.catalog = Some(catalog.clone());
                    self.hash_verification = Some(verify_hash(
                        self.iso.inspection.as_ref().and_then(|i| i.sha256.clone()),
                        &catalog,
                        matches!(self.download_state, DownloadState::Downloaded),
                        self.language,
                    ));
                    // DISM inspection is NOT started automatically; requires explicit consent (no mount without user approval).
                }
            }
        }
        // Handle download progress updates
        if let Some(rx) = &mut self.download_progress_rx {
            while let Ok(progress) = rx.try_recv() {
                self.download_progress = Some(progress);
            }
        }

        // Handle DISM ESD inspection (triggered after ESD download completes)
        if self.dism_inspection_loading
            && self.dism_esd_result.is_none()
            && self.dism_error.is_none()
        {
            if let Some(progress) = &self.download_progress {
                if progress.finished && matches!(self.download_source, DownloadSource::Esd) {
                    if let Some(file_path) = &progress.file_path {
                        self.dism_inspection_loading = true;
                        let path = file_path.clone();
                        let (tx, rx) = std_mpsc::channel();
                        self.dism_receiver = Some(rx);
                        thread::spawn(move || {
                            let result = inspect_esd_file(&path);
                            let _ = tx.send(result);
                        });
                    }
                }
            }
        }

        // Handle DISM results from channel
        if let Some(rx) = &mut self.dism_receiver {
            if let Ok(dism_result) = rx.try_recv() {
                if self.dism_esd_result.is_none() {
                    self.dism_esd_result = Some(dism_result);
                } else if self.dism_iso_result.is_none() {
                    self.dism_iso_result = Some(dism_result);
                }
                self.dism_inspection_loading = false;
                self.dism_receiver = None;
                // Mark DISM inspection complete and update source_ready
                self.dism_inspection_complete = true;
                if let Some(ref result) = self.dism_iso_result {
                    self.source_ready = self.iso_inspection_complete && result.error.is_none();
                } else if let Some(ref result) = self.dism_esd_result {
                    self.source_ready = result.error.is_none();
                }
            }
        }

        div()
            .flex()
            .flex_col()
            .size_full()
            .on_key_down(cx.listener(|this, e: &gpui::KeyDownEvent, _window, cx| {
                let ks = e.keystroke.key.to_lowercase();
                let ctrl = e.keystroke.modifiers.control;
                let shift = e.keystroke.modifiers.shift;
                if ks == "f12" || (ctrl && shift && ks == "d") {
                    this.debug_mode = !this.debug_mode;
                    let ss = AppSettings { debug_mode: this.debug_mode, work_dir: std::env::temp_dir().join("NØVA OS").display().to_string(), prep_language: "cs-CZ".to_string() };
                    ss.save();
                    logger::info("debug", "toggle", if this.debug_mode { "on" } else { "off" }, None, None, None);
                    cx.notify();
                }
            }))
            .bg(linear_gradient(
                135.0,
                linear_color_stop(rgb(COLOR_BG_DEEPEST), 0.0),
                linear_color_stop(rgb(COLOR_BG_DEEP), 1.0),
            ))
            .text_color(rgb(COLOR_TEXT_PRIMARY))
            .font_family("Exo 2")
            .child(
                div()
                    .flex()
                    .flex_row()
                    .items_center()
                    .justify_between()
                    .h(px(40.0))
                    .px(px(SPACE_LG))
                    .bg(rgb(COLOR_BG_DEEP).alpha(0.9))
                    .border_b(px(1.0))
                    .border_color(rgb(COLOR_BORDER_ACCENT).alpha(0.3))
                    .child(
                        div()
                            .flex()
                            .flex_1()
                            .min_w_0()
                            .window_control_area(WindowControlArea::Drag)
                            .child(
                                div()
                                    .text_size(px(TEXT_SM))
                                    .font_weight(FontWeight::BOLD)
                                    .text_color(rgb(COLOR_TEXT_PRIMARY))
                                    .child("NØVA OS Builder")
                            ),
                    )
                    .child(
                        div()
                            .flex()
                            .flex_row()
                            .gap(px(SPACE_SM))
                            .child(
                                div()
                                    .px(px(SPACE_MD))
                                    .py(px(SPACE_SM))
                                    .bg(rgb(COLOR_BG_HOVER))
                                    .rounded_md()
                                    .border(px(1.0))
                                    .border_color(rgb(COLOR_BORDER_DEFAULT))
                                    .cursor_pointer()
                                    .hover(|s| s.bg(rgb(COLOR_BG_ACTIVE)))
                                    .id("min-btn")
                                    .on_click(cx.listener(|_this, _, window, _| {
                                        window.minimize_window();
                                    }))
                                    .child("—"),
                            )
                            .child(
                                div()
                                    .px(px(SPACE_MD))
                                    .py(px(SPACE_SM))
                                    .bg(rgb_a(COLOR_GLASS_RED, 0.1))
                                    .rounded_md()
                                    .border(px(1.0))
                                    .border_color(rgb_a(COLOR_BORDER_ERROR, 0.5))
                                    .cursor_pointer()
                                    .hover(|s| s.bg(rgb_a(COLOR_GLASS_RED, 0.2)))
                                    .id("close-btn")
                                    .on_click(cx.listener(|_this, _, window, _| {
                                        window.remove_window();
                                    }))
                                    .child("✕"),
                            ),
                    ),
            )
            .child(
                div()
                    .flex()
                    .flex_row()
                    .flex_1()
                    .min_w_0()
                    .overflow_hidden()
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .w(px(280.0))
                            .h_full()
                            .bg(rgb(COLOR_BG_DEEP).alpha(0.9))
                            .border_r(px(1.0))
                            .border_color(rgb(COLOR_BORDER_ACCENT).alpha(0.3))
                            .p(px(SPACE_LG))
                            .gap(px(SPACE_LG))
                            .child(
                                div()
                                    .flex()
                                    .flex_col()
                                    .gap(px(SPACE_XS))
                                    .child(
                                        div()
                                            .text_size(px(TEXT_2XL))
                                            .font_weight(FontWeight::BOLD)
                                            .text_color(rgb(COLOR_TEXT_PRIMARY))
                                            .child("NØVA OS™"),
                                    )
                                    .child(
                                        div()
                                            .text_size(px(TEXT_SM))
                                            .text_color(rgb(COLOR_TEXT_MUTED))
                                            .child("Builder v0.1.0 • Pro x64"),
                                    ),
                            )
                            .child(
                                div()
                                    .flex()
                                    .flex_col()
                                    .gap(px(SPACE_SM))
                                    .child(self.render_nav_item(
                                        "Domů",
                                        WizardStep::Home,
                                        step,
                                        cx,
                                        true,
                                    ))
                                    .child(self.render_nav_item(
                                        "Zdroj",
                                        WizardStep::SourceChoice,
                                        step,
                                        cx,
                                        true,
                                    ))
                                    .child(self.render_nav_item(
                                        "Inspekce",
                                        WizardStep::Inspection,
                                        step,
                                        cx,
                                        self.iso.is_valid(),
                                    ))
                                    .child(self.render_nav_item(
                                        "Základní tweaky",
                                        WizardStep::Tweaks,
                                        step,
                                        cx,
                                        self.source_ready,
                                    ))
                                    .child(self.render_nav_item(
                                        "Sestavení média",
                                        WizardStep::Build,
                                        step,
                                        cx,
                                        self.source_ready,
                                    ))
                                    .child(self.render_nav_item(
                                        "Dokončení",
                                        WizardStep::Completion,
                                        step,
                                        cx,
                                        self.source_ready,
                                    )),
                            )
                            .child(div().flex_1())
                            .child(self.render_nav_item(
                                "Nastavení",
                                WizardStep::Settings,
                                step,
                                cx,
                                true,
                            ))
                            .child(self.render_nav_item(
                                "Informace o NØVA OS™",
                                WizardStep::About,
                                step,
                                cx,
                                true,
                            )),
                    )
                    .child(
                        div()
                            .flex()
                            .flex_col()
                            .flex_1()
                            .min_w_0()
                            .w_full()
                            .p(px(SPACE_LG))
                            .id("scroll-content")
                            .child(
                                div()
                                    .flex()
                                    .flex_row()
                                    .justify_between()
                                    .items_center()
                                    .mb(px(SPACE_MD))
                                    .gap(px(SPACE_MD))
                                    .child(
                                        div()
                                            .flex()
                                            .flex_col()
                                            .gap(px(SPACE_XS))
                                            .min_w_0()
                                            .child(
                                                div()
                                                    .text_size(px(TEXT_3XL))
                                                    .font_weight(FontWeight::BOLD)
                                                    .text_color(rgb(COLOR_TEXT_PRIMARY))
                                                    .whitespace_normal()
                                                    .child(match step {
                                                        WizardStep::Home => {
                                                            "".to_string()
                                                        }
                                                        WizardStep::SourceChoice => {
                                                            "Výběr zdroje Windows".to_string()
                                                        }
                                                        WizardStep::Inspection => {
                                                            "Inspekce a ověření".to_string()
                                                        }
                                                        WizardStep::Tweaks => {
                                                            "Základní univerzální tweaky"
                                                                .to_string()
                                                        }
                                                        WizardStep::Build => {
                                                            "Přehled připraveného plánu".to_string()
                                                        }
                                                        WizardStep::Completion => {
                                                            "Sestavení dokončeno".to_string()
                                                        }
                                                        WizardStep::Settings => {
                                                            "Nastavení".to_string()
                                                        }
                                                        WizardStep::About => {
                                                            "Informace o NØVA OS™".to_string()
                                                        }
                                                    }),
                                            ),
                                    ),
                            )
                            .child(
                                div()
                                    .flex()
                                    .flex_col()
                                    .min_w_0()
                                    .w_full()
                                    .p(px(SPACE_LG))
                                    .bg(rgb(COLOR_BG_DEEP).alpha(0.6))
                                    .rounded_xl()
                                    .border(px(1.0))
                                    .border_color(rgb(COLOR_BORDER_ACCENT).alpha(0.2))
                                    .shadow(shadow_medium())
                                    .child(match step {
                                        WizardStep::Home => {
                                            self.render_home_step().into_any_element()
                                        }
                                        WizardStep::SourceChoice => {
                                            self.render_source_choice_step(cx).into_any_element()
                                        }
                                        WizardStep::Inspection => {
                                            self.render_inspection_step(cx).into_any_element()
                                        }
                                        WizardStep::Tweaks => {
                                            self.render_tweaks_step(cx).into_any_element()
                                        }
                                        WizardStep::Build => {
                                            self.render_build_step(cx).into_any_element()
                                        }
                                        WizardStep::Completion => {
                                            self.render_completion_step().into_any_element()
                                        }
                                        WizardStep::Settings => {
                                            self.render_settings_step(cx).into_any_element()
                                        }
                                        WizardStep::About => {
                                            self.render_about_step().into_any_element()
                                        }
                                    }),
                            )
                            .child(
                                div()
                                    .flex()
                                    .flex_row()
                                    .justify_end()
                                    .gap(px(SPACE_MD))
                                    .mt(px(SPACE_LG))
                                    .flex_wrap()
                                    .child(
                                        match step {
                                            WizardStep::Home => self
                                            .btn_primary("Začít", false)
                                            .id("continue-btn")
                                            .on_click(cx.listener(|this, _, _, cx| {
                                                this.current_step = WizardStep::SourceChoice;
                                                cx.notify();
                                            }))
                                            .into_any_element(),

                                        WizardStep::Tweaks => self
                                            .btn_primary("Pokračovat", false)
                                            .id("continue-btn")
                                            .on_click(cx.listener(|this, _, _, cx| {
                                                this.current_step = WizardStep::Build;
                                                cx.notify();
                                            }))
                                            .into_any_element(),
                                        WizardStep::Build => self
                                            .btn_secondary("Ukončit", false)
                                            .id("quit-btn")
                                            .on_click(cx.listener(|_this, _, _, cx| {
                                                cx.quit();
                                            }))
                                            .into_any_element(),
                                        _ => div().id("continue-placeholder").into_any_element(),
                                        }
                                    ),
                            ),
                    ),
            )
            .child(if self.tpm_bypass_popup {
                div()
                    .absolute()
                    .inset_0()
                    .bg(rgb_a(0x000000, 0.6))
                    .flex()
                    .items_center()
                    .justify_center()
                    .child(
                        div()
                            .w(px(520.0))
                            .p(px(24.0))
                            .rounded_xl()
                            .bg(rgb(COLOR_BG_DEEP))
                            .border(px(1.0))
                            .border_color(rgb(COLOR_BORDER_ERROR))
                            .flex()
                            .flex_col()
                            .gap(px(12.0))
                            .child(div().text_size(px(18.0)).font_weight(FontWeight::BOLD).text_color(rgb(COLOR_TEXT_PRIMARY)).child("TPM 2.0 nebyl nalezen"))
                            .child(div().text_size(px(13.0)).text_color(rgb(COLOR_TEXT_SECONDARY)).child("Tento pocitac nesplnuje pozadavek TPM 2.0. Muzete pokracovat s obejitim, ale:"))
                            .child(div().text_size(px(12.0)).text_color(rgb(COLOR_TEXT_SECONDARY)).child("- Funkcnost neni zarucena na vsech zarizenich."))
                            .child(div().text_size(px(12.0)).text_color(rgb(COLOR_TEXT_SECONDARY)).child("- Stabilita systemu muze byt nizsi."))
                            .child(div().text_size(px(12.0)).text_color(rgb(COLOR_TEXT_SECONDARY)).child("- Anticheat systemy her nemusi fungovat (riziko banu)."))
                            .child(
                                div()
                                    .flex()
                                    .gap(px(8.0))
                                    .mt(px(8.0))
                                    .child(div().px(px(14.0)).py(px(8.0)).rounded_md().bg(rgb(COLOR_BG_HOVER)).id("tpm-bypass-cancel").cursor_pointer().child("Zrusit").on_click(cx.listener(|this, _, _, cx| { this.tpm_bypass_popup = false; cx.notify(); })))
                                    .child(div().px(px(14.0)).py(px(8.0)).rounded_md().bg(rgb(COLOR_GLASS_RED)).id("tpm-bypass-accept").cursor_pointer().child("Rozumim rizikum, pokracovat").on_click(cx.listener(|this, _, _, cx| { this.tpm_bypass_enabled = true; this.tpm_bypass_popup = false; cx.notify(); })))
                            )
                    )
            } else {
                div()
            })
    }
}

fn open_iso_dialog(app: &mut NovaBuilderApp, cx: &mut Context<NovaBuilderApp>) {
    let script = r#"
Add-Type -AssemblyName System.Windows.Forms
$dlg = New-Object System.Windows.Forms.OpenFileDialog
$dlg.Filter = 'ISO obrazy (*.iso)|*.iso|Všechny soubory (*.*)|*.*'
$dlg.Title = 'Vyber Windows ISO'
if ($dlg.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) { Write-Output $dlg.FileName }
"#;
    let mut cmd = std::process::Command::new("powershell");
    cmd.args([
        "-NoProfile",
        "-NonInteractive",
        "-WindowStyle",
        "Hidden",
        "-Command",
        script,
    ]);
    #[cfg(windows)]
    cmd.creation_flags(CREATE_NO_WINDOW);
    let out = cmd.output();
    match out {
        Ok(o) => {
            let s = String::from_utf8_lossy(&o.stdout).trim().to_string();
            if !s.is_empty() {
                app.validate_iso_path(PathBuf::from(s), cx);
            }
        }
        Err(e) => {
            app.iso.error = Some(format!("Dialog se nepodařilo spustit: {}", e));
        }
    }
}

fn render_language_option(
    language: HashLanguage,
    target: HashLanguage,
    cx: &mut Context<NovaBuilderApp>,
) -> impl IntoElement {
    let active = language == target;
    let bg = if active {
        rgb_a(COLOR_GLASS_VIOLET, 0.2)
    } else {
        rgb(COLOR_BG_ELEVATED)
    };
    let border = if active {
        rgb(COLOR_BORDER_ACCENT)
    } else {
        rgb(COLOR_BORDER_DEFAULT)
    };
    let text = if active {
        rgb(COLOR_TEXT_PRIMARY)
    } else {
        rgb(COLOR_TEXT_SECONDARY)
    };
    div()
        .px(px(SPACE_MD))
        .py(px(SPACE_SM))
        .bg(bg)
        .rounded_md()
        .border(px(1.0))
        .border_color(border)
        .text_size(px(TEXT_SM))
        .text_color(text)
        .font_weight(if active {
            FontWeight::BOLD
        } else {
            FontWeight::NORMAL
        })
        .cursor_pointer()
        .hover(|s| s.bg(rgb_a(COLOR_GLASS_VIOLET, 0.1)))
        .id(format!("lang-{}-", target.key()))
        .on_click(cx.listener(move |this, _, _, cx| {
            this.language = target;
            this.hash_verification = None;
            cx.notify();
        }))
        .child(format!(
            "{} — {}",
            target.label(),
            if active { "vybrán" } else { "vyber" }
        ))
}

/// Zobrazený název jazyka pro dropdown ESD katalogu. Kód jen interně
/// ("cs-cz"), uživateli se zobrazuje jen název jazyka ("Čeština").
fn language_display(language: &str) -> String {
    match language.to_ascii_lowercase().as_str() {
        "bg-bg" | "bg" => "Български".to_string(),
        "da-dk" | "da" => "Dansk".to_string(),
        "el-gr" | "el" => "Ελληνικά".to_string(),
        "cs-cz" | "cs" | "cs-cz-x" | "cz" => "Čeština".to_string(),
        "sk-sk" | "sk" | "sl-sk" => "Slovenčina".to_string(),
        "en-us" | "en" => "English".to_string(),
        "en-gb" => "English (UK)".to_string(),
        "de-de" | "de" => "Deutsch".to_string(),
        "fr-fr" | "fr" => "Français".to_string(),
        "es-es" | "es" => "Español".to_string(),
        "it-it" | "it" => "Italiano".to_string(),
        "pt-pt" | "pt-br" | "pt" => "Português".to_string(),
        "nl-nl" | "nl" => "Nederlands".to_string(),
        "pl-pl" | "pl" => "Polski".to_string(),
        "ru-ru" | "ru" => "Русский".to_string(),
        "uk-ua" | "uk" => "Українська".to_string(),
        "ja-jp" | "ja" => "日本語".to_string(),
        "ko-kr" | "ko" => "한국어".to_string(),
        "zh-cn" | "zh" => "中文".to_string(),
        "tr-tr" | "tr" => "Türkçe".to_string(),
        "he-il" | "he" => "עברית".to_string(),
        "ar-sa" | "ar" => "العربية".to_string(),
        "hi-in" | "hi" => "हिन्दी".to_string(),
        "id-id" | "id" => "Bahasa Indonesia".to_string(),
        "vi-vn" | "vi" => "Tiếng Việt".to_string(),
        "th-th" | "th" => "ไทย".to_string(),
        "fi-fi" | "fi" => "Suomi".to_string(),
        "sv-se" | "sv" => "Svenska".to_string(),
        "nb-no" | "no" | "nn-no" => "Norsk".to_string(),
        "da-dk" | "da" => "Dansk".to_string(),
        "hu-hu" | "hu" => "Magyar".to_string(),
        "ro-ro" | "ro" => "Română".to_string(),
        "hr-hr" | "hr" => "Hrvatski".to_string(),
        "sl-si" | "sl" => "Slovenščina".to_string(),
        "bg-bg" | "bg" => "Български".to_string(),
        "el-gr" | "el" => "Ελληνικά".to_string(),
        other => capitalize(language),
    }
}

fn capitalize(s: &str) -> String {
    let mut chars = s.chars();
    match chars.next() {
        Some(first) => first.to_uppercase().collect::<String>() + chars.as_str(),
        None => String::new(),
    }
}

#[derive(Clone, Copy, PartialEq, Eq)]
enum BadgeVariant {
    Success,
    Warning,
    Error,
    Info,
    Violet,
    Neutral,
    Primary,
}

fn main() {
    let args: Vec<String> = std::env::args().collect();
    if args.iter().any(|a| a == "--helper") {
        run_elevated_helper(&args);
        return;
    }
    let rt = tokio::runtime::Builder::new_multi_thread()
        .enable_all()
        .build()
        .expect("tokio runtime");
    let _guard = rt.enter();
    let settings = AppSettings::load();
    let debug_mode_init = settings.debug_mode;
    logger::info("settings", "load", "ok", None, None, None);
    application().run(move |cx: &mut App| {
        // keep runtime alive for the process lifetime
        let _rt = rt;
        if let Err(error) = cx.text_system().add_fonts(vec![std::borrow::Cow::Borrowed(
            include_bytes!("../assets/Exo2[wght].ttf").as_slice(),
        )]) {
            eprintln!("Nepodařilo se načíst vestavěný font Exo 2: {error}");
        }
        let bounds = Bounds::centered(None, size(px(1400.0), px(900.0)), cx);
        cx.open_window(
            WindowOptions {
                window_bounds: Some(WindowBounds::Windowed(bounds)),
                is_resizable: false,
                titlebar: Some(TitlebarOptions {
                    title: Some("NØVA OS™ Builder".into()),
                    appears_transparent: true,
                    traffic_light_position: None,
                }),
                ..Default::default()
            },
            |_, cx| {
                cx.new(move |_| NovaBuilderApp {
                    current_step: WizardStep::Home,
                    iso: IsoSelection::empty(),
                    tweak_selection: TweakSelection::default(),
                    plan_message: None,
                    hw: None,
                    hw_loading: false,
                    hw_requested: false,
                    iso_loading: false,
                    hw_receiver: None,
                    sha_receiver: None,
                    dism_receiver: None,
                    catalog: None,
                    hash_verification: None,
                    download_state: DownloadState::Local,
                    language: HashLanguage::Czech,
                    operation: OperationState::idle(),
                    download_progress: None,
                    download_progress_rx: None,
                    download_cancel_tx: None,
                    download_lang: DownloadLanguage::Czech,
                    download_blocked: false,
                    download_blocked_reason: None,
                    download_url: None,
                    download_source: DownloadSource::Iso,
                    esd_catalog: None,
                    esd_catalog_error: None,
                    esd_selected_entry: None,
                    esd_catalog_loading: false,
                    esd_lang_menu_open: false,
                    dism_inspection_loading: false,
                    dism_esd_result: None,
                    dism_iso_result: None,
                    dism_error: None,
                    iso_inspection_complete: false,
                    dism_inspection_complete: false,
                    source_ready: false,
                    tpm_ok: false,
                    tpm_bypass_enabled: false,
                    tpm_bypass_popup: false,
                    uac_helper_status: None,
                    uac_helper_rx: None,
                    debug_mode: AppSettings::load().debug_mode,
                    debug_mouse: None,
                    debug_last: None,
                })
            },
        )
        .detach_and_log_err(cx);
        cx.activate(true);
    });
}

fn run_elevated_helper(args: &[String]) {
    use crate::servicing::{run_servicing_pipeline, ServicingProgress};
    use crate::tweaks::{TweakCategory, TweakSelection};
    use std::collections::HashMap;
    use std::fs;
    let mut params_file: Option<String> = None;
    let mut out_log: Option<String> = None;
    let mut i = 0;
    while i < args.len() {
        if args[i] == "--params" && i + 1 < args.len() { params_file = Some(args[i+1].clone()); }
        if args[i] == "--log" && i + 1 < args.len() { out_log = Some(args[i+1].clone()); }
        i += 1;
    }
    let log_path = out_log.unwrap_or_else(|| "helper.log".to_string());
    let mut write_log = |line: &str| { let _ = fs::write(&log_path, line); };
    let params_path = match params_file { Some(p) => p, None => { write_log("CHYBA: chybí --params"); std::process::exit(2); } };
    let raw = match fs::read_to_string(&params_path) { Ok(r) => r, Err(e) => { write_log(&format!("CHYBA: nelze číst params: {}", e)); std::process::exit(2); } };
    #[derive(serde::Deserialize)]
    struct Params { source_iso: String, work_dir: String, output_iso: String, tweak_enabled: HashMap<String,bool>, labconfig_opt_in: bool, labconfig_disclaimer_ack: bool }
    let params: Params = match serde_json::from_str(&raw) { Ok(p) => p, Err(e) => { write_log(&format!("CHYBA: neplatný JSON: {}", e)); std::process::exit(2); } };
    let mut sel = TweakSelection::default();
    for (k,v) in &params.tweak_enabled {
        if let Some(cat) = TweakCategory::all().iter().find(|c| format!("{:?}", c) == *k) { sel.set_enabled(*cat, *v); }
    }
    let source = std::path::PathBuf::from(&params.source_iso);
    let work = std::path::PathBuf::from(&params.work_dir);
    let output = std::path::PathBuf::from(&params.output_iso);
    let _ = fs::create_dir_all(&work);
    let mut progress: Vec<ServicingProgress> = Vec::new();
    let res = run_servicing_pipeline(&source, &work, &output, &sel, params.labconfig_opt_in, params.labconfig_disclaimer_ack, &mut progress, &mut |p| {
        let line = format!("[{}] {}% - {}", p.stage, p.percent, p.message);
        let _ = fs::write(&log_path, line);
    });
    if res.success { write_log("OK: servicing dokončeno"); std::process::exit(0); }
    else if let Some(b) = res.blocker { write_log(&format!("BLOKACE: {}", b)); std::process::exit(3); }
    else if let Some(e) = res.error { write_log(&format!("CHYBA: {}", e)); std::process::exit(1); }
    else { write_log("CHYBA: neznámý výsledek"); std::process::exit(1); }
}
