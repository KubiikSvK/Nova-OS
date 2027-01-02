#![windows_subsystem = "windows"]

use gpui::*;
use gpui_platform::application;
use sysinfo::System;
use std::time::Duration;

mod providers {
    pub mod applications;
    pub mod drivers;
    pub mod profiles;
    pub mod diagnostics;
    pub mod window_control;
}

use providers::applications::{fetch_applications, InstalledApp, AppSource};
use providers::drivers::{fetch_drivers, fetch_devices, fetch_driver_store, DriverInfo, DeviceInfo, DriverStoreEntry};
use providers::profiles::{fetch_system_profiles, fetch_power_plans, fetch_game_mode, fetch_focus_assist, SystemProfile, PowerPlan, GameModeState, FocusAssistState, ProfileSetting};
use providers::diagnostics::{fetch_system_logs, fetch_application_logs, fetch_reliability_history, fetch_performance_counters, generate_health_report, export_diagnostics_json, EventLogEntry, ReliabilityRecord, PerformanceCounter, SystemHealthReport};
use providers::window_control::{fetch_all_windows, fetch_window_tree, get_foreground_window, WindowInfo, WindowTreeNode};

const GRAPHITE_950: u32 = 0x101014;
const GRAPHITE_900: u32 = 0x17171E;
const GRAPHITE_800: u32 = 0x22222C;
const GRAPHITE_700: u32 = 0x30303C;
const VIOLET_500: u32 = 0x8B5CF6;
const VIOLET_400: u32 = 0xA78BFA;
const TEXT_PRIMARY: u32 = 0xF4F2F8;
const TEXT_SECONDARY: u32 = 0xB8B5C2;
const TEXT_MUTED: u32 = 0x8A8896;
const SUCCESS: u32 = 0x42B883;
const WARNING: u32 = 0xF59E0B;
const ERROR_COLOR: u32 = 0xEF4444;
const CYAN_400: u32 = 0x22D3EE;

#[derive(Clone, Copy, PartialEq, Eq)]
enum Nav { Overview, Applications, Drivers, Profiles, System, Personalization, Diagnostics, Settings }
impl Nav {
    fn label(self)->&'static str {
        match self { Nav::Overview=>"Přehled", Nav::Applications=>"Aplikace", Nav::Drivers=>"Ovladače", Nav::Profiles=>"Profily", Nav::System=>"Systém", Nav::Personalization=>"Personalizace", Nav::Diagnostics=>"Diagnostika", Nav::Settings=>"Nastavení" }
    }
    fn all()->[Nav;8]{[Nav::Overview,Nav::Applications,Nav::Drivers,Nav::Profiles,Nav::System,Nav::Personalization,Nav::Diagnostics,Nav::Settings]}
}

#[derive(Clone)]
enum DataState<T> {
    Loading,
    Loaded(T),
    Error(String),
}

impl<T> DataState<T> {
    fn is_loading(&self) -> bool { matches!(self, DataState::Loading) }
    fn as_ref(&self) -> Option<&T> { match self { DataState::Loaded(v) => Some(v), _ => None } }
    fn error_msg(&self) -> Option<&str> { match self { DataState::Error(e) => Some(e), _ => None } }
}

struct CCApp {
    nav: Nav,
    cpu: f32,
    mem_used: u64,
    mem_total: u64,
    sys: System,
    show_debug: bool,

    applications: DataState<Vec<InstalledApp>>,
    drivers: DataState<Vec<DriverInfo>>,
    devices: DataState<Vec<DeviceInfo>>,
    driver_store: DataState<Vec<DriverStoreEntry>>,
    profiles: DataState<Vec<SystemProfile>>,
    power_plans: DataState<Vec<PowerPlan>>,
    game_mode: DataState<GameModeState>,
    focus_assist: DataState<FocusAssistState>,
    system_logs: DataState<Vec<EventLogEntry>>,
    app_logs: DataState<Vec<EventLogEntry>>,
    reliability: DataState<Vec<ReliabilityRecord>>,
    perf_counters: DataState<Vec<PerformanceCounter>>,
    health_report: DataState<SystemHealthReport>,
    windows: DataState<Vec<WindowInfo>>,
    window_tree: DataState<Vec<WindowTreeNode>>,
    foreground_window: DataState<Option<WindowInfo>>,

    app_filter: String,
    driver_filter: String,
    log_filter: String,
    selected_app: Option<usize>,
    selected_driver: Option<usize>,
    selected_device: Option<usize>,
    selected_profile: Option<usize>,
    selected_log: Option<usize>,
}

impl CCApp {
    fn new() -> Self {
        let mut sys = System::new_all();
        sys.refresh_all();
        Self {
            nav: Nav::Overview,
            cpu: sys.global_cpu_usage(),
            mem_used: sys.used_memory(),
            mem_total: sys.total_memory(),
            sys,
            show_debug: false,
            applications: DataState::Loading,
            drivers: DataState::Loading,
            devices: DataState::Loading,
            driver_store: DataState::Loading,
            profiles: DataState::Loading,
            power_plans: DataState::Loading,
            game_mode: DataState::Loading,
            focus_assist: DataState::Loading,
            system_logs: DataState::Loading,
            app_logs: DataState::Loading,
            reliability: DataState::Loading,
            perf_counters: DataState::Loading,
            health_report: DataState::Loading,
            windows: DataState::Loading,
            window_tree: DataState::Loading,
            foreground_window: DataState::Loading,
            app_filter: String::new(),
            driver_filter: String::new(),
            log_filter: String::new(),
            selected_app: None,
            selected_driver: None,
            selected_device: None,
            selected_profile: None,
            selected_log: None,
        }
    }

    fn reload_all(&mut self, cx: &mut Context<Self>) {
        self.applications = DataState::Loading;
        cx.spawn(async move |this, cx| {
            let apps = fetch_applications().await;
            this.update(cx, |this, cx| {
                this.applications = match apps { Ok(a) => DataState::Loaded(a), Err(e) => DataState::Error(e) };
                cx.notify();
            }).ok();
        }).detach();

        self.drivers = DataState::Loading;
        self.devices = DataState::Loading;
        self.driver_store = DataState::Loading;
        cx.spawn(async move |this, cx| {
            let (drivers, devices, driver_store) = tokio::join!(
                fetch_drivers(),
                fetch_devices(),
                fetch_driver_store()
            );
            this.update(cx, |this, cx| {
                this.drivers = match drivers { Ok(d) => DataState::Loaded(d), Err(e) => DataState::Error(e) };
                this.devices = match devices { Ok(d) => DataState::Loaded(d), Err(e) => DataState::Error(e) };
                this.driver_store = match driver_store { Ok(d) => DataState::Loaded(d), Err(e) => DataState::Error(e) };
                cx.notify();
            }).ok();
        }).detach();

        self.profiles = DataState::Loading;
        self.power_plans = DataState::Loading;
        self.game_mode = DataState::Loading;
        self.focus_assist = DataState::Loading;
        cx.spawn(async move |this, cx| {
            let (profiles, power_plans, game_mode, focus_assist) = tokio::join!(
                fetch_system_profiles(),
                fetch_power_plans(),
                fetch_game_mode(),
                fetch_focus_assist()
            );
            this.update(cx, |this, cx| {
                this.profiles = match profiles { Ok(p) => DataState::Loaded(p), Err(e) => DataState::Error(e) };
                this.power_plans = match power_plans { Ok(p) => DataState::Loaded(p), Err(e) => DataState::Error(e) };
                this.game_mode = match game_mode { Ok(g) => DataState::Loaded(g), Err(e) => DataState::Error(e) };
                this.focus_assist = match focus_assist { Ok(f) => DataState::Loaded(f), Err(e) => DataState::Error(e) };
                cx.notify();
            }).ok();
        }).detach();

        self.system_logs = DataState::Loading;
        self.app_logs = DataState::Loading;
        self.reliability = DataState::Loading;
        self.perf_counters = DataState::Loading;
        self.health_report = DataState::Loading;
        cx.spawn(async move |this, cx| {
            let (sys_logs, app_logs, reliability, perf, health) = tokio::join!(
                fetch_system_logs(100),
                fetch_application_logs(100),
                fetch_reliability_history(),
                fetch_performance_counters(),
                generate_health_report()
            );
            this.update(cx, |this, cx| {
                this.system_logs = match sys_logs { Ok(l) => DataState::Loaded(l), Err(e) => DataState::Error(e) };
                this.app_logs = match app_logs { Ok(l) => DataState::Loaded(l), Err(e) => DataState::Error(e) };
                this.reliability = match reliability { Ok(r) => DataState::Loaded(r), Err(e) => DataState::Error(e) };
                this.perf_counters = match perf { Ok(p) => DataState::Loaded(p), Err(e) => DataState::Error(e) };
                this.health_report = match health { Ok(h) => DataState::Loaded(h), Err(e) => DataState::Error(e) };
                cx.notify();
            }).ok();
        }).detach();

        self.windows = DataState::Loading;
        self.window_tree = DataState::Loading;
        self.foreground_window = DataState::Loading;
        cx.spawn(async move |this, cx| {
            let (windows, tree, fg) = tokio::join!(
                fetch_all_windows(),
                fetch_window_tree(),
                get_foreground_window()
            );
            this.update(cx, |this, cx| {
                this.windows = match windows { Ok(w) => DataState::Loaded(w), Err(e) => DataState::Error(e) };
                this.window_tree = match tree { Ok(t) => DataState::Loaded(t), Err(e) => DataState::Error(e) };
                this.foreground_window = match fg { Ok(f) => DataState::Loaded(f), Err(e) => DataState::Error(e) };
                cx.notify();
            }).ok();
        }).detach();
    }
}

impl Render for CCApp {
    fn render(&mut self, window: &mut Window, cx: &mut Context<Self>) -> impl IntoElement {
        let nav = self.nav;
        let bg = rgb(GRAPHITE_950); let surface = rgb(GRAPHITE_900); let border = rgb(GRAPHITE_700);
        let text = rgb(TEXT_PRIMARY); let muted = rgb(TEXT_SECONDARY); let accent = rgb(VIOLET_500);
        let cpu = self.cpu; let mu = self.mem_used; let mt = self.mem_total;

        let nav_items: Vec<_> = Nav::all().iter().map(|n| {
            let active = *n == nav;
            let ncopy = *n;
            div().id("nav-item")
                .px(px(10.0)).py(px(8.0)).rounded_md().cursor_pointer()
                .bg(if active { rgb(GRAPHITE_800) } else { rgb(GRAPHITE_900) })
                .border(px(1.0)).border_color(if active { accent } else { border })
                .text_size(px(12.0)).text_color(text)
                .child(n.label())
                .on_click(cx.listener(move |this, _ev: &ClickEvent, _window, cx| {
                    this.nav = ncopy;
                    cx.notify();
                }))
        }).collect();

        div().flex().flex_col().size_full().bg(bg).text_color(text)
            .child(div().h(px(44.0)).px(px(20.0)).flex().items_center().justify_between().border_b(px(1.0)).border_color(border)
                .child(div().text_size(px(16.0)).font_weight(FontWeight::BOLD).child("NØVA Control Center"))
                .child(div().text_size(px(12.0)).text_color(muted).child(nav.label())))
            .child(div().flex_1().flex().gap(px(12.0)).p(px(12.0))
                .child(div().w(px(180.0)).flex().flex_col().gap(px(4.0))
                    .children(nav_items)
                    .child(div().flex_1().flex().flex_col().justify_end().gap(px(8.0))
                        .child(div().id("refresh-btn")
                            .px(px(12.0)).py(px(8.0)).rounded_md().bg(accent).text_size(px(12.0)).text_color(text).cursor_pointer().child("Obnovit vše")
                            .on_click(cx.listener(|this, _ev: &ClickEvent, _window, cx| {
                                this.reload_all(cx);
                            })))
                        .child(div().id("debug-toggle").px(px(12.0)).py(px(6.0)).rounded_md().bg(rgb(GRAPHITE_800)).border(px(1.0)).border_color(border).text_size(px(11.0)).text_color(muted).cursor_pointer()
                            .child(if self.show_debug { "[debug] ON" } else { "[debug] OFF" })
                            .on_click(cx.listener(|this, _ev: &ClickEvent, _window, cx| {
                                this.show_debug = !this.show_debug;
                                cx.notify();
                            }))))
                )
                .child(div().flex_1().flex().flex_col().gap(px(10.0))
                    .child(div().text_size(px(22.0)).font_weight(FontWeight::BOLD).child(nav.label()))
                    .child(self.render_content(window, cx))
                    .child(self.render_footer(window, cx))
                )
            )
    }
}

impl CCApp {
    fn render_content(&mut self, window: &mut Window, cx: &mut Context<Self>) -> impl IntoElement {
        let surface = rgb(GRAPHITE_900); let border = rgb(GRAPHITE_700);
        let text = rgb(TEXT_PRIMARY); let muted = rgb(TEXT_SECONDARY); let accent = rgb(VIOLET_500);
        let success = rgb(SUCCESS); let warning = rgb(WARNING); let error = rgb(ERROR_COLOR);
        let cyan = rgb(CYAN_400);

        match self.nav {
            Nav::Overview => self.render_overview(window, cx).into_any_element(),
            Nav::Applications => self.render_applications(window, cx).into_any_element(),
            Nav::Drivers => self.render_drivers(window, cx).into_any_element(),
            Nav::Profiles => self.render_profiles(window, cx).into_any_element(),
            Nav::System => self.render_system(window, cx).into_any_element(),
            Nav::Personalization => div().text_size(px(13.0)).text_color(muted).child("Téma a personalizace — připraveno").into_any_element(),
            Nav::Diagnostics => self.render_diagnostics(window, cx).into_any_element(),
            Nav::Settings => div().text_size(px(13.0)).text_color(muted).child("Nastavení aplikace").into_any_element(),
        }
    }

    fn kpi_card(&self, label: String, value: String, muted: Rgba, text: Rgba, _accent: Rgba) -> Div {
        div().flex_1().p(px(16.0)).rounded_lg().bg(rgb(GRAPHITE_800)).border(px(1.0)).border_color(rgb(GRAPHITE_700))
            .child(div().text_size(px(11.0)).text_color(muted).child(label))
            .child(div().text_size(px(24.0)).font_weight(FontWeight::BOLD).text_color(text).child(value))
    }

    fn health_card(&self, title: String, value: String, color: Rgba) -> Div {
        let border = rgb(GRAPHITE_700);
        div().p(px(12.0)).rounded_lg().bg(rgb(GRAPHITE_800)).border(px(1.0)).border_color(border)
            .child(div().text_size(px(11.0)).text_color(rgb(TEXT_SECONDARY)).child(title))
            .child(div().text_size(px(20.0)).font_weight(FontWeight::BOLD).text_color(color).child(value))
    }

    fn perf_card(&self, name: String, value: String, text: Rgba, muted: Rgba, border: Rgba) -> Div {
        div().p(px(12.0)).rounded_lg().bg(rgb(GRAPHITE_800)).border(px(1.0)).border_color(border)
            .child(div().text_size(px(11.0)).text_color(muted).child(name))
            .child(div().text_size(px(18.0)).font_weight(FontWeight::BOLD).text_color(text).child(value))
    }

    fn profile_header(&self) -> Div {
        let muted = rgb(TEXT_SECONDARY);
        div().px(px(12.0)).py(px(8.0)).bg(rgb(GRAPHITE_800)).text_color(muted).text_size(px(11.0))
            .child(div().flex().gap(px(12.0))
                .child(div().flex_1().child("Profil".to_string()))
                .child(div().flex_1().child("Popis".to_string()))
                .child(div().w(px(100.0)).child("Stav".to_string()))
                .child(div().w(px(100.0)).child("Nastavení".to_string()))
            )
    }

    fn profile_setting_header(&self) -> Div {
        let muted = rgb(TEXT_SECONDARY);
        div().px(px(12.0)).py(px(6.0)).bg(rgb(GRAPHITE_800)).text_color(muted).text_size(px(11.0))
            .child(div().flex().gap(px(12.0))
                .child(div().flex_1().child("Nastavení".to_string()))
                .child(div().w(px(150.0)).child("Hodnota".to_string()))
                .child(div().w(px(80.0)).child("Dopad".to_string()))
                .child(div().flex_1().child("Popis".to_string()))
            )
    }

    fn profile_setting_row(&self, s: &ProfileSetting) -> Div {
        let display_name = s.display_name.clone();
        let value = s.value.clone();
        let impact = s.impact.clone();
        let description = s.description.clone();

        let impact_color = match impact.as_str() {
            "High" => rgb(ERROR_COLOR),
            "Medium" => rgb(WARNING),
            _ => rgb(SUCCESS),
        };
        div().px(px(12.0)).py(px(6.0)).bg(rgb(GRAPHITE_900)).text_color(rgb(TEXT_PRIMARY)).text_size(px(12.0))
            .child(div().flex().gap(px(12.0))
                .child(div().flex_1().child(display_name))
                .child(div().w(px(150.0)).text_color(rgb(TEXT_SECONDARY)).child(value))
                .child(div().w(px(80.0)).child(
                    div().px(px(6.0)).py(px(2.0)).rounded_sm()
                        .bg(impact_color).text_color(rgb(TEXT_PRIMARY)).text_size(px(10.0)).child(impact)
                ))
                .child(div().flex_1().text_color(rgb(TEXT_SECONDARY)).child(description))
            )
    }

    fn log_header(&self) -> Div {
        let muted = rgb(TEXT_SECONDARY);
        div().px(px(12.0)).py(px(6.0)).bg(rgb(GRAPHITE_800)).text_color(muted).text_size(px(11.0))
            .child(div().flex().gap(px(12.0))
                .child(div().w(px(150.0)).child("Čas".to_string()))
                .child(div().w(px(80.0)).child("Úroveň".to_string()))
                .child(div().w(px(150.0)).child("Zdroj".to_string()))
                .child(div().w(px(80.0)).child("Event ID".to_string()))
                .child(div().flex_1().child("Zpráva".to_string()))
            )
    }

    fn log_row(&self, l: &EventLogEntry) -> Div {
        let level = l.level.clone();
        let source = l.source.clone();
        let message = l.message.clone();
        let time_created = l.time_created.clone();
        let event_id = l.event_id;

        let level_color = match level.as_str() {
            "Error" | "Critical" => rgb(ERROR_COLOR),
            "Warning" => rgb(WARNING),
            "Information" => rgb(SUCCESS),
            _ => rgb(TEXT_SECONDARY),
        };
        let time_short = time_created[..19.min(time_created.len())].to_string();

        div().px(px(12.0)).py(px(6.0)).bg(rgb(GRAPHITE_900)).text_color(rgb(TEXT_PRIMARY)).text_size(px(11.0))
            .child(div().flex().gap(px(12.0))
                .child(div().w(px(150.0)).text_color(rgb(TEXT_SECONDARY)).child(time_short))
                .child(div().w(px(80.0)).child(
                    div().px(px(6.0)).py(px(2.0)).rounded_sm()
                        .bg(level_color).text_color(rgb(TEXT_PRIMARY)).text_size(px(10.0)).child(level)
                ))
                .child(div().w(px(150.0)).text_color(rgb(TEXT_SECONDARY)).child(source))
                .child(div().w(px(80.0)).text_color(rgb(TEXT_SECONDARY)).child(event_id.to_string()))
                .child(div().flex_1().text_color(rgb(TEXT_PRIMARY)).child(message))
            )
    }

    fn reliability_header(&self) -> Div {
        let muted = rgb(TEXT_SECONDARY);
        div().px(px(12.0)).py(px(6.0)).bg(rgb(GRAPHITE_800)).text_color(muted).text_size(px(11.0))
            .child(div().flex().gap(px(12.0))
                .child(div().w(px(120.0)).child("Datum".to_string()))
                .child(div().w(px(120.0)).child("Stability Index".to_string()))
                .child(div().flex_1().child("Počet událostí".to_string()))
            )
    }

    fn reliability_row(&self, r: &ReliabilityRecord) -> Div {
        let date = r.date.clone();
        let stability_index = r.stability_index;
        let events_len = r.events.len();

        let si_color = if stability_index >= 8.0 { rgb(SUCCESS) } else if stability_index >= 5.0 { rgb(WARNING) } else { rgb(ERROR_COLOR) };
        let date_short = date[..10.min(date.len())].to_string();

        div().px(px(12.0)).py(px(6.0)).bg(rgb(GRAPHITE_900)).text_color(rgb(TEXT_PRIMARY)).text_size(px(11.0))
            .child(div().flex().gap(px(12.0))
                .child(div().w(px(120.0)).text_color(rgb(TEXT_SECONDARY)).child(date_short))
                .child(div().w(px(120.0)).child(
                    div().text_color(si_color).font_weight(FontWeight::BOLD).child(format!("{:.1}/10", stability_index))
                ))
                .child(div().flex_1().text_color(rgb(TEXT_SECONDARY)).child(events_len.to_string()))
            )
    }

    fn driver_header(&self) -> Div {
        let muted = rgb(TEXT_SECONDARY);
        div().px(px(12.0)).py(px(8.0)).bg(rgb(GRAPHITE_800)).text_color(muted).text_size(px(11.0))
            .child(div().flex().gap(px(12.0))
                .child(div().flex_1().child("Název zařízení".to_string()))
                .child(div().w(px(100.0)).child("Verze".to_string()))
                .child(div().w(px(150.0)).child("Poskytovatel".to_string()))
                .child(div().w(px(100.0)).child("Datum".to_string()))
                .child(div().w(px(120.0)).child("Třída".to_string()))
                .child(div().w(px(80.0)).child("Podpisaný".to_string()))
            )
    }

    fn driver_row(&self, d: &DriverInfo) -> Div {
        let name = d.name.clone();
        let version = d.version.clone();
        let provider = d.provider.clone();
        let date = d.date.clone();
        let class = d.class.clone();
        let is_signed = d.is_signed;

        div().px(px(12.0)).py(px(8.0)).bg(rgb(GRAPHITE_900)).text_color(rgb(TEXT_PRIMARY)).text_size(px(12.0))
            .child(div().flex().gap(px(12.0))
                .child(div().flex_1().child(name))
                .child(div().w(px(100.0)).text_color(rgb(TEXT_SECONDARY)).child(version))
                .child(div().w(px(150.0)).text_color(rgb(TEXT_SECONDARY)).child(provider))
                .child(div().w(px(100.0)).text_color(rgb(TEXT_SECONDARY)).child(date))
                .child(div().w(px(120.0)).text_color(rgb(TEXT_SECONDARY)).child(class))
                .child(div().w(px(80.0)).child(
                    div().px(px(6.0)).py(px(2.0)).rounded_sm()
                        .bg(if is_signed { rgb(SUCCESS) } else { rgb(WARNING) })
                        .text_color(rgb(TEXT_PRIMARY)).text_size(px(10.0))
                        .child(if is_signed { "Ano" } else { "Ne" })
                ))
            )
    }

    fn device_header(&self) -> Div {
        let muted = rgb(TEXT_SECONDARY);
        div().px(px(12.0)).py(px(8.0)).bg(rgb(GRAPHITE_800)).text_color(muted).text_size(px(11.0))
            .child(div().flex().gap(px(12.0))
                .child(div().flex_1().child("Název".to_string()))
                .child(div().w(px(150.0)).child("Třída".to_string()))
                .child(div().w(px(150.0)).child("Výrobce".to_string()))
                .child(div().w(px(100.0)).child("Stav".to_string()))
                .child(div().flex_1().child("Ovladač".to_string()))
            )
    }

    fn device_row(&self, d: &DeviceInfo) -> Div {
        let name = d.name.clone();
        let class = d.class.clone();
        let manufacturer = d.manufacturer.clone();
        let status = d.status.clone();
        let driver_name = d.driver.as_ref().map(|dr| dr.name.clone()).unwrap_or_else(|| "Žádný".to_string());

        div().px(px(12.0)).py(px(8.0)).bg(rgb(GRAPHITE_900)).text_color(rgb(TEXT_PRIMARY)).text_size(px(12.0))
            .child(div().flex().gap(px(12.0))
                .child(div().flex_1().child(name))
                .child(div().w(px(150.0)).text_color(rgb(TEXT_SECONDARY)).child(class))
                .child(div().w(px(150.0)).text_color(rgb(TEXT_SECONDARY)).child(manufacturer))
                .child(div().w(px(100.0)).child(
                    div().px(px(6.0)).py(px(2.0)).rounded_sm()
                        .bg(if status == "OK" { rgb(SUCCESS) } else { rgb(WARNING) })
                        .text_color(rgb(TEXT_PRIMARY)).text_size(px(10.0)).child(status)
                ))
                .child(div().flex_1().text_color(rgb(TEXT_SECONDARY)).child(driver_name))
            )
    }
}

impl CCApp {
    fn render_overview(&mut self, _window: &mut Window, _cx: &mut Context<Self>) -> impl IntoElement {
        let surface = rgb(GRAPHITE_900); let border = rgb(GRAPHITE_700);
        let text = rgb(TEXT_PRIMARY); let muted = rgb(TEXT_SECONDARY); let accent = rgb(VIOLET_500);
        let success = rgb(SUCCESS); let warning = rgb(WARNING); let error = rgb(ERROR_COLOR);
        let mu = self.mem_used; let mt = self.mem_total;

        let apps_count = self.applications.as_ref().map(|v| v.len()).unwrap_or(0).to_string();
        let drivers_count = self.drivers.as_ref().map(|v| v.len()).unwrap_or(0).to_string();

        let kpi_section = div().flex().gap(px(12.0))
            .child(self.kpi_card("CPU".to_string(), format!("{:.1} %", self.cpu), muted, text, accent))
            .child(self.kpi_card("Paměť".to_string(), format!("{} / {} MB", mu/1024/1024, mt/1024/1024), muted, text, accent))
            .child(self.kpi_card("Aplikace".to_string(), apps_count, muted, text, accent))
            .child(self.kpi_card("Ovladače".to_string(), drivers_count, muted, text, accent));

        let status_text = div().text_size(px(12.0)).text_color(muted).child("Stav systému jen z reálných read-only dat. Žádné falešné úspěchy.");

        let health_section = if let Some(health) = self.health_report.as_ref() {
            div().flex().gap(px(12.0)).flex_wrap()
                .child(self.health_card("Celkový stav".to_string(), health.overall_health.clone(),
                    match health.overall_health.as_str() {
                        "Healthy" => success,
                        "Warning" => warning,
                        _ => error,
                    }))
                .child(self.health_card("Kritické".to_string(), health.critical_issues.len().to_string(), error))
                .child(self.health_card("Varování".to_string(), health.warnings.len().to_string(), warning))
                .child(self.health_card("Info".to_string(), health.info.len().to_string(), rgb(CYAN_400)))
        } else {
            div().text_size(px(12.0)).text_color(muted).child("Načítání health reportu...")
        };

        let perf_section = if let Some(perf) = self.perf_counters.as_ref() {
            div().flex().gap(px(12.0)).flex_wrap()
                .children(perf.iter().map(|p| self.perf_card(p.name.clone(), format!("{:.1} {}", p.value, p.unit), text, muted, border)).collect::<Vec<_>>())
        } else {
            div().text_size(px(12.0)).text_color(muted).child("Načítání výkonnostních čítačů...")
        };

        div().flex().flex_col().gap(px(12.0))
            .child(kpi_section)
            .child(status_text)
            .child(health_section)
            .child(perf_section)
    }

    fn filter_input(&self, id: &str, placeholder: String) -> impl IntoElement {
        let filter_id = id.to_string();
        div().px(px(12.0)).py(px(8.0)).rounded_md().bg(rgb(GRAPHITE_900)).border(px(1.0)).border_color(rgb(GRAPHITE_700))
            .text_color(rgb(TEXT_PRIMARY)).text_size(px(13.0))
            .id(filter_id)
            .child(div().text_color(rgb(TEXT_MUTED)).child(placeholder))
    }

    fn app_row(&self, idx: usize, app: &InstalledApp, selected: bool) -> impl IntoElement {
        let bg = if selected { rgb(GRAPHITE_800) } else { rgb(GRAPHITE_900) };
        let source_bg = match app.source {
            AppSource::Registry => rgb(GRAPHITE_700),
            AppSource::Winget => rgb(VIOLET_500),
            AppSource::Store => rgb(CYAN_400),
            AppSource::Unknown => rgb(TEXT_MUTED),
        };
        let source_label = match app.source {
            AppSource::Registry => "Registry",
            AppSource::Winget => "Winget",
            AppSource::Store => "Microsoft Store",
            AppSource::Unknown => "Neznámý",
        };
        let name = app.name.clone();
        let version = app.version.clone();
        let publisher = app.publisher.clone();
        let install_date = app.install_date.clone();

        div().px(px(12.0)).py(px(8.0)).bg(bg).cursor_pointer()
            .id(format!("app-row-{}", idx))
            .child(div().flex().gap(px(12.0))
                .child(div().flex_1().text_color(rgb(TEXT_PRIMARY)).text_size(px(12.0)).child(name))
                .child(div().w(px(100.0)).text_color(rgb(TEXT_SECONDARY)).text_size(px(12.0)).child(version))
                .child(div().w(px(150.0)).text_color(rgb(TEXT_SECONDARY)).text_size(px(12.0)).child(publisher))
                .child(div().w(px(100.0)).child(
                    div().px(px(6.0)).py(px(2.0)).rounded_sm().bg(source_bg).text_color(rgb(TEXT_PRIMARY)).text_size(px(10.0)).child(source_label)
                ))
                .child(div().w(px(120.0)).text_color(rgb(TEXT_SECONDARY)).text_size(px(12.0)).child(install_date))
            )
    }

    fn render_applications(&mut self, _window: &mut Window, cx: &mut Context<Self>) -> impl IntoElement {
        let surface = rgb(GRAPHITE_900); let border = rgb(GRAPHITE_700);
        let text = rgb(TEXT_PRIMARY); let muted = rgb(TEXT_SECONDARY); let accent = rgb(VIOLET_500);
        let app_filter = self.app_filter.clone();
        let selected_app = self.selected_app;

        div().flex().flex_col().gap(px(8.0))
            .child(div().flex().gap(px(8.0))
                .child(div().flex_1().child(self.filter_input("app-filter", "Filtrovat aplikace...".to_string())))
            )
            .child(match &self.applications {
                DataState::Loading => div().flex_1().flex().items_center().justify_center().text_color(muted).child("Načítání aplikací..."),
                DataState::Error(e) => div().flex_1().flex().items_center().justify_center().text_color(rgb(ERROR_COLOR)).child(format!("Chyba: {}", e)),
                DataState::Loaded(apps) => {
                    let apps_cloned: Vec<InstalledApp> = apps.clone();
                    let filtered: Vec<_> = apps_cloned.iter().enumerate()
                        .filter(|(_, app)| app_filter.is_empty() ||
                            app.name.to_lowercase().contains(&app_filter.to_lowercase()) ||
                            app.publisher.to_lowercase().contains(&app_filter.to_lowercase()))
                        .collect();

                    let filtered_cloned: Vec<_> = filtered.into_iter().map(|(i, a)| (i, a.clone())).collect();
                    let selected_app_local = selected_app;
                    div().flex_1().flex().flex_col().gap(px(4.0))
                        .child(div().text_size(px(12.0)).text_color(muted).child(format!("Zobrazeno {} z {} aplikací", filtered_cloned.len(), apps.len())))
                        .child(div().flex_1().child(
                            div().flex().flex_col().gap(px(2.0))
                                .children(filtered_cloned.iter().map(|(idx, app)| {
                                    let selected = selected_app_local == Some(*idx);
                                    let idx_copy = *idx;
                                    let name = app.name.clone();
                                    let version = app.version.clone();
                                    let publisher = app.publisher.clone();
                                    let install_date = app.install_date.clone();
                                    let source_bg = match app.source {
                                        AppSource::Registry => rgb(GRAPHITE_700),
                                        AppSource::Winget => rgb(VIOLET_500),
                                        AppSource::Store => rgb(CYAN_400),
                                        AppSource::Unknown => rgb(TEXT_MUTED),
                                    };
                                    let source_label = match app.source {
                                        AppSource::Registry => "Registry",
                                        AppSource::Winget => "Winget",
                                        AppSource::Store => "Microsoft Store",
                                        AppSource::Unknown => "Neznámý",
                                    };
                                    let bg = if selected { rgb(GRAPHITE_800) } else { rgb(GRAPHITE_900) };
                                    div().px(px(12.0)).py(px(8.0)).bg(bg).cursor_pointer()
                                        .id(format!("app-row-{}", idx_copy))
                                        .child(div().flex().gap(px(12.0))
                                            .child(div().flex_1().text_color(rgb(TEXT_PRIMARY)).text_size(px(12.0)).child(name))
                                            .child(div().w(px(100.0)).text_color(rgb(TEXT_SECONDARY)).text_size(px(12.0)).child(version))
                                            .child(div().w(px(150.0)).text_color(rgb(TEXT_SECONDARY)).text_size(px(12.0)).child(publisher))
                                            .child(div().w(px(100.0)).child(
                                                div().px(px(6.0)).py(px(2.0)).rounded_sm().bg(source_bg).text_color(rgb(TEXT_PRIMARY)).text_size(px(10.0)).child(source_label)
                                            ))
                                            .child(div().w(px(120.0)).text_color(rgb(TEXT_SECONDARY)).text_size(px(12.0)).child(install_date))
                                        )
                                        .on_click(cx.listener(move |this, _ev: &ClickEvent, _window, cx| {
                                            this.selected_app = Some(idx_copy);
                                            cx.notify();
                                        }))
                                }).collect::<Vec<_>>())
                        ))
                }
            })
    }

    fn render_drivers(&mut self, _window: &mut Window, cx: &mut Context<Self>) -> impl IntoElement {
        let text = rgb(TEXT_PRIMARY); let muted = rgb(TEXT_SECONDARY);
        let driver_filter = self.driver_filter.clone();

        div().flex().flex_col().gap(px(8.0))
            .child(div().flex().gap(px(8.0))
                .child(div().flex_1().child(self.filter_input("driver-filter", "Filtrovat ovladače...".to_string())))
            )
            .child(match (&self.drivers, &self.devices) {
                (DataState::Loading, _) | (_, DataState::Loading) => div().flex_1().flex().items_center().justify_center().text_color(muted).child("Načítání ovladačů a zařízení..."),
                (DataState::Error(e), _) | (_, DataState::Error(e)) => div().flex_1().flex().items_center().justify_center().text_color(rgb(ERROR_COLOR)).child(format!("Chyba: {}", e)),
                (DataState::Loaded(drivers), DataState::Loaded(devices)) => {
                    let filtered_drivers: Vec<_> = drivers.iter().enumerate()
                        .filter(|(_, d)| driver_filter.is_empty() ||
                            d.name.to_lowercase().contains(&driver_filter.to_lowercase()) ||
                            d.provider.to_lowercase().contains(&driver_filter.to_lowercase()))
                        .collect();

                    let filtered_drivers_cloned: Vec<_> = filtered_drivers.into_iter().map(|(i, d)| (i, d.clone())).collect();
                    let devices_cloned: Vec<_> = devices.iter().take(200).cloned().collect();
                    div().flex_1().flex().flex_col().gap(px(8.0))
                        .child(div().flex().gap(px(8.0))
                            .child(div().text_size(px(14.0)).font_weight(FontWeight::BOLD).text_color(text).child("Ovladače (driverquery)"))
                            .child(div().text_size(px(12.0)).text_color(muted).child(format!("{} z {} ovladačů", filtered_drivers_cloned.len(), drivers.len())))
                        )
                        .child(div().flex_1().child(
                            div().flex().flex_col().gap(px(2.0))
                                .child(self.driver_header())
                                .children(filtered_drivers_cloned.iter().map(|(_, d)| self.driver_row(d)).collect::<Vec<_>>())
                        ))
                        .child(div().flex().gap(px(8.0))
                            .child(div().text_size(px(14.0)).font_weight(FontWeight::BOLD).text_color(text).child("Zařízení (PnP)"))
                            .child(div().text_size(px(12.0)).text_color(muted).child(format!("{} zařízení", devices.len())))
                        )
                        .child(div().flex_1().child(
                            div().flex().flex_col().gap(px(2.0))
                                .child(self.device_header())
                                .children(devices_cloned.iter().map(|d| self.device_row(d)).collect::<Vec<_>>())
                        ))
                }
            })
    }

    fn render_profiles(&mut self, _window: &mut Window, cx: &mut Context<Self>) -> impl IntoElement {
        let surface = rgb(GRAPHITE_900); let border = rgb(GRAPHITE_700);
        let text = rgb(TEXT_PRIMARY); let muted = rgb(TEXT_SECONDARY); let success = rgb(SUCCESS);

        let selected_profile = self.selected_profile;

        div().flex().flex_col().gap(px(12.0))
            .child(match &self.profiles {
                DataState::Loading => div().flex_1().flex().items_center().justify_center().text_color(muted).child("Načítání profilů..."),
                DataState::Error(e) => div().flex_1().flex().items_center().justify_center().text_color(rgb(ERROR_COLOR)).child(format!("Chyba: {}", e)),
                DataState::Loaded(profiles) => {
                    let profiles_cloned: Vec<SystemProfile> = profiles.clone();
                    let selected_profile_local = selected_profile;
                    let detail_profiles = profiles.clone();
                    div().flex_1().flex().flex_col().gap(px(8.0))
                        .child(div().text_size(px(14.0)).font_weight(FontWeight::BOLD).text_color(text).child("Systémové profily"))
                        .child(div().flex_1().child(
                            div().flex().flex_col().gap(px(2.0))
                                .child(self.profile_header())
                                .children(profiles_cloned.iter().enumerate().map(|(idx, p)| {
                                    let selected = selected_profile_local == Some(idx);
                                    let idx_copy = idx;
                                    let display_name = p.display_name.clone();
                                    let description = p.description.clone();
                                    let is_active = p.is_active;
                                    let settings_len = p.settings.len();
                                    let bg = if selected { rgb(GRAPHITE_800) } else { rgb(GRAPHITE_900) };
                                    div().px(px(12.0)).py(px(8.0)).bg(bg).cursor_pointer()
                                        .id(format!("profile-row-{}", idx_copy))
                                        .child(div().flex().gap(px(12.0))
                                            .child(div().flex_1().text_color(rgb(TEXT_PRIMARY)).text_size(px(12.0)).child(display_name))
                                            .child(div().flex_1().text_color(rgb(TEXT_SECONDARY)).text_size(px(12.0)).child(description))
                                            .child(div().w(px(100.0)).child(
                                                div().px(px(8.0)).py(px(4.0)).rounded_md()
                                                    .bg(if is_active { rgb(SUCCESS) } else { rgb(GRAPHITE_700) })
                                                    .text_color(rgb(TEXT_PRIMARY)).text_size(px(11.0))
                                                    .child(if is_active { "Aktivní" } else { "Neaktivní" })
                                            ))
                                            .child(div().w(px(100.0)).text_color(rgb(TEXT_SECONDARY)).text_size(px(12.0)).child(format!("{} nastavení", settings_len)))
                                        )
                                        .on_click(cx.listener(move |this, _ev: &ClickEvent, _window, cx| {
                                            this.selected_profile = Some(idx_copy);
                                            cx.notify();
                                        }))
                                }).collect::<Vec<_>>())
                        ))
                        .child(if let Some(idx) = selected_profile {
                            if let Some(p) = detail_profiles.get(idx) {
                                let display_name = p.display_name.clone();
                                let description = p.description.clone();
                                let settings = p.settings.clone();
                                div().p(px(12.0)).rounded_lg().bg(surface).border(px(1.0)).border_color(border)
                                    .child(div().text_size(px(14.0)).font_weight(FontWeight::BOLD).text_color(text).child(display_name))
                                    .child(div().text_size(px(12.0)).text_color(muted).mt(px(4.0)).child(description))
                                    .child(div().mt(px(8.0)).child(
                                        div().flex().flex_col().gap(px(4.0))
                                            .child(self.profile_setting_header())
                                            .children(settings.iter().map(|s| self.profile_setting_row(s)).collect::<Vec<_>>())
                                    ))
                            } else { div() }
                        } else { div() })
                }
            })
    }

    fn profile_row(&mut self, idx: usize, p: &SystemProfile, selected: bool) -> impl IntoElement {
        let bg = if selected { rgb(GRAPHITE_800) } else { rgb(GRAPHITE_900) };
        let display_name = p.display_name.clone();
        let description = p.description.clone();
        let is_active = p.is_active;
        let settings_len = p.settings.len();

        div().px(px(12.0)).py(px(8.0)).bg(bg).cursor_pointer()
            .id(format!("profile-row-{}", idx))
            .child(div().flex().gap(px(12.0))
                .child(div().flex_1().text_color(rgb(TEXT_PRIMARY)).text_size(px(12.0)).child(display_name))
                .child(div().flex_1().text_color(rgb(TEXT_SECONDARY)).text_size(px(12.0)).child(description))
                .child(div().w(px(100.0)).child(
                    div().px(px(8.0)).py(px(4.0)).rounded_md()
                        .bg(if is_active { rgb(SUCCESS) } else { rgb(GRAPHITE_700) })
                        .text_color(rgb(TEXT_PRIMARY)).text_size(px(11.0))
                        .child(if is_active { "Aktivní" } else { "Neaktivní" })
                ))
                .child(div().w(px(100.0)).text_color(rgb(TEXT_SECONDARY)).text_size(px(12.0)).child(format!("{} nastavení", settings_len)))
            )
    }

    fn render_system(&mut self, _window: &mut Window, _cx: &mut Context<Self>) -> impl IntoElement {
        let text = rgb(TEXT_PRIMARY); let muted = rgb(TEXT_SECONDARY); let error = rgb(ERROR_COLOR);
        let success = rgb(SUCCESS); let warning = rgb(WARNING);
        let surface = rgb(GRAPHITE_900); let border = rgb(GRAPHITE_700);

        div().flex().flex_col().gap(px(12.0))
            .child(div().text_size(px(14.0)).font_weight(FontWeight::BOLD).text_color(text).child("Systém - jen čtení, žádné změny"))
            .child(div().p(px(12.0)).rounded_lg().bg(surface).border(px(1.0)).border_color(border)
                .child(div().text_size(px(13.0)).text_color(text).child("⚠ Control Center neprovádí žádné změny registru, neukládá nastavení, nevypíná Defender/Firewall/Windows Update."))
                .child(div().text_size(px(13.0)).text_color(text).mt(px(4.0)).child("Všechny data jsou čtena z WMI, registru a systémových rozhraní pouze pro zobrazení."))
            )
            .child(match &self.power_plans {
                DataState::Loaded(plans) => {
                    let plans_cloned: Vec<PowerPlan> = plans.clone();
                    let surface_c = surface;
                    let success_c = success;
                    let text_c = text;
                    let muted_c = muted;
                    let border_c = border;
                    div().flex().gap(px(12.0)).flex_wrap()
                        .children(plans_cloned.iter().map(|p| {
                            let p_clone = p.clone();
                            let name = p_clone.name.clone();
                            let description = p_clone.description.clone();
                            let guid = p_clone.guid.clone();
                            div().p(px(12.0)).rounded_lg().bg(if p_clone.is_active { rgb(0x1E3A2E) } else { surface_c }).border(px(1.0)).border_color(if p_clone.is_active { success_c } else { border_c })
                                .child(div().text_size(px(14.0)).font_weight(FontWeight::BOLD).text_color(if p_clone.is_active { success_c } else { text_c }).child(name))
                                .child(div().text_size(px(12.0)).text_color(muted_c).mt(px(4.0)).child(description))
                                .child(div().text_size(px(11.0)).text_color(muted_c).mt(px(4.0)).child(format!("GUID: {}", guid)))
                        }).collect::<Vec<_>>())
                }
                _ => div().text_color(muted).child("Načítání napájecích plánů...")
            })
            .child(if let Some(gm) = self.game_mode.as_ref() {
                div().p(px(12.0)).rounded_lg().bg(surface).border(px(1.0)).border_color(border)
                    .child(div().text_size(px(14.0)).font_weight(FontWeight::BOLD).text_color(text).child("Herní režim"))
                    .child(div().text_size(px(12.0)).text_color(muted).mt(px(4.0)).child(if gm.enabled { "Povolen" } else { "Vypnut" }))
                    .child(div().text_size(px(12.0)).text_color(muted).mt(px(2.0)).child(format!("Pozadí procesy: {}", if gm.allows_background_processes { "Povoleno" } else { "Zakázáno" })))
                    .child(div().text_size(px(12.0)).text_color(muted).mt(px(2.0)).child(format!("Pamatuje hry: {}", if gm.remembers_games { "Ano" } else { "Ne" })))
            } else { div().text_color(muted).child("Načítání herního režimu...") })
    }

    fn render_diagnostics(&mut self, _window: &mut Window, cx: &mut Context<Self>) -> impl IntoElement {
        let surface = rgb(GRAPHITE_900); let border = rgb(GRAPHITE_700);
        let text = rgb(TEXT_PRIMARY); let muted = rgb(TEXT_SECONDARY); let accent = rgb(VIOLET_500);
        let success = rgb(SUCCESS); let warning = rgb(WARNING); let error = rgb(ERROR_COLOR);

        let top_bar = div().flex().gap(px(8.0))
            .child(div().flex_1().child(self.filter_input("log-filter", "Filtrovat logy...".to_string())))
            .child(div().px(px(14.0)).py(px(8.0)).rounded_md().bg(accent).text_color(rgb(TEXT_PRIMARY)).cursor_pointer()
                .id("export-json-btn")
                .child("Export JSON")
                .on_click(cx.listener(|_this, _ev: &ClickEvent, _window, cx| {
                    cx.spawn(async move |_, cx| {
                        let result = export_diagnostics_json().await;
                        if let Ok(json) = result {
                            let path = format!("C:\\Temp\\nova-diagnostics-{}.json", chrono::Local::now().format("%Y%m%d-%H%M%S"));
                            std::fs::create_dir_all("C:\\Temp").ok();
                            std::fs::write(&path, json).ok();
                        }
                    }).detach();
                }))
            );

        let health_summary = match &self.health_report {
            DataState::Loaded(health) => {
                let overall = health.overall_health.clone();
                let overall_for_match = overall.clone();
                let crit_count = health.critical_issues.len().to_string();
                let warn_count = health.warnings.len().to_string();
                let info_count = health.info.len().to_string();
                let success_c = success;
                let warning_c = warning;
                let error_c = error;
                let cyan_c = rgb(CYAN_400);
                div().flex().gap(px(12.0)).flex_wrap()
                    .child(self.health_card("Celkový stav".to_string(), overall,
                        match overall_for_match.as_str() {
                            "Healthy" => success_c,
                            "Warning" => warning_c,
                            _ => error_c,
                        }))
                    .child(self.health_card("Kritické".to_string(), crit_count, error_c))
                    .child(self.health_card("Varování".to_string(), warn_count, warning_c))
                    .child(self.health_card("Info".to_string(), info_count, cyan_c))
            }
            _ => div().text_color(muted).child("Načítání health reportu..."),
        };

        let health_details = {
            let health_opt = self.health_report.as_ref().cloned();
            let text_color = rgb(TEXT_PRIMARY);
            let muted_color = rgb(TEXT_SECONDARY);
            let error_color = rgb(ERROR_COLOR);
            let warning_color = rgb(WARNING);
            let cyan_color = rgb(CYAN_400);
            let critical_bg = rgb(0x3A1E1E);
            let critical_border = rgb(ERROR_COLOR);
            let warning_bg = rgb(0x3A321E);
            let warning_border = rgb(WARNING);
            let info_bg = rgb(GRAPHITE_900);
            let info_border = rgb(GRAPHITE_700);
            let critical_item_bg = rgb(0x2A1515);
            let warning_item_bg = rgb(0x2A2515);
            let info_item_bg = rgb(GRAPHITE_800);

            if let Some(health) = health_opt {
                let critical_issues: Vec<_> = health.critical_issues.clone();
                let warnings: Vec<_> = health.warnings.clone();
                let info: Vec<_> = health.info.clone();
                let has_critical = !critical_issues.is_empty();
                let has_warnings = !warnings.is_empty();
                let has_info = !info.is_empty();

                let critical_children: Vec<_> = critical_issues.iter().map(|i| {
                    let title = i.title.clone();
                    let desc = i.description.clone();
                    let rec = i.recommendation.clone();
                    div().p(px(8.0)).rounded_md().bg(critical_item_bg)
                        .child(div().text_size(px(12.0)).font_weight(FontWeight::BOLD).text_color(text_color).child(title))
                        .child(div().text_size(px(11.0)).text_color(muted_color).child(desc))
                        .child(div().text_size(px(11.0)).text_color(cyan_color).mt(px(2.0)).child(rec))
                }).collect();

                let warning_children: Vec<_> = warnings.iter().map(|i| {
                    let title = i.title.clone();
                    let desc = i.description.clone();
                    let rec = i.recommendation.clone();
                    div().p(px(8.0)).rounded_md().bg(warning_item_bg)
                        .child(div().text_size(px(12.0)).font_weight(FontWeight::BOLD).text_color(text_color).child(title))
                        .child(div().text_size(px(11.0)).text_color(muted_color).child(desc))
                        .child(div().text_size(px(11.0)).text_color(cyan_color).mt(px(2.0)).child(rec))
                }).collect();

                let info_children: Vec<_> = info.iter().map(|i| {
                    let title = i.title.clone();
                    let desc = i.description.clone();
                    div().p(px(8.0)).rounded_md().bg(info_item_bg)
                        .child(div().text_size(px(12.0)).font_weight(FontWeight::BOLD).text_color(text_color).child(title))
                        .child(div().text_size(px(11.0)).text_color(muted_color).child(desc))
                }).collect();

                div().flex().flex_col().gap(px(8.0))
                    .child(if has_critical {
                        div().p(px(12.0)).rounded_lg().bg(critical_bg).border(px(1.0)).border_color(critical_border)
                            .child(div().text_size(px(13.0)).font_weight(FontWeight::BOLD).text_color(error_color).child("Kritické problémy"))
                            .child(div().mt(px(8.0)).flex().flex_col().gap(px(4.0))
                                .children(critical_children))
                    } else { div() })
                    .child(if has_warnings {
                        div().p(px(12.0)).rounded_lg().bg(warning_bg).border(px(1.0)).border_color(warning_border)
                            .child(div().text_size(px(13.0)).font_weight(FontWeight::BOLD).text_color(warning_color).child("Varování"))
                            .child(div().mt(px(8.0)).flex().flex_col().gap(px(4.0))
                                .children(warning_children))
                    } else { div() })
                    .child(if has_info {
                        div().p(px(12.0)).rounded_lg().bg(info_bg).border(px(1.0)).border_color(info_border)
                            .child(div().text_size(px(13.0)).font_weight(FontWeight::BOLD).text_color(text_color).child("Informace"))
                            .child(div().mt(px(8.0)).flex().flex_col().gap(px(4.0))
                                .children(info_children))
                    } else { div() })
            } else {
                div()
            }
        };

        let system_logs_section = div().text_size(px(14.0)).font_weight(FontWeight::BOLD).text_color(text).child("Systémové logy (posledních 100)");
        let system_logs_content = match &self.system_logs {
            DataState::Loading => div().text_color(muted).child("Načítání systémových logů..."),
            DataState::Error(e) => div().text_color(error).child(format!("Chyba: {}", e)),
            DataState::Loaded(logs) => {
                let log_filter = self.log_filter.clone();
                let logs_cloned: Vec<EventLogEntry> = logs.clone();
                let filtered: Vec<EventLogEntry> = logs_cloned.iter().enumerate()
                    .filter(|(_, l)| log_filter.is_empty() ||
                        l.message.to_lowercase().contains(&log_filter.to_lowercase()) ||
                        l.source.to_lowercase().contains(&log_filter.to_lowercase()))
                    .take(50)
                    .map(|(_, l)| l.clone())
                    .collect();

                div().flex_1().child(
                    div().flex().flex_col().gap(px(2.0))
                        .child(self.log_header())
                        .children(filtered.iter().map(|l| self.log_row(l)).collect::<Vec<_>>())
                )
            }
        };

        let reliability_section = div().text_size(px(14.0)).font_weight(FontWeight::BOLD).text_color(text).mt(px(12.0)).child("Spolehlivost (Reliability Monitor)");
        let reliability_content = match &self.reliability {
            DataState::Loaded(records) => {
                let records_cloned: Vec<ReliabilityRecord> = records.clone();
                div().flex_1().child(
                    div().flex().flex_col().gap(px(2.0))
                        .child(self.reliability_header())
                        .children(records_cloned.iter().take(30).map(|r| self.reliability_row(r)).collect::<Vec<_>>())
                )
            }
            _ => div().text_color(muted).child("Načítání historie spolehlivosti..."),
        };

        div().flex().flex_col().gap(px(12.0))
            .child(top_bar)
            .child(health_summary)
            .child(health_details)
            .child(system_logs_section)
            .child(system_logs_content)
            .child(reliability_section)
            .child(reliability_content)
    }

    fn render_footer(&mut self, _window: &mut Window, cx: &mut Context<Self>) -> impl IntoElement {
        let surface = rgb(GRAPHITE_900); let border = rgb(GRAPHITE_700);
        let text = rgb(TEXT_PRIMARY); let muted = rgb(TEXT_SECONDARY); let accent = rgb(VIOLET_500);

        div().h(px(48.0)).px(px(20.0)).flex().items_center().justify_between().border_t(px(1.0)).border_color(border).bg(surface)
            .child(div().text_size(px(11.0)).text_color(muted).child(if self.show_debug{"[debug]"}else{""}))
            .child(div().id("refresh-btn")
            .px(px(14.0)).py(px(8.0)).rounded_md().bg(rgb(VIOLET_500)).text_size(px(12.0)).text_color(rgb(TEXT_PRIMARY)).cursor_pointer().child("Obnovit data")
                .on_click(cx.listener(|this, _ev: &ClickEvent, _window, cx| {
                    this.reload_all(cx);
                })))
    }
}

fn main() {
    application().run(|cx: &mut App| {
        let bounds = Bounds::centered(None, size(px(1280.0), px(800.0)), cx);
        cx.open_window(WindowOptions {
            window_bounds: Some(WindowBounds::Windowed(bounds)),
            titlebar: Some(TitlebarOptions { title: Some("NØVA Control Center".into()), appears_transparent: false, traffic_light_position: None }),
            ..Default::default()
        }, |_, cx| {
            let app = cx.new(|_| CCApp::new());
            let app_clone = app.clone();
            cx.spawn(async move |cx| {
                tokio::time::sleep(Duration::from_millis(100)).await;
                app_clone.update(cx, |this, cx| {
                    this.reload_all(cx);
                });
            }).detach();
            app
        }).detach_and_log_err(cx);
        cx.activate(true);
    });
}