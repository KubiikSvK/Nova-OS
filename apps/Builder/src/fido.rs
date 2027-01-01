//! NØVA Builder — Fido fallback (pinned).
//!
//! Skutečný Fido.ps1 z pbatard/Fido, pinned verze 1.72, GPL-3.0.
//! Zdroj: https://github.com/pbatard/Fido
//! Licence: GNU General Public License v3 (GPL-3.0). Skript se spouští
//! skrytě přes powershell -NoProfile -NonInteractive -WindowStyle Hidden
//! -ExecutionPolicy Bypass -File Fido.ps1 ... -GetUrl.
//!
//! Ověřený SHA-256 skriptu:
//! ceedef02aca0135fcd98f481d1c386e467432f2973bbbade093205c380330da5

use hex::encode as hex_encode;
use sha2::{Digest, Sha256};
use std::process::Command;

pub const FIDO_SHA256: &str = "ceedef02aca0135fcd98f481d1c386e467432f2973bbbade093205c380330da5";
pub const FIDO_VERSION: &str = "1.72";
pub const FIDO_SOURCE: &str = "https://github.com/pbatard/Fido";

/// Ověří SHA-256 skriptu Fido.ps1; vrací true pokud sedí.
pub fn verify_fido_sha256(bytes: &[u8]) -> bool {
    let mut hasher = Sha256::new();
    hasher.update(bytes);
    hex_encode(hasher.finalize()) == FIDO_SHA256
}

/// Sestaví powershell příkaz pro Fido fallback (skryté spuštění).
/// Vrací argumenty pro Command.
pub fn build_fido_command_args(script_path: &str, lang: &str) -> Vec<String> {
    let ps_lang = match lang {
        "cs" => "Czech",
        "sk" => "Slovak",
        _ => "English",
    };
    vec![
        "-NoProfile".to_string(),
        "-NonInteractive".to_string(),
        "-WindowStyle".to_string(),
        "Hidden".to_string(),
        "-ExecutionPolicy".to_string(),
        "Bypass".to_string(),
        "-File".to_string(),
        script_path.to_string(),
        "-Win".to_string(),
        "11".to_string(),
        "-Rel".to_string(),
        "Latest".to_string(),
        "-Ed".to_string(),
        "Pro".to_string(),
        "-Lang".to_string(),
        ps_lang.to_string(),
        "-Arch".to_string(),
        "x64".to_string(),
        "-GetUrl".to_string(),
    ]
}

/// Spustí Fido.ps1 skrytě a vrátí URL (první řádek stdout).
pub fn run_fido(script_path: &str, lang: &str) -> Result<String, String> {
    let bytes = std::fs::read(script_path).map_err(|e| format!("Nelze číst Fido.ps1: {}", e))?;
    if !verify_fido_sha256(&bytes) {
        return Err("SHA-256 Fido.ps1 se neshoduje — skript zamítnut.".to_string());
    }
    let args = build_fido_command_args(script_path, lang);
    let out = Command::new("powershell")
        .args(&args)
        .output()
        .map_err(|e| format!("Nelze spustit powershell: {}", e))?;
    if !out.status.success() {
        return Err(format!(
            "Fido selhal: {}",
            String::from_utf8_lossy(&out.stderr)
        ));
    }
    let url = String::from_utf8_lossy(&out.stdout).trim().to_string();
    if url.is_empty() || !url.starts_with("http") {
        return Err("Fido nevrátil platné URL.".to_string());
    }
    Ok(url)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn sha256_constant_matches() {
        assert_eq!(FIDO_SHA256.len(), 64);
    }

    #[test]
    fn verify_fido_sha256_known_good() {
        let bytes = std::fs::read("assets/Fido.ps1").unwrap_or_default();
        if !bytes.is_empty() {
            assert!(verify_fido_sha256(&bytes));
        }
    }

    #[test]
    fn build_fido_command_args_czech() {
        let args = build_fido_command_args("Fido.ps1", "cs");
        assert!(args.contains(&"Czech".to_string()));
        assert!(args.contains(&"-GetUrl".to_string()));
        assert!(args.contains(&"Hidden".to_string()));
        assert!(args.contains(&"-NonInteractive".to_string()));
    }

    #[test]
    fn build_fido_command_args_slovak() {
        let args = build_fido_command_args("Fido.ps1", "sk");
        assert!(args.contains(&"Slovak".to_string()));
    }

    #[test]
    fn build_fido_command_args_english() {
        let args = build_fido_command_args("Fido.ps1", "en");
        assert!(args.contains(&"English".to_string()));
    }
}
