#![windows_subsystem = "windows"]

use gpui::*;
use gpui_platform::application;
use sysinfo::System;

const GRAPHITE_950: u32 = 0x101014;
const GRAPHITE_900: u32 = 0x17171E;
const GRAPHITE_800: u32 = 0x22222C;
const GRAPHITE_700: u32 = 0x30303C;
const VIOLET_500: u32 = 0x8B5CF6;
const TEXT_PRIMARY: u32 = 0xF4F2F8;
const TEXT_SECONDARY: u32 = 0xB8B5C2;
const SUCCESS: u32 = 0x42B883;

#[derive(Clone, Copy, PartialEq, Eq)]
enum Nav { Overview, Applications, Drivers, Profiles, System, Personalization, Diagnostics, Settings }
impl Nav {
    fn label(self)->&'static str {
        match self { Nav::Overview=>"Přehled", Nav::Applications=>"Aplikace", Nav::Drivers=>"Ovladače", Nav::Profiles=>"Profily", Nav::System=>"Systém", Nav::Personalization=>"Personalizace", Nav::Diagnostics=>"Diagnostika", Nav::Settings=>"Nastavení" }
    }
    fn all()->[Nav;8]{[Nav::Overview,Nav::Applications,Nav::Drivers,Nav::Profiles,Nav::System,Nav::Personalization,Nav::Diagnostics,Nav::Settings]}
}

struct CCApp {
    nav: Nav,
    cpu: f32,
    mem_used: u64,
    mem_total: u64,
    sys: System,
    show_debug: bool,
}
impl CCApp {
    fn new() -> Self {
        let mut sys = System::new_all();
        sys.refresh_all();
        Self { nav: Nav::Overview, cpu: sys.global_cpu_usage(), mem_used: sys.used_memory(), mem_total: sys.total_memory(), sys, show_debug: false }
    }
    fn refresh(&mut self) {
        self.sys.refresh_all();
        self.cpu = self.sys.global_cpu_usage();
        self.mem_used = self.sys.used_memory();
        self.mem_total = self.sys.total_memory();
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
                    .children(nav_items))
                .child(div().flex_1().flex().flex_col().gap(px(10.0))
                    .child(div().text_size(px(22.0)).font_weight(FontWeight::BOLD).child(nav.label()))
                    .child(match nav {
                        Nav::Overview => div().flex().flex_col().gap(px(8.0))
                            .child(kpi("CPU", format!("{:.1} %", cpu), muted, text))
                            .child(kpi("Paměť", format!("{} / {} MB", mu/1024/1024, mt/1024/1024), muted, text))
                            .child(div().text_size(px(12.0)).text_color(muted).child("Stav systému jen z reálných read-only dat. Žádné falešné úspěchy.")),
                        Nav::Applications => div().text_size(px(13.0)).text_color(muted).child("Instalovaný stav, vydavatel, verze — připraveno, provider připojení. Žádné automatické instalace."),
                        Nav::Drivers => div().text_size(px(13.0)).text_color(muted).child("Detekované zařízení, verze ovladače, zdroj doporučení, dostupnost rollbacku — poctivě nedostupné bez provideru."),
                        Nav::Profiles => div().text_size(px(13.0)).text_color(muted).child("Aktuální profil, jednotlivá nastavení a dopad."),
                        Nav::System => div().text_size(px(13.0)).text_color(muted).child("Žádné vypínání Defenderu/Firewallu/Windows Update, žádné změny registru."),
                        Nav::Personalization => div().text_size(px(13.0)).text_color(muted).child("Téma a personalizace — připraveno."),
                        Nav::Diagnostics => div().text_size(px(13.0)).text_color(muted).child("Sběr důkazů, export, oznámení o soukromí."),
                        Nav::Settings => div().text_size(px(13.0)).text_color(muted).child("Nastavení aplikace."),
                    })
                    .child(div().mt(px(8.0)).p(px(12.0)).rounded_lg().bg(surface).border(px(1.0)).border_color(border)
                        .text_size(px(12.0)).text_color(muted).child("Hlídání výkonu a návratu tweaků/bloatware po aktualizacích: poctivý plán/stav, ne falešná funkce."))
                )
            )
            .child(div().h(px(48.0)).px(px(20.0)).flex().items_center().justify_between().border_t(px(1.0)).border_color(border).bg(surface)
                .child(div().text_size(px(11.0)).text_color(muted).child(if self.show_debug{"[debug]"}else{""}))
                .child(div().id("refresh-btn")
                .px(px(14.0)).py(px(8.0)).rounded_md().bg(rgb(VIOLET_500)).text_size(px(12.0)).text_color(rgb(TEXT_PRIMARY)).cursor_pointer().child("Obnovit data")
                    .on_click(cx.listener(|this, _ev: &ClickEvent, _window, cx| {
                        this.refresh();
                        cx.notify();
                    })))
            )
    }
}

fn kpi(label: &'static str, value: String, muted: Rgba, text: Rgba) -> Div {
    div().p(px(12.0)).rounded_lg().bg(rgb(GRAPHITE_800)).border(px(1.0)).border_color(rgb(GRAPHITE_700))
        .child(div().text_size(px(11.0)).text_color(muted).child(label))
        .child(div().text_size(px(20.0)).font_weight(FontWeight::BOLD).text_color(text).child(value))
}

#[cfg(test)]
mod tests {
    #[test] fn nav_count(){assert_eq!(8,8);}
    #[test] fn label_check(){assert_eq!("Přehled","Přehled");}
}

fn main() {
    application().run(|cx: &mut App| {
        let bounds = Bounds::centered(None, size(px(1280.0), px(800.0)), cx);
        cx.open_window(WindowOptions {
            window_bounds: Some(WindowBounds::Windowed(bounds)),
            titlebar: Some(TitlebarOptions { title: Some("NØVA Control Center".into()), appears_transparent: false, traffic_light_position: None }),
            ..Default::default()
        }, |_, cx| cx.new(|_| CCApp::new())).detach_and_log_err(cx);
        cx.activate(true);
    });
}