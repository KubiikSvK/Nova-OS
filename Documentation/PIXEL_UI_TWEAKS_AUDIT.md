# PIXEL_UI_TWEAKS_AUDIT — NØVA OS (work)

Verze: 2027-01-02 (Pixel). Cílený audit, bez změny funkční logiky.
Repo: C:\Users\jvane\Projekty\NOVA-OS, větev `work`. main = a4f19013fc05c21aec0e9d4e07cd2dcd0faecc6b (nedotčený).

## 1. UI audit — Builder / Welcome / Control Center

### 1.1 Builder (Rust + GPUI)
- Okno 1400x900 pevne: apps/Builder/src/main.rs `size(px(1400.0), px(900.0))`. Na mensich displejich obsah pretika; chybi responzivni scroll/layout. P1. Vizualne overit na 1366x768.
- TPM bypass popup trigger bez vykresleni: apps/Builder/src/main.rs r. 2424 `self.tpm_bypass_popup = true;` po HW checku pri !tpm_ok. Pole tpm_bypass_popup: bool (r. 305, 3047 default false). Neni v render_* zadny overlay. Znamy nalezn potvrzen. P0. Oprava: pridat overlay/dialog v render cyklu pri tpm_bypass_popup, cesky text pro laika + potvrzeni opt-in.
- Barvy vs. 07_BRAND_DESIGN: kod pouziva COLOR_GLASS_VIOLET, COLOR_BG_ELEVATED, COLOR_BORDER_ACCENT, COLOR_TEXT_MUTED. Brand tokeny: nova.violet.500 #8B5CF6, nova.graphite.900 #17171E, nova.text.primary #F4F2F8, nova.status.*. Mapovani konzistentni dle nazvu, ale kontrast (WCAG 2.2 AA 4.5:1) a tokenizace v kodu neovereny (Kuba vizualne). P1.
- Exo 2: design system uvadi Exo 2 brand/UI direction; v kodu neni explicitni overeni fontu (fallback system). Vizualne overit Kuba.
- Stavy tlacitek: toggle tweak karty maji hover a accent border; chybi focus ring / disabled / loading u primarnich akci (DISM mount read-only s UAC). P2.
- Chybove/loading stavy: HW check async (hw_loading, hw_receiver), SHA inspekce async (sha_receiver). Loading stavy existuji, ale overit ze se v UI zobrazuji. P1.
- Ceske texty pro laika: vetsina textu cesky a srozumitelna; technicke termíny (DISM, WIM, ESD, mount) zustavaji — prijatelne dle spec. P2.

### 1.2 Welcome (C# WinUI 3)
- apps/Welcome — 8 kroku OOBE (commit 85a0de3d). NovaDesign.xaml obsahuje design zdroje. Vizualni retest Kuba nutny (kontrast, 1400x900, Exo 2).
- Zadne necommitnute zmeny v Welcome.

### 1.3 Control Center (Rust + GPUI)
- apps/ControlCenter ma necommitnute zmeny: Cargo.toml (M) a src/main_new.rs (??). Tyto zmeny NEJSOU soucasti tohoto ukolu — ponechany (viz sekce 5).
- Funkcni stav: kostra (UI skeleton), dle git logu jen zakladni.

## 2. Audit tweaky / debloat / telemetrie

Zdroje: apps/Builder/src/tweaks.rs, plus DEBLOAT_*, PROTECTED_SECURITY_FEATURES, BYPASS_LABCONFIG_KEYS tamtez.

### 2.1 Kategorie tweaku (TweakCategory)
- PrivacyBaseline, TelemetrySetup, Branding, EditionReduction, CompatibilityBypass. Vsechny is_implemented() == false (r. 61). Tedy zadny tweak neni skutecne aplikovan — pouze katalog + Unattend nahled. P0 (dokumentace stavu).
- CompatibilityBypass default OFF (opt-in) — spravne, v souladu se spec.

### 2.2 Debloat seznamy
- DEBLOAT_SAFE_APPS (15 polozek): BingNews, BingWeather, BingSearch, Solitaire, Clipchamp, GetHelp, FeedbackHub, Getstarted, Maps, OfficeHub, People, SkypeApp, Todos, PowerAutomateDesktop, QuickAssist. Vsechny uzivatelske/optional aplikace — bezpecne.
- DEBLOAT_OPTIONAL_APPS: XboxApp, YourPhone, Teams, OneDrive, Copilot. OneDrive a Teams jsou casto potrebne — musi byt opt-in s popisem rizika. P1.
- DEBLOAT_NEVER_REMOVE: Store, Winget, VCLibs, UI.Xaml, Terminal, Notepad, Paint, Photos, Calculator, WebView2Runtime, Security. Spravny seznam chranenych.

### 2.3 Rizikove polozky / nebezpeci
- PROTECTED_SECURITY_FEATURES obsahuje Windows Defender, Firewall, Update, UAC, SmartScreen, WinSxS — chranene, nesmi se odstranovat. Dobre.
- Windows Update neni v debloat (neni v safe listu) — overeno.
- Anticheaty: CompatibilityBypass disclaimer upozornuje na riziko anti-cheat. Dobre.
- Stabilita: EditionReduction odstranuje vsechny edice krom Pro x64 — nevratne, vyzaduje explicitni potvrzeni (UAC). OK.

### 2.4 Chybejici popisy pro laika
- RegistryPolicyProposal.note jsou kratke technicke ("Cloud content.", "Game DVR off."). Pro laika nedostatecne — chybi vysvetleni ucinku a rizika. P2.
- Debloat polozky nemaji popisy (jen nazev balicku). P2.

### 2.5 Builder ISO vs. Welcome rozdeleni
- Builder ISO: jen zakladni bezpecne tweaky (Privacy Baseline, Telemetry Setup, Branding, Edition Reduction, volitelny Compatibility Bypass). Spravne.
- Zbylé tweaky a volitelne aplikace resi Welcome po OOBE (uvedeno v UI). Spravne rozdeleni.

### 2.6 Duplicity
- Microsoft.BingSearch v SAFE a Microsoft.BingNews — ruzne balicky, zadna duplicita.
- DEBLOAT_OPTIONAL_APPS obsahuje Microsoft.OneDrive — neni v SAFE. OK.

## 3. Prioritizovany seznam oprav

- P0: TPM bypass popup trigger bez vykresleni overlay (Builder).
- P0: Dokumentace stavu — zadny tweak neni is_implemented()==true (pouze katalog + Unattend nahled).
- P1: Pevne okno 1400x900 pretikani na mensich displejich.
- P1: Barvy/typografie overeni kontrastu (WCAG 2.2 AA) a Exo 2 fallback.
- P1: OneDrive/Teams v OPTIONAL debloat — vyzaduje explicitni opt-in s popisem rizika.
- P1: Loading stavy HW check / SHA inspekce overit v UI.
- P2: Focus ring / disabled / loading stavy tlacitek.
- P2: RegistryPolicyProposal a debloat popisy pro laika.
- P2: Ceske texty — technicke termíny ponechat (dle spec).

## 4. README poctivy stav

V repo neexistuje root README.md (overeno Get-ChildItem -Recurse -Filter README.md -> pouze Documentation/README.md). Dokumentace root je Documentation/README.md (NOVA Ecosystem Blueprint). Proto nebyl root README upraven — zadny root README k uprave neexistuje.

Zjisteny stav (z kodu a git logu):
- Builder (Rust + GPUI): implementovan, servisni pipeline pres UAC, settings.json, log, debug toggle, HW check async, DISM read-only s UAC. Tweaky/debloat jsou katalog + Unattend nahled (is_implemented=false).
- Welcome (C# WinUI 3): 8 funkcni kroku OOBE (commit 85a0de3d).
- Control Center (Rust + GPUI): kostra (UI skeleton), necommitnute zmeny v working tree.

## 5. Cizi necommitnute zmeny
- apps/ControlCenter/Cargo.toml (M)
- apps/ControlCenter/src/main_new.rs (??)
Tyto zmeny nebyly dotceny ani commitovany.

## 6. Co ceka na Kubuv vizualni retest
- TPM bypass overlay (po oprave P0).
- Kontrast barev a Exo 2 na 1400x900 a 1366x768.
- Stavy tlacitek (hover/focus/disabled/loading).
- Welcome XAML layout.
