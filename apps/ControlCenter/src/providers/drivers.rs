// Drivers provider -- PNP/driverquery/PowerShell CIM (read-only)

use serde::{Deserialize, Serialize};
use std::process::Command;
use std::os::windows::process::CommandExt;

const CREATE_NO_WINDOW: u32 = 0x08000000;

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct DriverInfo {
    pub name: String,
    pub version: String,
    pub provider: String,
    pub date: String,
    pub class: String,
    pub hardware_id: String,
    pub inf_name: String,
    pub is_signed: bool,
    pub signer: String,
    pub rank: u32,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct DeviceInfo {
    pub name: String,
    pub device_id: String,
    pub hardware_ids: Vec<String>,
    pub compatible_ids: Vec<String>,
    pub class: String,
    pub class_guid: String,
    pub manufacturer: String,
    pub driver: Option<DriverInfo>,
    pub status: String,
    pub problem_code: u32,
}

pub async fn fetch_drivers() -> Result<Vec<DriverInfo>, String> {
    let mut drivers = Vec::new();

    // Method 1: driverquery /FO CSV /V
    let output = Command::new("driverquery")
        .args(["/FO", "CSV", "/V"])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                let lines: Vec<&str> = text.lines().collect();
                if lines.len() > 1 {
                    let headers: Vec<&str> = lines[0].split(',').map(|s| s.trim_matches('"')).collect();
                    for line in &lines[1..] {
                        let fields: Vec<&str> = line.split(',').map(|s| s.trim_matches('"')).collect();
                        if fields.len() >= 8 {
                            drivers.push(DriverInfo {
                                name: fields.get(0).unwrap_or(&"").to_string(),
                                version: fields.get(4).unwrap_or(&"").to_string(),
                                provider: fields.get(5).unwrap_or(&"").to_string(),
                                date: fields.get(6).unwrap_or(&"").to_string(),
                                class: fields.get(7).unwrap_or(&"").to_string(),
                                hardware_id: fields.get(8).unwrap_or(&"").to_string(),
                                inf_name: fields.get(9).unwrap_or(&"").to_string(),
                                is_signed: fields.get(10).map(|s| s.eq_ignore_ascii_case("true") || s.eq_ignore_ascii_case("yes")).unwrap_or(false),
                                signer: fields.get(11).unwrap_or(&"").to_string(),
                                rank: fields.get(12).and_then(|s| s.parse().ok()).unwrap_or(0),
                            });
                        }
                    }
                }
            }
        }
    }

    // Method 2: PowerShell Get-WmiObject Win32_PnPSignedDriver (for additional driver details)
    let ps_script = r#"
        Get-WmiObject Win32_PnPSignedDriver | Select-Object DeviceName, DriverVersion, DriverProvider, DriverDate, InfName, IsSigned, Signer, Rank | ConvertTo-Json -Depth 3
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", ps_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    let items = if json.is_array() { json.as_array().unwrap() } else { &vec![json] };
                    for item in items {
                        if let Some(name) = item.get("DeviceName").and_then(|v| v.as_str()) {
                            // Check if we already have this driver
                            if !drivers.iter().any(|d| d.name == name) {
                                drivers.push(DriverInfo {
                                    name: name.to_string(),
                                    version: item.get("DriverVersion").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                    provider: item.get("DriverProvider").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                    date: item.get("DriverDate").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                    class: "".to_string(),
                                    hardware_id: "".to_string(),
                                    inf_name: item.get("InfName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                    is_signed: item.get("IsSigned").and_then(|v| v.as_bool()).unwrap_or(false),
                                    signer: item.get("Signer").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                    rank: item.get("Rank").and_then(|v| v.as_u64()).unwrap_or(0) as u32,
                                });
                            }
                        }
                    }
                }
            }
        }
    }

    Ok(drivers)
}

pub async fn fetch_devices() -> Result<Vec<DeviceInfo>, String> {
    let mut devices = Vec::new();

    // PowerShell Get-PnpDevice for device tree
    let ps_script = r#"
        Get-PnpDevice -Status OK,Unknown,Error,Degraded | Select-Object FriendlyName, InstanceId, HardwareID, CompatibleID, Class, ClassGuid, Manufacturer, Status, Problem | ConvertTo-Json -Depth 4
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", ps_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    let items = if json.is_array() { json.as_array().unwrap() } else { &vec![json] };
                    for item in items {
                        if let Some(name) = item.get("FriendlyName").and_then(|v| v.as_str()) {
                            let hardware_ids = item.get("HardwareID")
                                .and_then(|v| v.as_array())
                                .map(|arr| arr.iter().filter_map(|v| v.as_str().map(String::from)).collect())
                                .unwrap_or_default();
                            let compatible_ids = item.get("CompatibleID")
                                .and_then(|v| v.as_array())
                                .map(|arr| arr.iter().filter_map(|v| v.as_str().map(String::from)).collect())
                                .unwrap_or_default();

                            devices.push(DeviceInfo {
                                name: name.to_string(),
                                device_id: item.get("InstanceId").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                hardware_ids,
                                compatible_ids,
                                class: item.get("Class").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                class_guid: item.get("ClassGuid").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                manufacturer: item.get("Manufacturer").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                driver: None,
                                status: item.get("Status").and_then(|v| v.as_str()).unwrap_or("Unknown").to_string(),
                                problem_code: item.get("Problem").and_then(|v| v.as_u64()).unwrap_or(0) as u32,
                            });
                        }
                    }
                }
            }
        }
    }

    // Also fetch driver details for each device using CIM
    let driver_map = fetch_drivers().await.unwrap_or_default();

    for device in &mut devices {
        // Try to match driver by inf_name or name
        if let Some(driver) = driver_map.iter().find(|d|
            !d.inf_name.is_empty() && device.device_id.contains(&d.inf_name) ||
            !d.name.is_empty() && device.name.contains(&d.name)
        ) {
            device.driver = Some(driver.clone());
        }
    }

    Ok(devices)
}

pub async fn fetch_driver_store() -> Result<Vec<DriverStoreEntry>, String> {
    let mut entries = Vec::new();

    // PowerShell Get-WindowsDriver -Online
    let ps_script = r#"
        Get-WindowsDriver -Online | Select-Object PublishedName, OriginalFileName, InBox, ClassName, ProviderName, Date, Version, Signer | ConvertTo-Json -Depth 3
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", ps_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    let items = if json.is_array() { json.as_array().unwrap() } else { &vec![json] };
                    for item in items {
                        entries.push(DriverStoreEntry {
                            published_name: item.get("PublishedName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            original_file_name: item.get("OriginalFileName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            in_box: item.get("InBox").and_then(|v| v.as_bool()).unwrap_or(false),
                            class_name: item.get("ClassName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            provider_name: item.get("ProviderName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            date: item.get("Date").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            version: item.get("Version").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            signer: item.get("Signer").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                        });
                    }
                }
            }
        }
    }

    Ok(entries)
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct DriverStoreEntry {
    pub published_name: String,
    pub original_file_name: String,
    pub in_box: bool,
    pub class_name: String,
    pub provider_name: String,
    pub date: String,
    pub version: String,
    pub signer: String,
}