//! Pipeline planner — dry-run plánování image processing pipeline podle §11 a §12.
//! Žádné DISM/mount/úpravy, jen plánování a blokace podle předpokladů.

use crate::tweaks::TweakCategory;
use serde::{Deserialize, Serialize};
use std::collections::HashMap;

#[derive(Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Debug)]
pub enum PipelineStepId {
    Debloat,
    UnattendOOBE,
    OfflineWindowsConfig,
    Branding,
    CompatibilityTweaks,
    EditionReduction,
}

#[derive(Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Debug)]
pub enum StepStatus {
    Planned,
    Blocked,
    Warning,
    Skipped,
    Implemented,
    NotImplemented,
}

#[derive(Clone, Copy, PartialEq, Eq, Serialize, Deserialize, Debug)]
pub enum StepRisk {
    None,
    Low,
    Medium,
    High,
    Critical,
}

#[derive(Clone, Serialize, Deserialize, Debug)]
pub struct PipelineStep {
    pub id: PipelineStepId,
    pub name: String,
    pub description: String,
    pub prerequisites: Vec<String>,
    pub status: StepStatus,
    pub risk: StepRisk,
    pub implemented: bool,
    pub what_it_does: String,
    pub blocked_reason: Option<String>,
    pub warning_reason: Option<String>,
}

impl PipelineStep {
    fn new(id: PipelineStepId) -> Self {
        match id {
            PipelineStepId::Debloat => Self {
                id,
                name: "Debloat (AppX Removal)".to_string(),
                description: "Odstranění nepotřebných AppX balíčků z install.wim".to_string(),
                prerequisites: vec![
                    "Platné Windows ISO".to_string(),
                    "Ověřený SHA-256 hash".to_string(),
                    "Přístup k install.wim (index Pro)".to_string(),
                ],
                status: StepStatus::Planned,
                risk: StepRisk::Medium,
                implemented: false,
                what_it_does: "Projde instalovaný index v install.wim, odstraní určené AppX balíčky (Xbox, Cortana, OneDrive, atd.) via DISM Remove-ProvisionedAppxPackage offline. Vyžaduje mount WIM a DISM.".to_string(),
                blocked_reason: None,
                warning_reason: Some("Není implementováno — vyžaduje DISM mount a WIM servicing".to_string()),
            },
            PipelineStepId::UnattendOOBE => Self {
                id,
                name: "Unattend & OOBE (Autounattend.xml)".to_string(),
                description: "Vložení Autounattend.xml do ISO kořene pro unattended setup".to_string(),
                prerequisites: vec![
                    "Vygenerované Autounattend.xml (z tweak výběru)".to_string(),
                    "Platné Windows ISO".to_string(),
                ],
                status: StepStatus::Planned,
                risk: StepRisk::Low,
                implemented: false,
                what_it_does: "Vloží vygenerovaný Autounattend.xml (telemetry setting, bez bypass OOBE, bez předvyplnění jazyka/regionu/klávesnice/timezone) do kořenového adresáře ISO přes ISO9660 úpravu souborů.".to_string(),
                blocked_reason: None,
                warning_reason: Some("Není implementováno — vyžaduje ISO9660 editor / mkisofs".to_string()),
            },
            PipelineStepId::OfflineWindowsConfig => Self {
                id,
                name: "Offline Windows Configuration / Privacy Baseline 1.0".to_string(),
                description: "Aplikace Privacy Baseline tweaků do offline hive (system + default user)".to_string(),
                prerequisites: vec![
                    "Platné Windows ISO".to_string(),
                    "Ověřený SHA-256 hash".to_string(),
                    "Přístup k install.wim (index Pro)".to_string(),
                    "Povolený tweak: Privacy Baseline 1.0".to_string(),
                ],
                status: StepStatus::Planned,
                risk: StepRisk::Medium,
                implemented: false,
                what_it_does: "Mountne install.wim, načte offline SYSTEM a DEFAULT hive, aplikuje registry změny: Disable Advertising ID, Tailored Experiences, Activity History, Feedback Notifications, Diagnostic Data (1), Start Recommendations, Search Integration. Uloží hive, commitne WIM.".to_string(),
                blocked_reason: None,
                warning_reason: Some("Není implementováno — vyžaduje DISM mount, registry offline edit, WIM commit".to_string()),
            },
            PipelineStepId::Branding => Self {
                id,
                name: "Branding (NØVA Visual Identity)".to_string(),
                description: "Aplikace NØVA barevného schématu na Setup/WinPE prostředky".to_string(),
                prerequisites: vec![
                    "Platné Windows ISO".to_string(),
                    "Přístup k boot.wim a install.wim".to_string(),
                    "Povolený tweak: NØVA Installation Branding".to_string(),
                ],
                status: StepStatus::Planned,
                risk: StepRisk::Low,
                implemented: false,
                what_it_does: "Upraví WinPE/Setup resources: background bitmapy, barevné schéma (Graphite Black #111116, Deep Cosmic Purple #21152F, Violet Accent #9257E8, Silver #C7C7D1), OEM loga, textové řetězce. Vyžaduje resource editor (ResHacker) a WIM mount.".to_string(),
                blocked_reason: None,
                warning_reason: Some("Není implementováno — vyžaduje resource editing a WIM mount".to_string()),
            },
            PipelineStepId::CompatibilityTweaks => Self {
                id,
                name: "Compatibility Tweaks (TPM/SecureBoot/CPU Bypass)".to_string(),
                description: "Volitelné obejití hardwarových požadavků — pouze při explicitním opt-in".to_string(),
                prerequisites: vec![
                    "Platné Windows ISO".to_string(),
                    "Povolený tweak: Compatibility Bypass (opt-in, default OFF)".to_string(),
                    "Přístup k install.wim (index Pro)".to_string(),
                ],
                status: StepStatus::Planned,
                risk: StepRisk::Critical,
                implemented: false,
                what_it_does: "Aplikuje registry tweaky pro bypass: AllowUpgradesWithUnsupportedTPMOrCPU=1, BypassTPMCheck=1, BypassSecureBootCheck=1 v offline hive. POZOR: cílový hardware je nepodporovaný Microsoftem — riziko nefunkčnosti aktualizací, servisování, anti-cheat, BitLocker.".to_string(),
                blocked_reason: None,
                warning_reason: Some("KRITICKÉ RIZIKO: Nepodporovaný hardware, možné problémy s aktualizacemi, anti-cheat, BitLocker. Pouze explicitní opt-in.".to_string()),
            },
            PipelineStepId::EditionReduction => Self {
                id,
                name: "Edition Reduction (Pro Only)".to_string(),
                description: "Odstranění všech edicí kromě Windows 11 Pro x64 z install.wim".to_string(),
                prerequisites: vec![
                    "Platné Windows ISO".to_string(),
                    "Ověřený SHA-256 hash".to_string(),
                    "Přístup k install.wim (všechny indexy)".to_string(),
                    "Povolený tweak: Edition Reduction (Pro only)".to_string(),
                ],
                status: StepStatus::Planned,
                risk: StepRisk::Medium,
                implemented: false,
                what_it_does: "Projde všechny indexy v install.wim, odstraní vše kromě Windows 11 Pro (index s ProductName 'Windows 11 Pro'). Zmenší velikost WIM. Vyžaduje DISM Delete-Image nebo ruční úpravu WIM XML metadata.".to_string(),
                blocked_reason: None,
                warning_reason: Some("Není implementováno — vyžaduje DISM Delete-Image / WIM metadata edit".to_string()),
            },
        }
    }
}

#[derive(Clone, Serialize, Deserialize, Debug)]
pub struct PipelinePlan {
    pub steps: Vec<PipelineStep>,
    pub blocked: bool,
    pub blocking_reasons: Vec<String>,
    pub warnings: Vec<String>,
    pub iso_valid: bool,
    pub hash_verified: bool,
    pub is_windows_media: bool,
}

impl PipelinePlan {
    pub fn generate(
        iso_valid: bool,
        is_windows_media: bool,
        hash_verification_status: Option<&str>,
        tweak_selection: &HashMap<TweakCategory, bool>,
    ) -> Self {
        let mut steps = Vec::new();
        let mut blocking_reasons = Vec::new();
        let mut warnings = Vec::new();

        // Check blocking conditions
        if !iso_valid {
            blocking_reasons.push(
                "Chybí platné zdrojové ISO (soubor neexistuje, není .iso, nebo má chybu)"
                    .to_string(),
            );
        }
        if !is_windows_media {
            blocking_reasons.push("Vybrané ISO nedetekováno jako Windows instalační médium (ISO9660 parser nenašel setup.exe / boot.wim / install.wim)".to_string());
        }
        if let Some(status) = hash_verification_status {
            if status == "NotVerified" || status == "OutdatedCatalog" {
                // NotVerified for local ISO is warning, not blocking per spec
                // But for downloaded ISO mismatch it's blocking
                warnings.push(format!(
                    "Hash ověření: {} — pro lokální ISO je to varování, ne blokace",
                    status
                ));
            }
        } else {
            warnings.push("SHA-256 nebyl porovnán s katalogem Microsoftu".to_string());
        }

        // Generate steps
        let all_steps = [
            PipelineStepId::Debloat,
            PipelineStepId::UnattendOOBE,
            PipelineStepId::OfflineWindowsConfig,
            PipelineStepId::Branding,
            PipelineStepId::CompatibilityTweaks,
            PipelineStepId::EditionReduction,
        ];

        for step_id in all_steps {
            let mut step = PipelineStep::new(step_id);

            // Check prerequisites and update status
            let mut step_blocked = false;
            let mut step_warnings = Vec::new();

            // Common prerequisites
            if !iso_valid || !is_windows_media {
                step_blocked = true;
                step.blocked_reason = Some("Chybí platné Windows ISO".to_string());
            }

            // Step-specific prerequisites
            match step_id {
                PipelineStepId::OfflineWindowsConfig => {
                    if !tweak_selection
                        .get(&TweakCategory::PrivacyBaseline)
                        .copied()
                        .unwrap_or(true)
                    {
                        step.status = StepStatus::Skipped;
                        step.blocked_reason =
                            Some("Tweak Privacy Baseline 1.0 není povolen".to_string());
                    }
                }
                PipelineStepId::Branding => {
                    if !tweak_selection
                        .get(&TweakCategory::Branding)
                        .copied()
                        .unwrap_or(true)
                    {
                        step.status = StepStatus::Skipped;
                        step.blocked_reason =
                            Some("Tweak NØVA Installation Branding není povolen".to_string());
                    }
                }
                PipelineStepId::CompatibilityTweaks => {
                    if !tweak_selection
                        .get(&TweakCategory::CompatibilityBypass)
                        .copied()
                        .unwrap_or(false)
                    {
                        step.status = StepStatus::Skipped;
                        step.blocked_reason = Some("Tweak Compatibility Bypass není povolen (default OFF, explicitní opt-in)".to_string());
                    }
                }
                PipelineStepId::EditionReduction => {
                    if !tweak_selection
                        .get(&TweakCategory::EditionReduction)
                        .copied()
                        .unwrap_or(true)
                    {
                        step.status = StepStatus::Skipped;
                        step.blocked_reason =
                            Some("Tweak Edition Reduction (Pro only) není povolen".to_string());
                    }
                }
                _ => {}
            }

            if step_blocked {
                step.status = StepStatus::Blocked;
            } else if step.status == StepStatus::Planned && !step.implemented {
                step.status = StepStatus::NotImplemented;
            }

            // Collect warnings
            if let Some(w) = &step.warning_reason {
                step_warnings.push(w.clone());
            }
            if let Some(b) = &step.blocked_reason {
                if step.status == StepStatus::Blocked {
                    blocking_reasons.push(format!("{}: {}", step.name, b));
                }
            }
            warnings.extend(step_warnings);

            steps.push(step);
        }

        let blocked = !blocking_reasons.is_empty();
        let hash_verified = hash_verification_status == Some("Verified");

        Self {
            steps,
            blocked,
            blocking_reasons,
            warnings,
            iso_valid,
            hash_verified,
            is_windows_media,
        }
    }

    pub fn to_log_string(&self) -> String {
        let mut out = String::new();
        out.push_str("=== NØVA OS Builder — Dry-Run Pipeline Plan ===\n");
        out.push_str(&format!(
            "Generated: {}\n",
            chrono::Local::now().format("%Y-%m-%d %H:%M:%S")
        ));
        out.push_str(&format!(
            "ISO Valid: {} | Windows Media: {} | Hash Verified: {}\n",
            self.iso_valid, self.is_windows_media, self.hash_verified
        ));
        out.push_str(&format!("BLOCKED: {}\n", self.blocked));
        out.push_str("\n");

        if self.blocked {
            out.push_str("🚫 BLOKACE:\n");
            for r in &self.blocking_reasons {
                out.push_str(&format!("  - {}\n", r));
            }
            out.push_str("\n");
        }

        if !self.warnings.is_empty() {
            out.push_str("⚠️ VAROVÁNÍ:\n");
            for w in &self.warnings {
                out.push_str(&format!("  - {}\n", w));
            }
            out.push_str("\n");
        }

        out.push_str("--- KROKY PIPELINE ---\n");
        for (i, step) in self.steps.iter().enumerate() {
            let status_icon = match step.status {
                StepStatus::Planned => "📋",
                StepStatus::Blocked => "🚫",
                StepStatus::Warning => "⚠️",
                StepStatus::Skipped => "⏭️",
                StepStatus::Implemented => "✅",
                StepStatus::NotImplemented => "📝",
            };
            let impl_icon = if step.implemented {
                " [IMPL]"
            } else {
                " [PLAN]"
            };
            out.push_str(&format!(
                "{}. {} {}{} — {}\n",
                i + 1,
                status_icon,
                step.name,
                impl_icon,
                step.description
            ));
            out.push_str(&format!(
                "     Prerequisites: {}\n",
                step.prerequisites.join("; ")
            ));
            out.push_str(&format!(
                "     Risk: {:?} | Status: {:?}\n",
                step.risk, step.status
            ));
            out.push_str(&format!("     What it does: {}\n", step.what_it_does));
            if let Some(b) = &step.blocked_reason {
                out.push_str(&format!("     Blocked reason: {}\n", b));
            }
            if let Some(w) = &step.warning_reason {
                out.push_str(&format!("     Warning: {}\n", w));
            }
            out.push_str("\n");
        }

        out.push_str("=== KONEC PLÁNU ===\n");
        out
    }
}
