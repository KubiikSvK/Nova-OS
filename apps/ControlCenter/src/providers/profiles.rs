// Profiles provider - power plans, game mode, focus assist, etc. (read-only)

use serde::{Deserialize, Serialize};
use std::process::Command;
use std::os::windows::process::CommandExt;
use winreg::enums::*;
use winreg::RegKey;

const CREATE_NO_WINDOW: u32 = 0x08000000;

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct PowerPlan {
    pub guid: String,
    pub name: String,
    pub is_active: bool,
    pub description: String,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct SystemProfile {
    pub name: String,
    pub display_name: String,
    pub description: String,
    pub is_active: bool,
    pub settings: Vec<ProfileSetting>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct ProfileSetting {
    pub key: String,
    pub display_name: String,
    pub value: String,
    pub description: String,
    pub impact: String, // "High", "Medium", "Low"
}

#[derive(Debug, Clone, Serialize, Deserialize, Default)]
pub struct GameModeState {
    pub enabled: bool,
    pub allows_background_processes: bool,
    pub remembers_games: bool,
}

#[derive(Debug, Clone, Serialize, Deserialize, Default)]
pub struct FocusAssistState {
    pub mode: String, // "Off", "PriorityOnly", "AlarmsOnly"
    pub priority_apps: Vec<String>,
    pub automatic_rules: Vec<AutomaticRule>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct AutomaticRule {
    pub name: String,
    pub enabled: bool,
    pub condition: String,
}

pub async fn fetch_power_plans() -> Result<Vec<PowerPlan>, String> {
    let mut plans = Vec::new();

    let output = Command::new("powercfg")
        .args(["/L"])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                let lines: Vec<&str> = text.lines().collect();
                for line in lines {
                    let line = line.trim();
                    if line.contains("GUID") || line.contains("*") {
                        // Parse powercfg /L output
                        // Example: "Power Scheme GUID: 381b4222-f694-41f0-9685-ff5bb260df2e  (Balanced) *"
                        let parts: Vec<&str> = line.split_whitespace().collect();
                        if parts.len() >= 4 {
                            let guid = parts.get(3).unwrap_or(&"").trim_matches(|c: char| c == '(' || c == ')').to_string();
                            let is_active = line.contains("*");
                            let name_start = line.find('(').unwrap_or(0);
                            let name_end = line.find(')').unwrap_or(line.len());
                            let name = if name_start < name_end {
                                line[name_start+1..name_end].to_string()
                            } else {
                                "Unknown".to_string()
                            };

                            if !guid.is_empty() && guid.len() == 36 {
                                plans.push(PowerPlan {
                                    guid: guid.clone(),
                                    name: name.clone(),
                                    is_active,
                                    description: match name.as_str() {
                                        "Balanced" => "Automaticky vyvažuje výkon a spotřebu energie".to_string(),
                                        "High performance" => "Preferuje výkon před úsporou energie".to_string(),
                                        "Power saver" => "Preferuje úsporu energie před výkonem".to_string(),
                                        "Ultimate Performance" => "Maximální výkon, žádné úspory".to_string(),
                                        _ => "Vlastní nastavení".to_string(),
                                    },
                                });
                            }
                        }
                    }
                }
            }
        }
    }

    Ok(plans)
}

pub async fn fetch_game_mode() -> Result<GameModeState, String> {
    let ps_script = r#"
        $gm = Get-ItemProperty -Path "HKCU:\Software\Microsoft\GameBar" -Name "AutoGameModeEnabled", "AllowBackgroundProcesses", "RememberGames" -ErrorAction SilentlyContinue
        $result = @{
            Enabled = if ($gm.AutoGameModeEnabled -eq 1) { $true } else { $false }
            AllowsBackgroundProcesses = if ($gm.AllowBackgroundProcesses -eq 1) { $true } else { $false }
            RemembersGames = if ($gm.RememberGames -eq 1) { $true } else { $false }
        }
        $result | ConvertTo-Json
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", ps_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    return Ok(GameModeState {
                        enabled: json.get("Enabled").and_then(|v| v.as_bool()).unwrap_or(false),
                        allows_background_processes: json.get("AllowsBackgroundProcesses").and_then(|v| v.as_bool()).unwrap_or(true),
                        remembers_games: json.get("RemembersGames").and_then(|v| v.as_bool()).unwrap_or(true),
                    });
                }
            }
        }
    }

    Ok(GameModeState {
        enabled: false,
        allows_background_processes: true,
        remembers_games: true,
    })
}

pub async fn fetch_focus_assist() -> Result<FocusAssistState, String> {
    let ps_script = r#"
        $fa = Get-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\CloudContent" -ErrorAction SilentlyContinue
        $mode = Get-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings" -Name "NOC_GLOBAL_SETTING_TOASTS_ENABLED" -ErrorAction SilentlyContinue
        $result = @{
            Mode = "Off"
            PriorityApps = @()
            AutomaticRules = @()
        }
        $result | ConvertTo-Json
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", ps_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    return Ok(FocusAssistState {
                        mode: json.get("Mode").and_then(|v| v.as_str()).unwrap_or("Off").to_string(),
                        priority_apps: json.get("PriorityApps").and_then(|v| v.as_array())
                            .map(|arr| arr.iter().filter_map(|v| v.as_str().map(String::from)).collect())
                            .unwrap_or_default(),
                        automatic_rules: json.get("AutomaticRules").and_then(|v| v.as_array())
                            .map(|arr| arr.iter().filter_map(|v| {
                                v.as_object().map(|obj| AutomaticRule {
                                    name: obj.get("name").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                    enabled: obj.get("enabled").and_then(|v| v.as_bool()).unwrap_or(false),
                                    condition: obj.get("condition").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                })
                            }).collect())
                            .unwrap_or_default(),
                    });
                }
            }
        }
    }

    Ok(FocusAssistState {
        mode: "Off".to_string(),
        priority_apps: Vec::new(),
        automatic_rules: Vec::new(),
    })
}

pub async fn fetch_system_profiles() -> Result<Vec<SystemProfile>, String> {
    let mut profiles = Vec::new();

    // Power plans as profiles
    let power_plans = fetch_power_plans().await.unwrap_or_default();
    for plan in power_plans {
        profiles.push(SystemProfile {
            name: format!("power_{}", plan.guid),
            display_name: format!("Napájecí plán: {}", plan.name),
            description: plan.description,
            is_active: plan.is_active,
            settings: vec![
                ProfileSetting {
                    key: "guid".to_string(),
                    display_name: "GUID".to_string(),
                    value: plan.guid,
                    description: "Unikátní identifikátor napájecího plánu".to_string(),
                    impact: "High".to_string(),
                }
            ],
        });
    }

    // Game Mode
    let game_mode = fetch_game_mode().await.unwrap_or_default();
    profiles.push(SystemProfile {
        name: "game_mode".to_string(),
        display_name: "Herní režim".to_string(),
        description: "Optimalizace systému pro hry".to_string(),
        is_active: game_mode.enabled,
        settings: vec![
            ProfileSetting {
                key: "enabled".to_string(),
                display_name: "Povoleno".to_string(),
                value: game_mode.enabled.to_string(),
                description: "Automaticky detekuje hry a optimalizuje prostředky".to_string(),
                impact: "Medium".to_string(),
            },
            ProfileSetting {
                key: "background_processes".to_string(),
                display_name: "Povolit pozadí".to_string(),
                value: game_mode.allows_background_processes.to_string(),
                description: "Povolit pozadí procesy během hraní".to_string(),
                impact: "Low".to_string(),
            },
        ],
    });

    // Focus Assist
    let focus = fetch_focus_assist().await.unwrap_or_default();
    profiles.push(SystemProfile {
        name: "focus_assist".to_string(),
        display_name: "Asistence soustředění".to_string(),
        description: "Řízení upozornění pro minimalizaci rušení".to_string(),
        is_active: focus.mode != "Off",
        settings: vec![
            ProfileSetting {
                key: "mode".to_string(),
                display_name: "Režim".to_string(),
                value: focus.mode.clone(),
                description: "Off = všechny upozornění, PriorityOnly = jen prioritní, AlarmsOnly = jen alarmy".to_string(),
                impact: "Medium".to_string(),
            },
        ],
    });

    // Windows Update behavior
    let wu_script = r#"
        $wu = Get-ItemProperty -Path "HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU" -ErrorAction SilentlyContinue
        $result = @{
            NoAutoUpdate = if ($wu.NoAutoUpdate -eq 1) { $true } else { $false }
            AUOptions = $wu.AUOptions
        }
        $result | ConvertTo-Json
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", wu_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    let mut wu_no_auto = false;
    let mut wu_options = 0u32;
    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    wu_no_auto = json.get("NoAutoUpdate").and_then(|v| v.as_bool()).unwrap_or(false);
                    wu_options = json.get("AUOptions").and_then(|v| v.as_u64()).unwrap_or(0) as u32;
                }
            }
        }
    }

    let wu_mode = match wu_options {
        2 => "Notify before download",
        3 => "Auto download, notify install",
        4 => "Auto download, scheduled install",
        5 => "Allow local admin to choose",
        _ => "Not configured",
    };

    profiles.push(SystemProfile {
        name: "windows_update".to_string(),
        display_name: "Windows Update".to_string(),
        description: "Správa aktualizací systému".to_string(),
        is_active: !wu_no_auto,
        settings: vec![
            ProfileSetting {
                key: "auto_update".to_string(),
                display_name: "Automatické aktualizace".to_string(),
                value: if wu_no_auto { "Vypnuto (policy)" } else { "Zapnuto" }.to_string(),
                description: "Zda Windows automaticky stahuje a instaluje aktualizace".to_string(),
                impact: "High".to_string(),
            },
            ProfileSetting {
                key: "au_options".to_string(),
                display_name: "Režim aktualizací".to_string(),
                value: wu_mode.to_string(),
                description: "Jak jsou aktualizace stahovány a instalovány".to_string(),
                impact: "High".to_string(),
            },
        ],
    });

    Ok(profiles)
}