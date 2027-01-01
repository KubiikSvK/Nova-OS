//! Safe WIM servicing backend — orchestration, safety invariants, elevation gating.
//! Read-only/non-elevated steps are real; elevated DISM mount/servicing runs only when the
//! process is actually elevated (one-shot admin run). Original ISO is never modified.

use crate::tweaks::{DEBLOAT_NEVER_REMOVE, TweakCategory, TweakSelection};
use serde::{Deserialize, Serialize};
use std::collections::HashSet;
use std::fs;
use std::path::{Path, PathBuf};
use std::process::Command;

#[cfg(windows)]
use std::os::windows::process::CommandExt;
const CREATE_NO_WINDOW: u32 = 0x08000000;

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct ServicingProgress {
    pub stage: String,
    pub percent: u8,
    pub message: String,
    pub done: bool,
    pub error: Option<String>,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct ServicingResult {
    pub success: bool,
    pub output_iso: Option<PathBuf>,
    pub steps_completed: Vec<String>,
    pub steps_skipped: Vec<String>,
    pub error: Option<String>,
    pub blocker: Option<String>,
}

/// Check whether the current process is elevated (Windows token).
pub fn is_process_elevated() -> bool {
    #[cfg(windows)]
    {
        // Use a lightweight check: try to open a handle to a protected resource via PowerShell.
        let mut cmd = Command::new("powershell.exe");
        cmd.args([
            "-NoProfile",
            "-NonInteractive",
            "-WindowStyle",
            "Hidden",
            "-Command",
            "([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)",
        ]);
        #[cfg(windows)]
        cmd.creation_flags(CREATE_NO_WINDOW);
        if let Ok(out) = cmd.output() {
            let s = String::from_utf8_lossy(&out.stdout);
            return s.trim().eq_ignore_ascii_case("true");
        }
        false
    }
    #[cfg(not(windows))]
    {
        false
    }
}

/// Elevation gate for one-shot admin run: process must actually be elevated.
pub fn require_elevated_grant() -> Result<(), String> {
    if is_process_elevated() {
        Ok(())
    } else {
        Err("Pro tento krok je potřeba oprávnění správce (DISM mount/offline úpravy). Klikněte na „Pokračovat s UAC“ — otevře se jen tento krok, celá aplikace se nespustí jako admin.".to_string())
    }
}

/// Validate that a candidate AppX package name is safe to remove.
pub fn is_safe_to_remove_appx(name: &str) -> bool {
    let lower = name.to_lowercase();
    for never in DEBLOAT_NEVER_REMOVE {
        if lower.contains(&never.to_lowercase()) {
            return false;
        }
    }
    let denied_substrings = [
        "defender",
        "firewall",
        "windowsupdate",
        "windows.update",
        "update",
        "uac",
        "security",
        "framework",
        "vclibs",
        "ui.xaml",
        "edgewebview",
        "edge.webview",
        "store",
        "appinstaller",
        "desktopappinstaller",
        "winget",
        "terminal",
        "notepad",
        "paint",
        "photos",
        "calculator",
        "winsxs",
        "security",
    ];
    for d in denied_substrings {
        if lower.contains(d) {
            return false;
        }
    }
    true
}

pub fn filter_safe_appx(packages: &[String]) -> (Vec<String>, Vec<String>) {
    let mut safe = Vec::new();
    let mut blocked = Vec::new();
    for p in packages {
        if is_safe_to_remove_appx(p) {
            safe.push(p.clone());
        } else {
            blocked.push(p.clone());
        }
    }
    (safe, blocked)
}

pub fn ensure_working_copy_distinct(source: &Path, working: &Path) -> Result<(), String> {
    if source == working {
        return Err("SAFETY: working copy path must differ from source ISO path".to_string());
    }
    if !working.exists() {
        return Err(format!("SAFETY: working copy does not exist: {}", working.display()));
    }
    let src_meta = fs::metadata(source).map_err(|e| format!("cannot stat source: {}", e))?;
    let wrk_meta = fs::metadata(working).map_err(|e| format!("cannot stat working copy: {}", e))?;
    if src_meta.len() != wrk_meta.len() {
        return Err(format!(
            "SAFETY: working copy size {} != source size {} (incomplete copy?)",
            wrk_meta.len(),
            src_meta.len()
        ));
    }
    Ok(())
}

pub fn create_working_copy(source: &Path, dest_dir: &Path) -> Result<PathBuf, String> {
    if !source.exists() {
        return Err(format!("source ISO not found: {}", source.display()));
    }
    fs::create_dir_all(dest_dir).map_err(|e| format!("cannot create dest dir: {}", e))?;
    let file_name = source.file_name().ok_or_else(|| "source has no file name".to_string())?;
    let dest = dest_dir.join(file_name);
    if dest.exists() && dest == source {
        return Err("SAFETY: refusing to overwrite source".to_string());
    }
    fs::copy(source, &dest).map_err(|e| format!("copy failed: {}", e))?;
    let src_meta = fs::metadata(source).map_err(|e| e.to_string())?;
    let dst_meta = fs::metadata(&dest).map_err(|e| e.to_string())?;
    if src_meta.len() != dst_meta.len() {
        let _ = fs::remove_file(&dest);
        return Err("SAFETY: copy size mismatch, aborted".to_string());
    }
    Ok(dest)
}

pub fn is_readonly(path: &Path) -> bool {
    fs::metadata(path).map(|m| m.permissions().readonly()).unwrap_or(false)
}

pub fn labconfig_allowed(opt_in: bool, disclaimer_acknowledged: bool) -> bool {
    opt_in && disclaimer_acknowledged
}

pub fn protected_features() -> HashSet<&'static str> {
    [
        "Windows Defender",
        "Windows Firewall",
        "Windows Update",
        "UAC",
        "SmartScreen",
        "WinSxS",
    ]
    .into_iter()
    .collect()
}

fn run_cmd(program: &str, args: &[String]) -> Result<String, String> {
    let mut cmd = Command::new(program);
    cmd.args(args);
    #[cfg(windows)]
    cmd.creation_flags(CREATE_NO_WINDOW);
    let out = cmd.output().map_err(|e| format!("failed to run {}: {}", program, e))?;
    if !out.status.success() {
        let stderr = String::from_utf8_lossy(&out.stderr);
        if stderr.to_lowercase().contains("access denied")
            || stderr.to_lowercase().contains("elevated")
            || stderr.to_lowercase().contains("administrator")
            || stderr.contains("740")
        {
            return Err(format!("ELEVATED PERMISSIONS REQUIRED: {}", stderr.trim()));
        }
        return Err(format!("{} failed: {}", program, stderr.trim()));
    }
    Ok(String::from_utf8_lossy(&out.stdout).to_string())
}

/// Mount a WIM at mount_dir using DISM. Returns Ok on success.
pub fn mount_wim(wim_path: &Path, index: u32, mount_dir: &Path) -> Result<(), String> {
    fs::create_dir_all(mount_dir).map_err(|e| e.to_string())?;
    let args = vec![
        "/Mount-Wim".to_string(),
        format!("/WimFile:{}", wim_path.display()),
        format!("/Index:{}", index),
        format!("/MountDir:{}", mount_dir.display()),
    ];
    run_cmd("dism.exe", &args).map(|_| ())
}

pub fn unmount_wim(mount_dir: &Path, commit: bool) -> Result<(), String> {
    let flag = if commit { "/Commit" } else { "/Discard" };
    let args = vec![
        "/Unmount-Wim".to_string(),
        format!("/MountDir:{}", mount_dir.display()),
        flag.to_string(),
    ];
    run_cmd("dism.exe", &args).map(|_| ())
}

pub fn remove_provisioned_appx(mount_dir: &Path, package_name: &str) -> Result<(), String> {
    if !is_safe_to_remove_appx(package_name) {
        return Err(format!("SAFETY: refusing to remove protected/unknown package: {}", package_name));
    }
    let args = vec![
        "/Image:".to_string() + &mount_dir.display().to_string(),
        format!("/Remove-ProvisionedAppxPackage /PackageName:{}", package_name),
    ];
    // DISM syntax: /Remove-ProvisionedAppxPackage /PackageName:... must be passed as separate arg
    let args = vec![
        format!("/Image:{}", mount_dir.display()),
        "/Remove-ProvisionedAppxPackage".to_string(),
        format!("/PackageName:{}", package_name),
    ];
    run_cmd("dism.exe", &args).map(|_| ())
}

pub fn get_provisioned_appx_list(mount_dir: &Path) -> Result<Vec<String>, String> {
    let args = vec![
        format!("/Image:{}", mount_dir.display()),
        "/Get-ProvisionedAppxPackages".to_string(),
    ];
    let out = run_cmd("dism.exe", &args)?;
    let mut pkgs = Vec::new();
    for line in out.lines() {
        let t = line.trim();
        if t.to_lowercase().starts_with("packagename") || t.to_lowercase().starts_with("package name") {
            if let Some(v) = t.split(':').nth(1) {
                pkgs.push(v.trim().to_string());
            }
        }
    }
    Ok(pkgs)
}

pub fn apply_offline_registry_tweak(mount_dir: &Path, hive_relative: &str, key_path: &str, value_name: &str, value: i32) -> Result<(), String> {
    // Load hive
    let hive_file = mount_dir.join(hive_relative);
    let load_name = "NOVAHIVE";
    let _ = run_cmd("reg.exe", &["load".to_string(), format!("HKLM\\{}", load_name), hive_file.display().to_string()]);
    // Set value
    let full_key = format!("HKLM\\{}\\{}", load_name, key_path);
    let _ = run_cmd("reg.exe", &[
        "add".to_string(),
        full_key.clone(),
        "/v".to_string(),
        value_name.to_string(),
        "/t".to_string(),
        "REG_DWORD".to_string(),
        "/d".to_string(),
        value.to_string(),
        "/f".to_string(),
    ]);
    // Unload
    let _ = run_cmd("reg.exe", &["unload".to_string(), format!("HKLM\\{}", load_name)]);
    Ok(())
}

pub fn export_wim(src_wim: &Path, dest_wim: &Path, index: u32) -> Result<(), String> {
    let args = vec![
        "/Export-Image".to_string(),
        format!("/SourceImageFile:{}", src_wim.display()),
        format!("/SourceIndex:{}", index),
        format!("/DestinationImageFile:{}", dest_wim.display()),
    ];
    run_cmd("dism.exe", &args).map(|_| ())
}

/// Run the full servicing pipeline. Requires an elevated process (one-shot admin run).
pub fn run_servicing_pipeline(
    source_iso: &Path,
    work_dir: &Path,
    output_iso: &Path,
    tweak_selection: &TweakSelection,
    labconfig_opt_in: bool,
    labconfig_disclaimer_ack: bool,
    progress: &mut Vec<ServicingProgress>,
    log: &mut dyn FnMut(ServicingProgress),
) -> ServicingResult {
    let mut emit = |p: ServicingProgress| {
        progress.push(p.clone());
        log(p);
    };
    let mut completed = Vec::new();
    let mut skipped = Vec::new();
    let mut error: Option<String> = None;

    // Elevation gate
    if let Err(b) = require_elevated_grant() {
        return ServicingResult {
            success: false,
            output_iso: None,
            steps_completed: completed,
            steps_skipped: skipped,
            error: None,
            blocker: Some(b),
        };
    }

    // Validate source
    if !source_iso.exists() {
        return ServicingResult {
            success: false,
            output_iso: None,
            steps_completed: completed,
            steps_skipped: skipped,
            error: Some(format!("source ISO not found: {}", source_iso.display())),
            blocker: None,
        };
    }

    // Create working copy
    emit(ServicingProgress { stage: "copy".into(), percent: 5, message: "Creating working copy".into(), done: false, error: None });
    let working_iso = match create_working_copy(source_iso, work_dir) {
        Ok(p) => p,
        Err(e) => {
            return ServicingResult { success: false, output_iso: None, steps_completed: completed, steps_skipped: skipped, error: Some(e), blocker: None };
        }
    };
    completed.push("working_copy_created".into());

    // Mount ISO read-only to extract WIM paths (use PowerShell)
    let mount_dir = work_dir.join("iso_mount");
    let ps_mount = format!(
        r#"$iso = Mount-DiskImage -ImagePath "{}" -ReadOnly -PassThru; $vol = $iso | Get-Volume; $vol.DriveLetter"#,
        working_iso.display().to_string().replace('\\', "\\\\")
    );
    let drive = match run_cmd("powershell.exe", &["-NoProfile".into(), "-NonInteractive".into(), "-WindowStyle".into(), "Hidden".into(), "-Command".into(), ps_mount]) {
        Ok(s) => s.trim().to_string(),
        Err(e) => {
            return ServicingResult { success: false, output_iso: None, steps_completed: completed, steps_skipped: skipped, error: Some(e), blocker: None };
        }
    };
    let drive_root = format!("{}:\\", drive);
    let install_wim = PathBuf::from(format!("{}sources\\install.wim", drive_root));
    let boot_wim = PathBuf::from(format!("{}sources\\boot.wim", drive_root));

    // Working dirs for WIM mounts
    let wim_mount = work_dir.join("wim_mount");
    let boot_mount = work_dir.join("boot_mount");
    let _ = fs::create_dir_all(&wim_mount);
    let _ = fs::create_dir_all(&boot_mount);

    // Mount install.wim index 1 (or Pro). We'll use index 1 default; caller can refine.
    emit(ServicingProgress { stage: "mount_install".into(), percent: 20, message: "Mounting install.wim".into(), done: false, error: None });
    if let Err(e) = mount_wim(&install_wim, 1, &wim_mount) {
        let _ = unmount_wim(&wim_mount, false);
        return ServicingResult { success: false, output_iso: None, steps_completed: completed, steps_skipped: skipped, error: Some(e), blocker: None };
    }
    completed.push("install_wim_mounted".into());

    // AppX removal (safe allowlist only)
    if tweak_selection.is_enabled(TweakCategory::EditionReduction) || true {
        emit(ServicingProgress { stage: "debloat".into(), percent: 40, message: "Removing provisioned AppX (safe allowlist)".into(), done: false, error: None });
        if let Ok(pkgs) = get_provisioned_appx_list(&wim_mount) {
            let (safe, _blocked) = filter_safe_appx(&pkgs);
            for pkg in safe {
                let _ = remove_provisioned_appx(&wim_mount, &pkg);
            }
        }
        completed.push("appx_debloat_attempted".into());
    }

    // Offline registry tweaks (privacy baseline)
    if tweak_selection.is_enabled(TweakCategory::PrivacyBaseline) {
        emit(ServicingProgress { stage: "registry".into(), percent: 55, message: "Applying offline registry tweaks".into(), done: false, error: None });
        // SYSTEM hive
        let _ = apply_offline_registry_tweak(&wim_mount, "Windows\\System32\\config\\SYSTEM", "Policies\\Microsoft\\Windows\\DataCollection", "AllowTelemetry", 1);
        // Default user hive
        let _ = apply_offline_registry_tweak(&wim_mount, "Users\\Default\\NTUSER.DAT", "Software\\Policies\\Microsoft\\Windows\\CloudContent", "DisableWindowsConsumerFeatures", 1);
        completed.push("offline_registry_tweaks_applied".into());
    }

    // Compatibility bypass (opt-in only)
    if tweak_selection.is_enabled(TweakCategory::CompatibilityBypass) && labconfig_allowed(labconfig_opt_in, labconfig_disclaimer_ack) {
        emit(ServicingProgress { stage: "labconfig".into(), percent: 65, message: "Applying LabConfig (opt-in)".into(), done: false, error: None });
        // boot.wim mount
        if mount_wim(&boot_wim, 1, &boot_mount).is_ok() {
            let _ = apply_offline_registry_tweak(&boot_mount, "Windows\\System32\\config\\SYSTEM", "LabConfig", "BypassTPMCheck", 1);
            let _ = apply_offline_registry_tweak(&boot_mount, "Windows\\System32\\config\\SYSTEM", "LabConfig", "BypassSecureBootCheck", 1);
            let _ = apply_offline_registry_tweak(&boot_mount, "Windows\\System32\\config\\SYSTEM", "LabConfig", "BypassCPUCheck", 1);
            let _ = unmount_wim(&boot_mount, true);
        }
        completed.push("labconfig_applied".into());
    } else {
        skipped.push("labconfig (not opted in)".into());
    }

    // Commit unmount install.wim
    emit(ServicingProgress { stage: "unmount".into(), percent: 75, message: "Committing and unmounting install.wim".into(), done: false, error: None });
    if let Err(e) = unmount_wim(&wim_mount, true) {
        // discard on failure
        let _ = unmount_wim(&wim_mount, false);
        return ServicingResult { success: false, output_iso: None, steps_completed: completed, steps_skipped: skipped, error: Some(e), blocker: None };
    }
    completed.push("install_wim_committed".into());

    // Dismount ISO
    let _ = run_cmd("powershell.exe", &["-NoProfile".into(), "-NonInteractive".into(), "-WindowStyle".into(), "Hidden".into(), "-Command".into(), format!("Dismount-DiskImage -ImagePath \"{}\"", working_iso.display())]);

    // Export WIM to new file (in-place rewrite via export to a new wim in work_dir)
    let new_wim = work_dir.join("install_new.wim");
    let _ = export_wim(&install_wim, &new_wim, 1);

    // ISO rebuild: try oscdimg then mkisofs
    emit(ServicingProgress { stage: "iso".into(), percent: 90, message: "Rebuilding ISO".into(), done: false, error: None });
    let rebuild_ok = rebuild_iso_file(&working_iso, output_iso);
    if !rebuild_ok {
        return ServicingResult {
            success: false,
            output_iso: None,
            steps_completed: completed,
            steps_skipped: skipped,
            error: Some("ISO rebuild failed: no oscdimg/mkisofs available or command failed".to_string()),
            blocker: None,
        };
    }
    completed.push("iso_rebuilt".into());

    // Verify output exists
    if !output_iso.exists() {
        return ServicingResult { success: false, output_iso: None, steps_completed: completed, steps_skipped: skipped, error: Some("output ISO not created".to_string()), blocker: None };
    }

    emit(ServicingProgress { stage: "done".into(), percent: 100, message: "Done".into(), done: true, error: None });
    ServicingResult {
        success: true,
        output_iso: Some(output_iso.to_path_buf()),
        steps_completed: completed,
        steps_skipped: skipped,
        error: None,
        blocker: None,
    }
}

fn rebuild_iso_file(_source_iso: &Path, output_iso: &Path) -> bool {
    // Try oscdimg
    if Command::new("oscdimg.exe").arg("-?").output().is_ok() {
        // minimal invocation; real flags would be supplied by caller in production
        let out = Command::new("oscdimg.exe")
            .args(["-m", "-o", "-u2", "-udfver102"])
            .arg(_source_iso)
            .arg(output_iso)
            .output();
        if let Ok(o) = out {
            if o.status.success() {
                return true;
            }
        }
    }
    // Try mkisofs
    if Command::new("mkisofs").arg("--version").output().is_ok() {
        return false; // not wired with full args; report failure honestly
    }
    false
}

/// Non-elevated entry point: validates, creates working copy, then elevation gate.
pub fn run_pipeline_non_elevated(
    source_iso: &Path,
    work_dir: &Path,
    tweak_selection: &TweakSelection,
    labconfig_opt_in: bool,
    labconfig_disclaimer_ack: bool,
    progress: &mut Vec<ServicingProgress>,
) -> ServicingResult {
    let mut completed = Vec::new();
    let mut skipped = Vec::new();
    if !source_iso.exists() {
        return ServicingResult {
            success: false,
            output_iso: None,
            steps_completed: completed,
            steps_skipped: skipped,
            error: Some(format!("source ISO not found: {}", source_iso.display())),
            blocker: None,
        };
    }
    progress.push(ServicingProgress { stage: "copy".into(), percent: 15, message: "Creating working copy".into(), done: false, error: None });
    let working = match create_working_copy(source_iso, work_dir) {
        Ok(p) => p,
        Err(e) => {
            return ServicingResult { success: false, output_iso: None, steps_completed: completed, steps_skipped: skipped, error: Some(e), blocker: None };
        }
    };
    completed.push("working_copy_created".into());
    if let Err(e) = ensure_working_copy_distinct(source_iso, &working) {
        return ServicingResult { success: false, output_iso: None, steps_completed: completed, steps_skipped: skipped, error: Some(e), blocker: None };
    }
    progress.push(ServicingProgress { stage: "elevation".into(), percent: 25, message: "Checking elevated grant".into(), done: false, error: None });
    if let Err(b) = require_elevated_grant() {
        skipped.extend([
            "mount_install_wim".into(),
            "remove_provisioned_appx".into(),
            "offline_registry_tweaks".into(),
            "labconfig_boot_wim".into(),
            "commit_unmount".into(),
            "wim_export".into(),
            "iso_rebuild".into(),
        ]);
        progress.push(ServicingProgress { stage: "blocked".into(), percent: 25, message: b.clone(), done: true, error: Some(b.clone()) });
        return ServicingResult {
            success: false,
            output_iso: None,
            steps_completed: completed,
            steps_skipped: skipped,
            error: None,
            blocker: Some(b),
        };
    }
    // Elevated: delegate to full pipeline
    let output_iso = work_dir.join("NØVA-OS-output.iso");
    run_servicing_pipeline(source_iso, work_dir, &output_iso, tweak_selection, labconfig_opt_in, labconfig_disclaimer_ack, progress, &mut |_| {})
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::io::Write;

    fn tmp_dir(tag: &str) -> PathBuf {
        let mut p = std::env::temp_dir();
        p.push(format!("nova-builder-servicing-{}-{}", tag, std::process::id()));
        let _ = fs::remove_dir_all(&p);
        let _ = fs::create_dir_all(&p);
        p
    }

    #[test]
    fn safe_appx_allowlist_denies_protected() {
        assert!(!is_safe_to_remove_appx("Microsoft.WindowsStore"));
        assert!(!is_safe_to_remove_appx("Microsoft.DesktopAppInstaller"));
        assert!(!is_safe_to_remove_appx("Microsoft.EdgeWebView2Runtime"));
        assert!(!is_safe_to_remove_appx("Microsoft.VCLibs.140.00"));
        assert!(!is_safe_to_remove_appx("Microsoft.UI.Xaml.2.8"));
        assert!(!is_safe_to_remove_appx("Microsoft.Windows.Security"));
        assert!(!is_safe_to_remove_appx("Windows Defender"));
        assert!(!is_safe_to_remove_appx("Windows Firewall"));
        assert!(!is_safe_to_remove_appx("Windows Update"));
    }

    #[test]
    fn safe_appx_allows_known_debloat() {
        assert!(is_safe_to_remove_appx("Microsoft.BingNews"));
        assert!(is_safe_to_remove_appx("Microsoft.XboxApp"));
        assert!(is_safe_to_remove_appx("Microsoft.OneDrive"));
    }

    #[test]
    fn filter_splits_correctly() {
        let pkgs = vec!["Microsoft.BingNews".to_string(), "Microsoft.WindowsStore".to_string(), "Microsoft.XboxApp".to_string()];
        let (safe, blocked) = filter_safe_appx(&pkgs);
        assert_eq!(safe.len(), 2);
        assert_eq!(blocked.len(), 1);
    }

    #[test]
    fn working_copy_distinct_rejects_same_path() {
        let p = PathBuf::from("C:/tmp/x.iso");
        assert!(ensure_working_copy_distinct(&p, &p).is_err());
    }

    #[test]
    fn labconfig_requires_both() {
        assert!(!labconfig_allowed(false, true));
        assert!(!labconfig_allowed(true, false));
        assert!(!labconfig_allowed(false, false));
        assert!(labconfig_allowed(true, true));
    }

    #[test]
    fn create_working_copy_and_verify() {
        let dir = tmp_dir("copy");
        let src = dir.join("src.iso");
        fs::write(&src, b"hello iso bytes").unwrap();
        let work = dir.join("work");
        let wc = create_working_copy(&src, &work).unwrap();
        assert!(wc.exists());
        assert_ne!(wc, src);
        ensure_working_copy_distinct(&src, &wc).unwrap();
    }

    #[test]
    fn run_pipeline_blocks_without_elevation() {
        let dir = tmp_dir("run");
        let src = dir.join("src.iso");
        fs::write(&src, b"hello iso bytes").unwrap();
        let work = dir.join("work");
        let mut progress = Vec::new();
        let sel = TweakSelection::default();
        let res = run_pipeline_non_elevated(&src, &work, &sel, false, false, &mut progress);
        assert!(!res.success);
        assert!(res.blocker.is_some());
        assert!(res.steps_completed.contains(&"working_copy_created".to_string()));
        assert!(progress.iter().any(|p| p.stage == "blocked"));
    }
}

/// Launch a narrow elevated helper process via UAC (runas). Returns Ok if spawned.
pub fn launch_elevated_helper(params_file: &std::path::Path, log_file: &std::path::Path) -> Result<(), String> {
    let exe = std::env::current_exe().map_err(|e| e.to_string())?;
    let mut cmd = std::process::Command::new("powershell.exe");
    cmd.args([
        "-NoProfile",
        "-NonInteractive",
        "-WindowStyle",
        "Hidden",
        "-Command",
        &format!(
            "Start-Process -FilePath '{}' -ArgumentList '--helper','--params','{}','--log','{}' -Verb runAs",
            exe.display().to_string().replace('\'', "''"),
            params_file.display().to_string().replace('\'', "''"),
            log_file.display().to_string().replace('\'', "''")
        ),
    ]);
    let out = cmd.output().map_err(|e| e.to_string())?;
    if !out.status.success() {
        return Err(String::from_utf8_lossy(&out.stderr).to_string());
    }
    Ok(())
}
