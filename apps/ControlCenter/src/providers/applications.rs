use serde::{Deserialize, Serialize};
use std::process::Command;
use std::os::windows::process::CommandExt;
use winreg::enums::*;
use winreg::RegKey;

const CREATE_NO_WINDOW: u32 = 0x08000000;

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct InstalledApp {
    pub name: String,
    pub version: String,
    pub publisher: String,
    pub install_date: String,
    pub install_location: String,
    pub uninstall_string: String,
    pub source: AppSource,
}

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq, Eq)]
pub enum AppSource {
    Registry,
    Winget,
    Store,
    Unknown,
}

impl AppSource {
    fn label(&self) -> &str {
        match self {
            AppSource::Registry => "Registry",
            AppSource::Winget => "Winget",
            AppSource::Store => "Microsoft Store",
            AppSource::Unknown => "Neznámý",
        }
    }
}

pub async fn fetch_applications() -> Result<Vec<InstalledApp>, String> {
    let mut apps = Vec::new();

    // Registry Uninstall (HKLM) - 32-bit on 64-bit Windows
    let hklm = RegKey::predef(HKEY_LOCAL_MACHINE);
    if let Ok(software) = hklm.open_subkey(r"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall") {
        for subkey_name in software.enum_keys().filter_map(Result::ok) {
            if let Ok(subkey) = software.open_subkey(&subkey_name) {
                if let (Ok(name), Ok(display_version), Ok(publisher), Ok(install_date), Ok(install_location)) = (
                    subkey.get_value::<String, _>("DisplayName"),
                    subkey.get_value::<String, _>("DisplayVersion"),
                    subkey.get_value::<String, _>("Publisher"),
                    subkey.get_value::<String, _>("InstallDate"),
                    subkey.get_value::<String, _>("InstallLocation"),
                ) {
                    let uninstall_string = subkey.get_value::<String, _>("UninstallString").unwrap_or_default();
                    let source = AppSource::Registry;
                    apps.push(InstalledApp {
                        name, version: display_version, publisher, install_date, install_location, uninstall_string, source
                    });
                }
            }
        }
    }

    // 32-bit programs on 64-bit (HKLM\Software\WOW6432Node)
    if let Ok(software) = hklm.open_subkey(r"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall") {
        for subkey_name in software.enum_keys().filter_map(Result::ok) {
            if let Ok(subkey) = software.open_subkey(&subkey_name) {
                if let (Ok(name), Ok(display_version), Ok(publisher), Ok(install_date), Ok(install_location)) = (
                    subkey.get_value::<String, _>("DisplayName"),
                    subkey.get_value::<String, _>("DisplayVersion"),
                    subkey.get_value::<String, _>("Publisher"),
                    subkey.get_value::<String, _>("InstallDate"),
                    subkey.get_value::<String, _>("InstallLocation"),
                ) {
                    let uninstall_string = subkey.get_value::<String, _>("UninstallString").unwrap_or_default();
                    let source = AppSource::Registry;
                    apps.push(InstalledApp {
                        name, version: display_version, publisher, install_date, install_location, uninstall_string, source
                    });
                }
            }
        }
    }

    // HKCU User Uninstall
    let hkcu = RegKey::predef(HKEY_CURRENT_USER);
    if let Ok(software) = hkcu.open_subkey(r"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall") {
        for subkey_name in software.enum_keys().filter_map(Result::ok) {
            if let Ok(subkey) = software.open_subkey(&subkey_name) {
                if let (Ok(name), Ok(display_version), Ok(publisher), Ok(install_date), Ok(install_location)) = (
                    subkey.get_value::<String, _>("DisplayName"),
                    subkey.get_value::<String, _>("DisplayVersion"),
                    subkey.get_value::<String, _>("Publisher"),
                    subkey.get_value::<String, _>("InstallDate"),
                    subkey.get_value::<String, _>("InstallLocation"),
                ) {
                    let uninstall_string = subkey.get_value::<String, _>("UninstallString").unwrap_or_default();
                    let source = AppSource::Registry;
                    apps.push(InstalledApp {
                        name, version: display_version, publisher, install_date, install_location, uninstall_string, source
                    });
                }
            }
        }
    }

    // Winget list
    let output = Command::new("winget")
        .args(["list", "--output", "json"])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                let json: serde_json::Value = serde_json::from_str(&text).unwrap_or(serde_json::json!([]));
                if let Some(array) = json.as_array() {
                    for item in array {
                        if let (Some(name), Some(version), Some(_id)) = (
                            item.get("Name").and_then(|v| v.as_str()).map(String::from),
                            item.get("Version").and_then(|v| v.as_str()).map(String::from),
                            item.get("Id").and_then(|v| v.as_str()).map(String::from),
                        ) {
                            apps.push(InstalledApp {
                                name, version, publisher: String::from("Microsoft Store"),
                                install_date: String::from("Neznámé"), install_location: String::from("Neznámé"),
                                uninstall_string: String::from("Neznámé"),
                                source: AppSource::Winget
                            });
                        }
                    }
                }
            }
        }
    }

    Ok(apps)
}