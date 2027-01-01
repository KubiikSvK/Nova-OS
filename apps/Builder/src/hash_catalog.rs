//! Hash katalog servisní logika — stáhnutí/parování tabulky SHA-256 z Microsoftu,
//! cache s 24h TTL, ověření SHA-256 souboru proti katalogu.

use chrono::{DateTime, Local};
use reqwest::blocking::Client;
use serde_json::Value;
use std::collections::HashMap;
use std::fs;
use std::path::PathBuf;
use std::time::{Duration, SystemTime, UNIX_EPOCH};

#[derive(Clone, Copy, PartialEq, Eq, Hash)]
pub enum HashLanguage {
    Czech,
    Slovak,
    English,
}

impl HashLanguage {
    pub fn label(self) -> &'static str {
        match self {
            HashLanguage::Czech => "Čeština (cs-CZ)",
            HashLanguage::Slovak => "Slovenský (sk-SK)",
            HashLanguage::English => "Angličtina (en-US)",
        }
    }
    pub fn key(self) -> &'static str {
        match self {
            HashLanguage::Czech => "cs",
            HashLanguage::Slovak => "sk",
            HashLanguage::English => "en",
        }
    }
}

#[derive(Clone)]
pub struct HashCatalog {
    pub hashes: HashMap<HashLanguage, String>,
    pub downloaded_at: u64,
    pub source: String,
    pub stale: bool,
    pub message: Option<String>,
}

impl HashCatalog {
    const CACHE_PATH: &str = "hash_catalog.json";
    const TTL_HOURS: u64 = 24;

    pub fn catalog_url() -> &'static str {
        "https://www.microsoft.com/software-download/windows11/"
    }

    /// Načte katalog z disku (pokud není starší než 24 h) nebo ho stáhne z webu.
    /// Při selhání sítě použije poslední cache se datumem a varováním.
    pub fn load_or_fetch() -> HashCatalog {
        let now = now_unix();
        let cached = Self::load_from_disk(now);
        if cached.downloaded_at > 0 && !cached.hashes.is_empty() && !cached.stale {
            return cached;
        }
        match fetch_catalog_online() {
            Ok(catalog) => {
                let _ = fs::write(
                    Self::CACHE_PATH,
                    serde_json::to_string(&serde_json::json!({
                        "hashes": catalog.hashes.iter().map(|(l, s)| (l.key(), s)).collect::<HashMap<_, _>>(),
                        "downloaded_at": now,
                        "source": Self::catalog_url(),
                    }))
                    .unwrap_or_default(),
                );
                catalog
            }
            Err(_) => {
                if cached.downloaded_at > 0 && !cached.hashes.is_empty() {
                    let mut stale = cached.clone();
                    stale.stale = true;
                    stale.message = Some(format!(
                        "Katalog hashů Microsoftu se nepodařilo načíst. Zobrazuji poslední staženou kopii z {} (starší než 24 hodin, může neodpovídat novým ISO).",
                        format_unix(cached.downloaded_at)
                    ));
                    return stale;
                }
                HashCatalog {
                    hashes: HashMap::new(),
                    downloaded_at: now,
                    source: "offline".to_string(),
                    stale: true,
                    message: Some("Katalog hashů Microsoftu se nepodařilo načíst a není k dispozici žádná mezipaměť.".to_string()),
                }
            }
        }
    }

    fn load_from_disk(now: u64) -> HashCatalog {
        let Ok(data) = fs::read_to_string(Self::CACHE_PATH) else {
            return HashCatalog::empty(now);
        };
        let Ok(v) = serde_json::from_str::<Value>(&data) else {
            return HashCatalog::empty(now);
        };
        let Some(hashes_obj) = v.get("hashes").and_then(|h| h.as_object()) else {
            return HashCatalog::empty(now);
        };
        let mut parsed: HashMap<HashLanguage, String> = HashMap::new();
        for (lang, sha) in hashes_obj {
            if let Some(s) = sha.as_str() {
                parsed.insert(lang_key(lang), s.to_string());
            }
        }
        if parsed.is_empty() {
            return HashCatalog::empty(now);
        }
        let downloaded_at = v.get("downloaded_at").and_then(|d| d.as_u64()).unwrap_or(0);
        let stale = now.saturating_sub(downloaded_at) > Self::TTL_HOURS * 3600;
        let source = v
            .get("source")
            .and_then(|s| s.as_str())
            .unwrap_or("cache")
            .to_string();
        HashCatalog {
            hashes: parsed,
            downloaded_at,
            source,
            stale,
            message: if stale {
                Some(format!(
                    "Katalog hashů je starší než 24 hodin (naposledy načten {}). Může neodpovídat nejnovějším ISO.",
                    format_unix(downloaded_at)
                ))
            } else {
                None
            },
        }
    }

    fn empty(_now: u64) -> HashCatalog {
        HashCatalog {
            hashes: HashMap::new(),
            downloaded_at: 0,
            source: "none".to_string(),
            stale: true,
            message: Some("Katalog hashů Microsoftu zatím není k dispozici.".to_string()),
        }
    }

    pub fn hash_for(&self, lang: HashLanguage) -> Option<&String> {
        self.hashes.get(&lang)
    }

    pub fn age_hours(&self) -> f64 {
        let now = now_unix();
        if self.downloaded_at == 0 {
            return f64::INFINITY;
        }
        (now.saturating_sub(self.downloaded_at) as f64) / 3600.0
    }

    pub fn catalog_date(&self) -> String {
        if self.downloaded_at == 0 {
            return "—".to_string();
        }
        format_unix(self.downloaded_at)
    }
}

pub fn lang_key(lang: &str) -> HashLanguage {
    match lang {
        "cs" | "czech" | "čeština" => HashLanguage::Czech,
        "sk" | "slovak" | "slovenština" | "slovenský" => HashLanguage::Slovak,
        "en" | "english" | "angličtina" => HashLanguage::English,
        _ => HashLanguage::English,
    }
}

pub fn now_unix() -> u64 {
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map(|d| d.as_secs())
        .unwrap_or(0)
}

pub fn format_unix(secs: u64) -> String {
    let Some(t) = SystemTime::UNIX_EPOCH.checked_add(Duration::from_secs(secs)) else {
        return secs.to_string();
    };
    let dt: DateTime<Local> = t.into();
    dt.format("%d.%m.%Y %H:%M").to_string()
}

/// Najde v okně HTML prvních 64 po sobě jdoucích hex znaků.
fn find_hex64(window: &str) -> Option<&str> {
    let bytes = window.as_bytes();
    let mut i = 0;
    while i + 64 <= bytes.len() {
        // Work strictly on byte slices; never slice a &str at a non-char
        // boundary, which would panic on multi-byte UTF-8 input.
        let slice = &bytes[i..i + 64];
        if slice.iter().all(|b| b.is_ascii_hexdigit()) {
            // The slice consists only of ASCII hex digits, so it is valid UTF-8.
            if let Ok(s) = std::str::from_utf8(slice) {
                return Some(s);
            }
        }
        i += 1;
    }
    None
}

/// Parsuje HTML stránky Microsoftu a vrací SHA-256 pro cs/sk/en 64-bit.
pub fn parse_catalog_hashes(html: &str) -> HashMap<HashLanguage, String> {
    let mut out: HashMap<HashLanguage, String> = HashMap::new();
    let lower = html.to_lowercase();
    for (lang, needles) in [
        (HashLanguage::Czech, &["čeština", "czech"][..]),
        (
            HashLanguage::Slovak,
            &["slovenština", "slovenský", "slovak"][..],
        ),
        (HashLanguage::English, &["angličtina", "english"][..]),
    ] {
        let mut best: Option<&str> = None;
        for n in needles {
            if let Some(pos) = lower.find(n) {
                let end = (pos + n.len()).min(lower.len());
                let window = &lower[end..end.saturating_add(400).min(lower.len())];
                if let Some(sha) = find_hex64(window) {
                    best = Some(sha);
                    break;
                }
            }
        }
        if let Some(h) = best {
            out.insert(lang, h.to_string());
        }
    }
    out
}

fn fetch_catalog_online() -> Result<HashCatalog, String> {
    let client = Client::builder()
        .user_agent("NVA-OS-Builder/0.1 (+offline build tool)")
        .timeout(Duration::from_secs(15))
        .build()
        .map_err(|e| format!("Nelze vytvořit HTTP klienta: {}", e))?;
    let body = client
        .get(HashCatalog::catalog_url())
        .send()
        .and_then(|r| r.error_for_status())
        .and_then(|r| r.text())
        .map_err(|e| format!("Katalog se nepodařilo stáhnout: {}", e))?;
    let hashes = parse_catalog_hashes(&body);
    if hashes.is_empty() {
        return Err("Stránka se stáhla, ale hashe se nepodařilo rozpoznat.".to_string());
    }
    let now = now_unix();
    Ok(HashCatalog {
        hashes,
        downloaded_at: now,
        source: HashCatalog::catalog_url().to_string(),
        stale: false,
        message: None,
    })
}

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum HashStatus {
    Verified,
    NotVerified,
    OutdatedCatalog,
}

#[derive(Clone)]
pub struct HashVerification {
    pub status: HashStatus,
    pub sha256: Option<String>,
    pub catalog_hash: Option<String>,
    pub language: HashLanguage,
    pub catalog_date: String,
    pub catalog_age_hours: f64,
    pub downloaded: bool,
    pub message: Option<String>,
}

pub fn verify_hash(
    sha256: Option<String>,
    catalog: &HashCatalog,
    downloaded: bool,
    language: HashLanguage,
) -> HashVerification {
    let catalog_hash = catalog.hash_for(language).cloned();
    let sha = sha256.clone();
    let Some(catalog_hash) = catalog_hash.as_ref() else {
        return HashVerification {
            status: HashStatus::NotVerified,
            sha256: sha.clone(),
            catalog_hash: None,
            language,
            catalog_date: catalog.catalog_date(),
            catalog_age_hours: catalog.age_hours(),
            downloaded,
            message: Some(
                "Katalog hashů pro zvolený jazyk není dostupný, proto nelze ověřit.".to_string(),
            ),
        };
    };
    let match_found = sha
        .as_ref()
        .map_or(false, |s| s.eq_ignore_ascii_case(catalog_hash));
    let status = if match_found {
        HashStatus::Verified
    } else if catalog.stale {
        HashStatus::OutdatedCatalog
    } else {
        HashStatus::NotVerified
    };
    let message = match status {
        HashStatus::Verified => format!(
            "SHA-256 {} = {} — shoda s aktuálním katalogem Microsoftu (načteno {}, {} h.).",
            language.label(),
            sha.clone().unwrap_or_default(),
            catalog.catalog_date(),
            catalog.age_hours()
        ),
        HashStatus::NotVerified if downloaded => {
            format!(
                "Stažený soubor nesedí s oficiálním hashem Microsoftu pro {}. Pokračování v buildu není bezpečné — nabídněte opakované stažení. (katalog: {}, {} h.)",
                language.label(),
                catalog_hash,
                catalog.age_hours()
            )
        }
        HashStatus::NotVerified => {
            format!(
                "SHA-256 lokálního ISO neodpovídá aktuálnímu katalogu Microsoftu pro {}. Může jít o starší build, jiný jazyk nebo upravené médium — neověřeno proti aktuálnímu katalogu, není automaticky poškozené. (katalog: {}, {} h.)",
                language.label(),
                catalog_hash,
                catalog.age_hours()
            )
        }
        HashStatus::OutdatedCatalog => {
            format!(
                "Katalog hashů je starší než 24 hodin (naposledy načten {}). Výsledek ověření nemusí odpovídat novým ISO. (katalog: {}, {} h.)",
                catalog.catalog_date(),
                catalog_hash,
                catalog.age_hours()
            )
        }
    };
    HashVerification {
        status,
        sha256: sha,
        catalog_hash: Some(catalog_hash.clone()),
        language,
        catalog_date: catalog.catalog_date(),
        catalog_age_hours: catalog.age_hours(),
        downloaded,
        message: Some(message),
    }
}

#[derive(Clone, Copy, PartialEq, Eq)]
pub enum DownloadState {
    Local,
    Downloaded,
}
