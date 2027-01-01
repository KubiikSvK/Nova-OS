//! Tweaks catalog — katalog základních offline tweaků podle dokumentace §4.
//! Privacy Baseline 1.0, telemetry setup, branding, edition reduction, compatibility bypass.

use serde::{Deserialize, Serialize};
use std::collections::HashMap;

#[derive(Clone, Copy, PartialEq, Eq, Hash, Serialize, Deserialize, Debug)]
pub enum TweakCategory {
    PrivacyBaseline,
    TelemetrySetup,
    Branding,
    EditionReduction,
    CompatibilityBypass,
}

impl TweakCategory {
    pub fn label(self) -> &'static str {
        match self {
            TweakCategory::PrivacyBaseline => "Privacy Baseline 1.0",
            TweakCategory::TelemetrySetup => "Telemetry Setup (Unattend)",
            TweakCategory::Branding => "NØVA Installation Branding",
            TweakCategory::EditionReduction => "Edition Reduction (Pro only)",
            TweakCategory::CompatibilityBypass => "Compatibility Bypass (TPM/SecureBoot/CPU)",
        }
    }
    pub fn description(self) -> &'static str {
        match self {
            TweakCategory::PrivacyBaseline => {
                "Zakázání Advertising ID, Tailored Experiences, Activity History, Feedback Notifications, Diagnostic Data, Start Recommendations, Search Integration v offline systémovém hive a default user hive."
            }
            TweakCategory::TelemetrySetup => {
                "Úzké telemetry-related setup setting v Autounattend.xml (Microsoft-Windows-Shell-Setup/Telemetry) — pouze podporované hodnoty, bez bypassu OOBE."
            }
            TweakCategory::Branding => {
                "Aplikace NØVA barevného schématu (Graphite Black, Deep Cosmic Purple, Violet Accent, Silver) na podporované Windows Setup/WinPE obrazovky přes OEM mechanizmy."
            }
            TweakCategory::EditionReduction => {
                "Odstranění všech edicí kromě Windows 11 Pro x64 z instalačního zdroje (WIM/ESD)."
            }
            TweakCategory::CompatibilityBypass => {
                "Volitelné obejití kontrol TPM 2.0, Secure Boot a CPU požadavků. POZOR: cílový hardware je nepodporovaný, servisování/aktualizace/anti-cheat mohou být ovlivněny. Default OFF, explicitní opt-in."
            }
        }
    }
    pub fn phase(self) -> &'static str {
        match self {
            TweakCategory::PrivacyBaseline => "offline (system hive + default user hive)",
            TweakCategory::TelemetrySetup => "offline (Autounattend.xml)",
            TweakCategory::Branding => "offline (WinPE/Setup resources)",
            TweakCategory::EditionReduction => "offline (WIM servicing)",
            TweakCategory::CompatibilityBypass => "offline (registry / boot config)",
        }
    }
    pub fn default_enabled(self) -> bool {
        match self {
            TweakCategory::CompatibilityBypass => false,
            _ => true,
        }
    }
    pub fn is_implemented(self) -> bool {
        false // zatím žádné tweaky nejsou implementovány
    }
    pub fn implementation_status(self) -> &'static str {
        if self.is_implemented() {
            "implemented"
        } else {
            "planned (not implemented)"
        }
    }
    pub fn all() -> &'static [TweakCategory] {
        &[
            TweakCategory::PrivacyBaseline,
            TweakCategory::TelemetrySetup,
            TweakCategory::Branding,
            TweakCategory::EditionReduction,
            TweakCategory::CompatibilityBypass,
        ]
    }
}

#[derive(Clone, Serialize, Deserialize, Debug)]
pub struct TweakSelection {
    pub enabled: HashMap<TweakCategory, bool>,
}

impl TweakSelection {
    pub fn default() -> Self {
        let mut map = HashMap::new();
        for cat in TweakCategory::all() {
            map.insert(*cat, cat.default_enabled());
        }
        Self { enabled: map }
    }

    pub fn is_enabled(&self, cat: TweakCategory) -> bool {
        self.enabled
            .get(&cat)
            .copied()
            .unwrap_or(cat.default_enabled())
    }

    pub fn set_enabled(&mut self, cat: TweakCategory, enabled: bool) {
        self.enabled.insert(cat, enabled);
    }

    pub fn enabled_list(&self) -> Vec<TweakCategory> {
        TweakCategory::all()
            .iter()
            .copied()
            .filter(|c| self.is_enabled(*c))
            .collect()
    }

    pub fn disabled_list(&self) -> Vec<TweakCategory> {
        TweakCategory::all()
            .iter()
            .copied()
            .filter(|c| !self.is_enabled(*c))
            .collect()
    }
}

/// Unattend generator — vygeneruje Autounattend.xml s telemetry nastavením podle §4.2.
/// Neaplikuje do ISO, jen vrátí XML string pro náhled/manifest.
pub fn generate_autounattend_xml(tweaks: &TweakSelection) -> String {
    let mut xml = String::new();
    xml.push_str(r#"<?xml version="1.0" encoding="utf-8"?>
<unattend xmlns="urn:schemas-microsoft-com:unattend">
    <settings pass="offlineServicing">
        <component name="Microsoft-Windows-Shell-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS" xmlns:wcm="http://schemas.microsoft.com/WMIConfig/2002/State" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
"#);

    if tweaks.is_enabled(TweakCategory::TelemetrySetup) {
        xml.push_str(
            r#"            <Telemetry>1</Telemetry>
"#,
        );
    }

    xml.push_str(r#"        </component>
    </settings>
    <settings pass="specialize">
        <component name="Microsoft-Windows-Shell-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS" xmlns:wcm="http://schemas.microsoft.com/WMIConfig/2002/State" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
"#);

    // NO bypass of OOBE, no pre-filled language/region/keyboard/timezone per §4.2
    // Only the agreed telemetry-related setup setting

    xml.push_str(
        r#"        </component>
    </settings>
</unattend>"#,
    );

    xml
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn tweak_selection_defaults() {
        let sel = TweakSelection::default();
        assert!(sel.is_enabled(TweakCategory::PrivacyBaseline));
        assert!(sel.is_enabled(TweakCategory::TelemetrySetup));
        assert!(sel.is_enabled(TweakCategory::Branding));
        assert!(sel.is_enabled(TweakCategory::EditionReduction));
        assert!(!sel.is_enabled(TweakCategory::CompatibilityBypass));
    }

    #[test]
    fn tweak_selection_toggle() {
        let mut sel = TweakSelection::default();
        sel.set_enabled(TweakCategory::PrivacyBaseline, false);
        assert!(!sel.is_enabled(TweakCategory::PrivacyBaseline));
        sel.set_enabled(TweakCategory::CompatibilityBypass, true);
        assert!(sel.is_enabled(TweakCategory::CompatibilityBypass));
    }

    #[test]
    fn unattend_xml_contains_telemetry_when_enabled() {
        let mut sel = TweakSelection::default();
        sel.set_enabled(TweakCategory::TelemetrySetup, true);
        let xml = generate_autounattend_xml(&sel);
        assert!(xml.contains("<Telemetry>1</Telemetry>"));
        assert!(!xml.contains("<AutoLogon>"));
        assert!(!xml.contains("<InputLocale>"));
        assert!(!xml.contains("<UILanguage>"));
        assert!(!xml.contains("<UserLocale>"));
    }

    #[test]
    fn unattend_xml_no_telemetry_when_disabled() {
        let mut sel = TweakSelection::default();
        sel.set_enabled(TweakCategory::TelemetrySetup, false);
        let xml = generate_autounattend_xml(&sel);
        assert!(!xml.contains("<Telemetry>"));
    }
}
