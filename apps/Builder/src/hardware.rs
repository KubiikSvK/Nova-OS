//! Hardware servisní logika — read-only dotazy přes PowerShell (CIM).
//! Vrací statická data o systému: CPU, RAM, disk, TPM, Secure Boot, UEFI.

use serde_json::Value;
#[cfg(windows)]
use std::os::windows::process::CommandExt;
use std::process::Command;

const CREATE_NO_WINDOW: u32 = 0x08000000;

#[derive(Clone, Default)]
pub struct HardwareInfo {
    pub cpu_name: String,
    pub cpu_arch: u32,
    pub cpu_cores: u32,
    pub ram_gb: f64,
    pub disk_free_gb: f64,
    pub tpm_present: bool,
    pub tpm_version: String,
    pub secure_boot: Option<bool>,
    pub firmware_uefi: Option<bool>,
    pub note: Option<String>,
}

impl HardwareInfo {
    /// Spustí read-only PowerShell dotazy a vrátí HW informace.
    pub fn gather() -> Self {
        let script = r#"
$ErrorActionPreference = 'SilentlyContinue'
$cpu = Get-CimInstance Win32_Processor | Select-Object -First 1 Name, Architecture, NumberOfCores
$cs  = Get-CimInstance Win32_ComputerSystem
$disk = Get-CimInstance Win32_LogicalDisk -Filter "DeviceID='C:'" | Select-Object -First 1 FreeSpace
$tpm = Get-Tpm
$secureBoot = $null
try { $secureBoot = Confirm-SecureBootUEFI } catch { $secureBoot = $null }
$fw = $null
try { $fw = (Get-ComputerInfo).BiosFirmwareType } catch { $fw = $null }
[ordered]@{
  cpu_name = $cpu.Name
  cpu_arch = $cpu.Architecture
  cpu_cores = $cpu.NumberOfCores
  ram_gb = [math]::Round($cs.TotalPhysicalMemory / 1GB, 2)
  disk_free_gb = [math]::Round($disk.FreeSpace / 1GB, 2)
  tpm_present = [bool]$tpm.TpmPresent
  tpm_version = ($tpm.TpmVersion -join '.')
  secure_boot = $secureBoot
  firmware = $fw
} | ConvertTo-Json -Compress
"#;
        let mut cmd = Command::new("powershell");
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
                let text = String::from_utf8_lossy(&o.stdout).trim().to_string();
                if text.is_empty() {
                    return Self {
                        note: Some("PowerShell nevrátil žádná data.".to_string()),
                        ..Default::default()
                    };
                }
                let v: Value = match serde_json::from_str(&text) {
                    Ok(v) => v,
                    Err(e) => {
                        return Self {
                            note: Some(format!("Nelze parsovat výstup: {}", e)),
                            ..Default::default()
                        };
                    }
                };
                Self {
                    cpu_name: v
                        .get("cpu_name")
                        .and_then(|x| x.as_str())
                        .unwrap_or("")
                        .to_string(),
                    cpu_arch: v.get("cpu_arch").and_then(|x| x.as_u64()).unwrap_or(0) as u32,
                    cpu_cores: v.get("cpu_cores").and_then(|x| x.as_u64()).unwrap_or(0) as u32,
                    ram_gb: v.get("ram_gb").and_then(|x| x.as_f64()).unwrap_or(0.0),
                    disk_free_gb: v
                        .get("disk_free_gb")
                        .and_then(|x| x.as_f64())
                        .unwrap_or(0.0),
                    tpm_present: v
                        .get("tpm_present")
                        .and_then(|x| x.as_bool())
                        .unwrap_or(false),
                    tpm_version: v
                        .get("tpm_version")
                        .and_then(|x| x.as_str())
                        .unwrap_or("")
                        .to_string(),
                    secure_boot: v.get("secure_boot").and_then(|x| x.as_bool()),
                    firmware_uefi: v
                        .get("firmware")
                        .and_then(|x| x.as_str())
                        .map(|s| s.eq_ignore_ascii_case("Uefi")),
                    note: None,
                }
            }
            Err(e) => Self {
                note: Some(format!("PowerShell se nepodařilo spustit: {}", e)),
                ..Default::default()
            },
        }
    }

    pub fn arch_label(&self) -> &'static str {
        match self.cpu_arch {
            9 => "x64 (AMD64)",
            12 => "ARM64",
            0 => "x86",
            _ => "nezjištěno",
        }
    }

    pub fn format_cpu(&self) -> String {
        if self.cpu_name.is_empty() {
            "—".to_string()
        } else {
            format!(
                "{} ({}, {} jader)",
                self.cpu_name,
                self.arch_label(),
                self.cpu_cores
            )
        }
    }

    pub fn format_ram(&self) -> String {
        if self.ram_gb == 0.0 {
            "—".to_string()
        } else {
            format!("{} GB", self.ram_gb)
        }
    }

    pub fn format_disk(&self) -> String {
        if self.disk_free_gb == 0.0 {
            "—".to_string()
        } else {
            format!("{} GB volno", self.disk_free_gb)
        }
    }

    pub fn format_tpm(&self) -> String {
        if self.tpm_present {
            format!("Přítomen (verze {})", self.tpm_version)
        } else {
            "Nenalezen".to_string()
        }
    }

    pub fn format_secure_boot(&self) -> String {
        match self.secure_boot {
            Some(true) => "Povoleno".to_string(),
            Some(false) => "Vypnuto".to_string(),
            None => "— nezjištěno —".to_string(),
        }
    }

    pub fn format_uefi(&self) -> String {
        match self.firmware_uefi {
            Some(true) => "UEFI".to_string(),
            Some(false) => "Legacy BIOS".to_string(),
            None => "— nezjištěno —".to_string(),
        }
    }

    pub fn cpu_ok(&self) -> bool {
        self.cpu_arch == 9 || self.cpu_arch == 12
    }
    pub fn ram_ok(&self) -> bool {
        self.ram_gb >= 4.0
    }
    pub fn disk_ok(&self) -> bool {
        self.disk_free_gb >= 64.0
    }
    pub fn tpm_ok(&self) -> bool {
        self.tpm_present
    }
    pub fn secure_boot_ok(&self) -> bool {
        self.secure_boot.unwrap_or(false)
    }
    pub fn uefi_ok(&self) -> bool {
        self.firmware_uefi.unwrap_or(false)
    }
}
