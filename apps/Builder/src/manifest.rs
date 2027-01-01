//! Build manifest / history — základní záznam zdroje ISO, SHA, katalogového ověření,
//! vybraných tweaků a stavu operace. Nic nepředstírá jako hotový build.

use serde::{Deserialize, Serialize};
use std::fs;
use std::path::PathBuf;
use std::time::{SystemTime, UNIX_EPOCH};

#[derive(Clone, Debug, Serialize, Deserialize, Default)]
pub struct BuildManifest {
    pub source_iso_path: Option<String>,
    pub source_iso_name: Option<String>,
    pub source_iso_size_bytes: Option<u64>,
    pub source_iso_sha256: Option<String>,
    pub is_windows_media: bool,
    pub catalog_language: String,
    pub catalog_hash: Option<String>,
    pub catalog_downloaded_at: u64,
    pub catalog_stale: bool,
    pub hash_verification_status: String,
    pub selected_tweaks: Vec<String>,
    pub operation_status: String,
    pub created_at: u64,
    pub completed: bool,
    pub output_iso_path: Option<String>,
    pub output_iso_sha256: Option<String>,
    pub notes: Option<String>,
}

impl BuildManifest {
    pub fn new() -> Self {
        Self {
            catalog_language: "cs-CZ".to_string(),
            operation_status: "idle".to_string(),
            created_at: now_unix(),
            completed: false,
            ..Default::default()
        }
    }

    pub fn from_state(
        iso_path: Option<PathBuf>,
        iso_name: Option<String>,
        iso_size: Option<u64>,
        iso_sha: Option<String>,
        is_windows: bool,
        catalog_lang: &str,
        catalog_hash: Option<String>,
        catalog_downloaded_at: u64,
        catalog_stale: bool,
        hash_status: &str,
        tweaks: Vec<String>,
        op_status: &str,
    ) -> Self {
        Self {
            source_iso_path: iso_path.map(|p| p.display().to_string()),
            source_iso_name: iso_name,
            source_iso_size_bytes: iso_size,
            source_iso_sha256: iso_sha,
            is_windows_media: is_windows,
            catalog_language: catalog_lang.to_string(),
            catalog_hash,
            catalog_downloaded_at,
            catalog_stale,
            hash_verification_status: hash_status.to_string(),
            selected_tweaks: tweaks,
            operation_status: op_status.to_string(),
            created_at: now_unix(),
            completed: false,
            output_iso_path: None,
            output_iso_sha256: None,
            notes: Some("Build ISO se vytváří přes elevovaný helper (UAC) s DISM mount/commit/export; výsledek se uloží do pracovní složky.".to_string()),
        }
    }

    pub fn save_to_disk(&self, path: &str) -> std::io::Result<()> {
        let json = serde_json::to_string_pretty(self)
            .map_err(|e| std::io::Error::new(std::io::ErrorKind::Other, e))?;
        fs::write(path, json)
    }

    pub fn load_from_disk(path: &str) -> Option<Self> {
        let data = fs::read_to_string(path).ok()?;
        serde_json::from_str(&data).ok()
    }
}

fn now_unix() -> u64 {
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map(|d| d.as_secs())
        .unwrap_or(0)
}
