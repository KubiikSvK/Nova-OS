//! DISM read-only inspection module — Windows image inspection via dism.exe
//! Get-WimInfo for ESD/WIM, read-only ISO mount via Mount-DiskImage

use serde::{Deserialize, Serialize};
#[cfg(windows)]
use std::os::windows::process::CommandExt;
use std::path::PathBuf;
use std::process::Command;

const CREATE_NO_WINDOW: u32 = 0x08000000;

#[derive(Clone, Debug, Serialize, Deserialize, Default)]
pub struct WimImageInfo {
    pub index: u32,
    pub name: String,
    pub description: String,
    pub size_bytes: u64,
    pub architecture: String,
    pub version: String,  // e.g., "10.0.26100.4349"
    pub build: String,    // e.g., "26100.4349"
    pub language: String, // e.g., "cs-CZ"
    pub edition: String,  // e.g., "Professional"
    pub is_pro: bool,
}

#[derive(Clone, Debug, Serialize, Deserialize, Default)]
pub struct WimInspectionResult {
    pub wim_path: String,
    pub image_count: u32,
    pub images: Vec<WimImageInfo>,
    pub error: Option<String>,
}

#[derive(Clone, Debug, Serialize, Deserialize, Default)]
pub struct IsoMountResult {
    pub drive_letter: Option<String>,
    pub error: Option<String>,
}

/// Run dism.exe /Get-WimInfo on an ESD or WIM file
pub fn get_wim_info(wim_path: &PathBuf) -> WimInspectionResult {
    let mut result = WimInspectionResult {
        wim_path: wim_path.display().to_string(),
        ..Default::default()
    };

    // First try: Get-WimInfo /WimFile:"path"
    let mut cmd = Command::new("dism.exe");
    cmd.args(["/Get-WimInfo", &format!("/WimFile:{}", wim_path.display())]);
    #[cfg(windows)]
    cmd.creation_flags(CREATE_NO_WINDOW);

    let output = cmd.output();

    let output = match output {
        Ok(o) => o,
        Err(e) => {
            result.error = Some(format!("Failed to execute dism.exe: {}", e));
            return result;
        }
    };

    if !output.status.success() {
        let stderr = String::from_utf8_lossy(&output.stderr);
        // Check if it's an elevation error
        if stderr.contains("740") || stderr.to_lowercase().contains("elevated") {
            result.error = Some(
                "Elevated permissions required to run DISM. Run as Administrator.".to_string(),
            );
        } else {
            result.error = Some(format!("dism.exe failed: {}", stderr));
        }
        return result;
    }

    let stdout = String::from_utf8_lossy(&output.stdout);
    parse_wim_info_output(&stdout, &mut result);
    result
}

/// Parse dism.exe /Get-WimInfo output
fn parse_wim_info_output(output: &str, result: &mut WimInspectionResult) {
    let mut current_image: Option<WimImageInfo> = None;
    let mut in_images_section = false;

    for line in output.lines() {
        let line = line.trim();

        // Look for "Index : 1" pattern
        if line.starts_with("Index :") {
            if let Some(img) = current_image.take() {
                result.images.push(img);
            }
            let idx_str = line.split(':').nth(1).unwrap_or("").trim();
            let index = idx_str.parse().unwrap_or(0);
            current_image = Some(WimImageInfo {
                index,
                ..Default::default()
            });
            in_images_section = true;
            continue;
        }

        if !in_images_section || current_image.is_none() {
            continue;
        }

        let img = current_image.as_mut().unwrap();

        if line.starts_with("Name :") {
            img.name = line.split(':').nth(1).unwrap_or("").trim().to_string();
            // Check if Professional edition
            img.is_pro = img.name.to_lowercase().contains("professional");
        } else if line.starts_with("Description :") {
            img.description = line.split(':').nth(1).unwrap_or("").trim().to_string();
            if !img.is_pro {
                img.is_pro = img.description.to_lowercase().contains("professional");
            }
        } else if line.starts_with("Size :") {
            let size_str = line.split(':').nth(1).unwrap_or("").trim();
            // Parse size like "4,553,561,846 bytes"
            let cleaned = size_str
                .replace(',', "")
                .replace("bytes", "")
                .trim()
                .to_string();
            img.size_bytes = cleaned.parse().unwrap_or(0);
        } else if line.starts_with("Architecture :") {
            img.architecture = line.split(':').nth(1).unwrap_or("").trim().to_string();
        } else if line.starts_with("Version :") {
            img.version = line.split(':').nth(1).unwrap_or("").trim().to_string();
            // Extract build from version (e.g., "10.0.26100.4349" -> "26100.4349")
            let parts: Vec<&str> = img.version.split('.').collect();
            if parts.len() >= 4 {
                img.build = format!("{}.{}", parts[2], parts[3]);
            }
        } else if line.starts_with("Language :") {
            img.language = line.split(':').nth(1).unwrap_or("").trim().to_string();
        } else if line.starts_with("Edition :") || line.starts_with("ProductName :") {
            img.edition = line.split(':').nth(1).unwrap_or("").trim().to_string();
        }
    }

    // Push the last image
    if let Some(img) = current_image.take() {
        result.images.push(img);
    }

    result.image_count = result.images.len() as u32;
}

/// Mount ISO read-only and return drive letter
pub fn mount_iso_readonly(iso_path: &PathBuf) -> IsoMountResult {
    let mut result = IsoMountResult::default();

    // Use PowerShell Mount-DiskImage -ImagePath -ReadOnly
    let ps_cmd = format!(
        r#"$iso = Mount-DiskImage -ImagePath "{}" -ReadOnly -PassThru; $vol = $iso | Get-Volume; $vol.DriveLetter"#,
        iso_path.display().to_string().replace('\\', "\\\\")
    );

    let mut cmd = Command::new("powershell.exe");
    cmd.args([
        "-NoProfile",
        "-NonInteractive",
        "-WindowStyle",
        "Hidden",
        "-Command",
        &ps_cmd,
    ]);
    #[cfg(windows)]
    cmd.creation_flags(CREATE_NO_WINDOW);

    let output = cmd.output();

    let output = match output {
        Ok(o) => o,
        Err(e) => {
            result.error = Some(format!("Failed to execute PowerShell: {}", e));
            return result;
        }
    };

    if !output.status.success() {
        let stderr = String::from_utf8_lossy(&output.stderr);
        // Check if it's an elevation error
        if stderr.to_lowercase().contains("access denied")
            || stderr.to_lowercase().contains("elevated")
            || stderr.to_lowercase().contains("administrator")
        {
            result.error = Some(
                "Elevated permissions required to mount ISO. Run as Administrator.".to_string(),
            );
        } else {
            result.error = Some(format!("Mount-DiskImage failed: {}", stderr));
        }
        return result;
    }

    let stdout = String::from_utf8_lossy(&output.stdout);
    let drive_letter = stdout.trim();

    if !drive_letter.is_empty()
        && drive_letter.len() == 1
        && drive_letter.chars().next().unwrap().is_ascii_alphabetic()
    {
        result.drive_letter = Some(drive_letter.to_string());
    } else {
        result.error = Some(format!(
            "Could not determine drive letter from output: '{}'",
            drive_letter
        ));
    }

    result
}

/// Dismount ISO by drive letter
pub fn dismount_iso(drive_letter: &str) -> Result<(), String> {
    let ps_cmd = format!(r#"Dismount-DiskImage -DriveLetter "{}""#, drive_letter);

    let mut cmd = Command::new("powershell.exe");
    cmd.args([
        "-NoProfile",
        "-NonInteractive",
        "-WindowStyle",
        "Hidden",
        "-Command",
        &ps_cmd,
    ]);
    #[cfg(windows)]
    cmd.creation_flags(CREATE_NO_WINDOW);

    let output = cmd
        .output()
        .map_err(|e| format!("Failed to execute PowerShell: {}", e))?;

    if !output.status.success() {
        let stderr = String::from_utf8_lossy(&output.stderr);
        if stderr.to_lowercase().contains("access denied")
            || stderr.to_lowercase().contains("elevated")
            || stderr.to_lowercase().contains("administrator")
        {
            return Err(
                "Elevated permissions required to dismount ISO. Run as Administrator.".to_string(),
            );
        }
        return Err(format!("Dismount-DiskImage failed: {}", stderr));
    }

    Ok(())
}

/// Inspect install.wim or install.esd inside a mounted ISO
pub fn inspect_iso_install_wim(iso_path: &PathBuf) -> WimInspectionResult {
    let mut result = WimInspectionResult::default();

    // Mount ISO read-only
    let mount_result = mount_iso_readonly(iso_path);

    let drive_letter = match mount_result.drive_letter {
        Some(d) => d,
        None => {
            result.error = mount_result
                .error
                .or(Some("Failed to mount ISO".to_string()));
            return result;
        }
    };

    // Try to find install.wim or install.esd
    let sources_dir = format!("{}:\\sources", drive_letter);
    let install_wim = PathBuf::from(&sources_dir).join("install.wim");
    let install_esd = PathBuf::from(&sources_dir).join("install.esd");

    let wim_path = if install_wim.exists() {
        install_wim
    } else if install_esd.exists() {
        install_esd
    } else {
        let _ = dismount_iso(&drive_letter);
        result.error = Some(format!(
            "Neither install.wim nor install.esd found in {}:\\sources",
            drive_letter
        ));
        return result;
    };

    // Run Get-WimInfo on the found file
    result = get_wim_info(&wim_path);

    // Always dismount ISO
    if let Err(e) = dismount_iso(&drive_letter) {
        if result.error.is_none() {
            result.error = Some(format!("Warning: Failed to dismount ISO: {}", e));
        }
    }

    result
}

/// Inspect ESD file directly (for downloaded ESD)
pub fn inspect_esd_file(esd_path: &PathBuf) -> WimInspectionResult {
    get_wim_info(esd_path)
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::path::PathBuf;

    #[test]
    #[ignore] // Requires actual files and DISM
    fn test_inspect_downloaded_esd() {
        let path = PathBuf::from(
            "C:/Users/jvane/Downloads/26100.4349.250607-1500.ge_release_svc_refresh_CLIENTCONSUMER_RET_x64FRE_cs-cz.esd",
        );
        if !path.exists() {
            println!("ESD file not found, skipping test");
            return;
        }
        let result = inspect_esd_file(&path);
        println!("ESD Inspection: {:?}", result);
        assert!(
            result.error.is_none(),
            "ESD inspection should not error: {:?}",
            result.error
        );
        assert!(result.image_count > 0, "Should have at least one image");

        // Find Professional index
        let pro_index = result.images.iter().find(|img| img.is_pro);
        assert!(pro_index.is_some(), "Should have Professional edition");
        println!("Professional index: {:?}", pro_index);
    }

    #[test]
    #[ignore] // Requires actual files and DISM
    fn test_inspect_local_iso() {
        let path =
            PathBuf::from("C:/Users/jvane/Downloads/Windows11_Client_x64_cs-cz_26300_9457.iso");
        if !path.exists() {
            println!("ISO file not found, skipping test");
            return;
        }
        let result = inspect_iso_install_wim(&path);
        println!("ISO Inspection: {:?}", result);
        assert!(
            result.error.is_none(),
            "ISO inspection should not error: {:?}",
            result.error
        );
        assert!(result.image_count > 0, "Should have at least one image");

        let pro_index = result.images.iter().find(|img| img.is_pro);
        assert!(pro_index.is_some(), "Should have Professional edition");
        println!("Professional index: {:?}", pro_index);
    }
}
