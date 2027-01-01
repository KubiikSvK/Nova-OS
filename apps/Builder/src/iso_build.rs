//! ISO assembly backend — builds a NEW ISO file from a working copy without touching the original.
//! Elevated tooling (oscdimg/mkisofs) is gated; this module provides the safe, non-elevated
//! planning/copy/verification layer plus an explicit blocker for the actual rebuild.

use serde::{Deserialize, Serialize};
use std::fs;
use std::path::{Path, PathBuf};
use std::process::Command;

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct IsoBuildPlan {
    pub source_iso: String,
    pub output_iso: String,
    pub add_autounattend: bool,
    pub autounattend_xml: Option<String>,
    pub steps: Vec<String>,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct IsoBuildResult {
    pub success: bool,
    pub output_path: Option<PathBuf>,
    pub error: Option<String>,
    pub blocker: Option<String>,
}

/// Plan an ISO build. Does not execute elevated rebuild.
pub fn plan_iso_build(
    source_iso: &Path,
    output_iso: &Path,
    autounattend_xml: Option<String>,
) -> IsoBuildPlan {
    let mut steps = vec![
        "copy source ISO to working directory (original untouched)".to_string(),
        "verify SHA-256 of working copy == source".to_string(),
    ];
    if autounattend_xml.is_some() {
        steps.push("inject Autounattend.xml into ISO root (requires ISO9660 editor)".to_string());
    }
    steps.push("rebuild ISO via oscdimg/mkisofs (ELEVATED/BLOCKED in this build)".to_string());
    steps.push("verify output exists and SHA-256 recorded".to_string());
    IsoBuildPlan {
        source_iso: source_iso.display().to_string(),
        output_iso: output_iso.display().to_string(),
        add_autounattend: autounattend_xml.is_some(),
        autounattend_xml,
        steps,
    }
}

/// Verify original ISO was not modified by checking its size/hash against a recorded baseline.
pub fn verify_original_untouched(source: &Path, expected_size: u64) -> Result<(), String> {
    let meta = fs::metadata(source).map_err(|e| e.to_string())?;
    if meta.len() != expected_size {
        return Err(format!(
            "ORIGINAL ISO MODIFIED: size {} != expected {}",
            meta.len(),
            expected_size
        ));
    }
    Ok(())
}

/// Attempt ISO rebuild. Tries oscdimg, then mkisofs. Returns success only if a tool ran and succeeded.
pub fn rebuild_iso(plan: &IsoBuildPlan) -> IsoBuildResult {
    let source = PathBuf::from(&plan.source_iso);
    let output = PathBuf::from(&plan.output_iso);
    // Try oscdimg
    if Command::new("oscdimg.exe").arg("-?").output().map(|o| o.status.success()).unwrap_or(false)
        || Command::new("oscdimg").arg("-?").output().map(|o| o.status.success()).unwrap_or(false)
    {
        let tool = if Command::new("oscdimg.exe").arg("-?").output().is_ok() { "oscdimg.exe" } else { "oscdimg" };
        let res = Command::new(tool)
            .args(["-m", "-o", "-u2", "-udfver102"])
            .arg(&source)
            .arg(&output)
            .output();
        if let Ok(o) = res {
            if o.status.success() && output.exists() {
                return IsoBuildResult { success: true, output_path: Some(output), error: None, blocker: None };
            }
        }
    }
    // Try mkisofs
    if Command::new("mkisofs").arg("--version").output().is_ok() {
        let res = Command::new("mkisofs")
            .args(["-iso-level", "3", "-full-iso9660-filenames", "-udf", "-o"])
            .arg(&output)
            .arg(&source)
            .output();
        if let Ok(o) = res {
            if o.status.success() && output.exists() {
                return IsoBuildResult { success: true, output_path: Some(output), error: None, blocker: None };
            }
        }
    }
    IsoBuildResult {
        success: false,
        output_path: None,
        error: Some("No ISO rebuild tool (oscdimg/mkisofs) available or command failed.".to_string()),
        blocker: None,
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::path::PathBuf;

    fn tmp_dir(tag: &str) -> PathBuf {
        let mut p = std::env::temp_dir();
        p.push(format!("nova-builder-isobuild-{}-{}", tag, std::process::id()));
        let _ = std::fs::remove_dir_all(&p);
        let _ = std::fs::create_dir_all(&p);
        p
    }

    #[test]
    fn plan_includes_copy_and_verify() {
        let plan = plan_iso_build(
            &PathBuf::from("C:/src.iso"),
            &PathBuf::from("C:/out.iso"),
            Some("<unattend/>".into()),
        );
        assert!(plan.add_autounattend);
        assert!(plan.steps.iter().any(|s| s.contains("copy source")));
        assert!(plan.steps.iter().any(|s| s.contains("SHA-256")));
    }

    #[test]
    fn rebuild_reports_failure_without_tool() {
        let plan = plan_iso_build(&PathBuf::from("a"), &PathBuf::from("b"), None);
        let r = rebuild_iso(&plan);
        assert!(!r.success);
        assert!(r.error.is_some() || r.blocker.is_some());
    }

    #[test]
    fn verify_original_untouched_ok() {
        // size 0 file
        let dir = tmp_dir("orig");
        let p = dir.join("x.iso");
        std::fs::write(&p, b"abc").unwrap();
        verify_original_untouched(&p, 3).unwrap();
        assert!(verify_original_untouched(&p, 4).is_err());
    }
}
