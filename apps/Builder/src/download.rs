//! ISO/ESD download module — stažení Windows 11 z oficiální infrastruktury Microsoftu.
//! Podpora: ISO (software-download API) a ESD (Media Creation Tool katalog).
//! Jazyky: cs-CZ, sk-SK, en-US. Multi-edition x64.
//! Žádné Fido bez licence, žádné neoficiální zrcadla.

use futures_util::stream::StreamExt;
use reqwest::Client;
use serde::{Deserialize, Serialize};
use std::fs::File;
use std::io::{BufWriter, Write};
use std::path::PathBuf;
use std::sync::atomic::{AtomicU64, Ordering};
use std::time::Duration;
use tokio::sync::mpsc;

use crate::logger;

// Windows CAB extraction via expand.exe
#[cfg(windows)]
use std::os::windows::process::CommandExt;
#[cfg(windows)]
use std::process::Command;

const CREATE_NO_WINDOW: u32 = 0x08000000;

static CATALOG_TEMP_SEQUENCE: AtomicU64 = AtomicU64::new(0);

struct CatalogTempDir(PathBuf);

impl CatalogTempDir {
    fn new() -> std::io::Result<Self> {
        let base = std::env::temp_dir();
        for _ in 0..128 {
            let sequence = CATALOG_TEMP_SEQUENCE.fetch_add(1, Ordering::Relaxed);
            let path = base.join(format!("nova-products-{}-{sequence}", std::process::id()));
            match std::fs::create_dir(&path) {
                Ok(()) => return Ok(Self(path)),
                Err(error) if error.kind() == std::io::ErrorKind::AlreadyExists => continue,
                Err(error) => return Err(error),
            }
        }

        Err(std::io::Error::new(
            std::io::ErrorKind::AlreadyExists,
            "Nelze vytvořit jedinečný dočasný adresář pro ESD katalog",
        ))
    }

    fn path(&self) -> &std::path::Path {
        &self.0
    }
}

impl Drop for CatalogTempDir {
    fn drop(&mut self) {
        let _ = std::fs::remove_dir_all(&self.0);
    }
}

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum DownloadLanguage {
    Czech,
    Slovak,
    English,
}

impl DownloadLanguage {
    pub fn label(self) -> &'static str {
        match self {
            DownloadLanguage::Czech => "Čeština (cs-CZ)",
            DownloadLanguage::Slovak => "Slovenský (sk-SK)",
            DownloadLanguage::English => "English (en-US)",
        }
    }
    pub fn code(self) -> &'static str {
        match self {
            DownloadLanguage::Czech => "cs",
            DownloadLanguage::Slovak => "sk",
            DownloadLanguage::English => "en",
        }
    }
    pub fn microsoft_code(self) -> &'static str {
        match self {
            DownloadLanguage::Czech => "cs-cz",
            DownloadLanguage::Slovak => "sk-sk",
            DownloadLanguage::English => "en-us",
        }
    }
    pub fn all() -> &'static [DownloadLanguage] {
        &[
            DownloadLanguage::Czech,
            DownloadLanguage::Slovak,
            DownloadLanguage::English,
        ]
    }
}

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum DownloadSource {
    Iso,
    Esd,
}

impl DownloadSource {
    pub fn label(self) -> &'static str {
        match self {
            DownloadSource::Iso => "ISO (Multi-edition)",
            DownloadSource::Esd => "ESD (Media Creation Tool katalog)",
        }
    }
    pub fn description(self) -> &'static str {
        match self {
            DownloadSource::Iso => {
                "Oficiální Windows 11 multi-edition ISO z Microsoft software-download API"
            }
            DownloadSource::Esd => {
                "Oficiální ESD soubor z Microsoft MCT katalogu – hash se ověřuje proti katalogu, výsledné NØVA ISO nebude mít retail ISO SHA"
            }
        }
    }
    pub fn all() -> &'static [DownloadSource] {
        &[DownloadSource::Iso, DownloadSource::Esd]
    }
}

#[derive(Clone, Debug)]
pub struct DownloadProgress {
    pub downloaded_bytes: u64,
    pub total_bytes: Option<u64>,
    pub speed_bytes_per_sec: f64,
    pub percent: f64,
    pub cancelled: bool,
    pub error: Option<String>,
    pub finished: bool,
    pub file_path: Option<PathBuf>,
}

#[derive(Clone, Debug)]
pub enum DownloadError {
    NetworkError(String),
    HttpError(u16, String),
    IoError(String),
    Cancelled,
    HashMismatch(String),
    MicrosoftBlocked(String),
    InvalidUrl(String),
    CatalogParseError(String),
    NoMatchingEntry(String),
}

impl std::fmt::Display for DownloadError {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        match self {
            DownloadError::NetworkError(e) => write!(f, "Síťová chyba: {}", e),
            DownloadError::HttpError(code, msg) => write!(f, "HTTP chyba {}: {}", code, msg),
            DownloadError::IoError(e) => write!(f, "Chyba disku: {}", e),
            DownloadError::Cancelled => write!(f, "Stažení zrušeno uživatelem"),
            DownloadError::HashMismatch(e) => write!(f, "Neshoda hashe: {}", e),
            DownloadError::MicrosoftBlocked(e) => {
                write!(f, "Microsoft blokuje automatizované stažení: {}", e)
            }
            DownloadError::InvalidUrl(e) => write!(f, "Neplatná URL: {}", e),
            DownloadError::CatalogParseError(e) => write!(f, "Chyba parsování katalogu: {}", e),
            DownloadError::NoMatchingEntry(e) => write!(f, "Polozka nenalezena: {}", e),
        }
    }
}

impl std::error::Error for DownloadError {}

/// Windows 11 download info from Microsoft's page
#[derive(Clone, Debug)]
pub struct IsoDownloadInfo {
    pub url: String,
    pub filename: String,
    pub language: DownloadLanguage,
}

/// Hash algorithm used in catalog
#[derive(Clone, Copy, PartialEq, Eq, Debug, Serialize, Deserialize)]
pub enum HashAlgorithm {
    Sha1,
    Sha256,
}

impl HashAlgorithm {
    pub fn label(self) -> &'static str {
        match self {
            HashAlgorithm::Sha1 => "SHA1",
            HashAlgorithm::Sha256 => "SHA256",
        }
    }
}

/// ESD Catalog entry from Microsoft's MCT catalog
#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct EsdCatalogEntry {
    pub product: String,
    pub version: String,
    pub build: String,
    pub language: String,
    pub architecture: String,
    pub edition: String,
    pub size_bytes: u64,
    pub hash_algorithm: HashAlgorithm,
    pub hash_value: String,
    pub esd_url: String,
    pub filename: String,
    pub catalog_build: Option<String>, // e.g., "24H2", "25H2"
}

/// ESD Catalog response
#[derive(Debug, Deserialize)]
struct EsdCatalogResponse {
    #[serde(rename = "value")]
    entries: Vec<EsdCatalogEntry>,
}

// Microsoft software-download API types (ISO path)
#[derive(serde::Deserialize, Debug)]
struct SkuInfoResponse {
    #[serde(rename = "skuList")]
    sku_list: Vec<SkuInfo>,
}

#[derive(serde::Deserialize, Debug, Clone)]
struct SkuInfo {
    #[serde(rename = "skuId")]
    sku_id: String,
    #[serde(rename = "productEdition")]
    product_edition: String,
    #[serde(rename = "productLang")]
    product_lang: String,
    #[serde(rename = "architecture")]
    architecture: String,
}

#[derive(serde::Deserialize, Debug)]
struct DownloadLinkResponse {
    #[serde(rename = "downloadLinks")]
    download_links: Vec<DownloadLink>,
}

#[derive(serde::Deserialize, Debug)]
struct DownloadLink {
    #[serde(rename = "downloadLink")]
    download_link: String,
    #[serde(rename = "fileName")]
    file_name: String,
    #[serde(rename = "fileSize")]
    file_size: String,
}

/// Get the Windows 11 download URL using Microsoft's official software-download connector API (ISO path)
/// Uses getskuinformationbyproductedition -> GetProductDownloadLinksBySku
pub async fn fetch_download_info(
    client: &Client,
    lang: DownloadLanguage,
) -> Result<IsoDownloadInfo, DownloadError> {
    let lang_code = lang.microsoft_code(); // e.g., "cs-cz", "sk-sk", "en-us"

    // Step 1: Get SKU information for Windows 11 multi-edition x64 for the selected language
    let sku_info = get_sku_information(client, lang_code).await?;

    // Step 2: Get download links for the matching SKU
    let download_info = get_product_download_links(client, &sku_info.sku_id, lang_code).await?;

    Ok(download_info)
}

/// Step 1: Call Microsoft's getskuinformationbyproductedition API
async fn get_sku_information(client: &Client, lang_code: &str) -> Result<SkuInfo, DownloadError> {
    // First, fetch the HTML page to discover the actual API endpoints and parameters
    let page_url = "https://www.microsoft.com/software-download/windows11";
    let page_response = client
        .get(page_url)
        .header("User-Agent", "NVA-OS-Builder/0.1 (+offline build tool)")
        .send()
        .await
        .map_err(|e| {
            DownloadError::NetworkError(format!("Nelze načíst stránku Microsoftu: {}", e))
        })?;

    let html = page_response
        .text()
        .await
        .map_err(|e| DownloadError::NetworkError(e.to_string()))?;

    // Extract possible API endpoints from the page
    let mut api_urls = vec![
        "https://www.microsoft.com/software-download/api/getskuinformationbyproductedition"
            .to_string(),
        "https://www.microsoft.com/software-download/api/getskuinformationbyproductedition/"
            .to_string(),
    ];

    // Look for API endpoints in the HTML
    for line in html.lines() {
        if line.contains("getskuinformationbyproductedition")
            || line.contains("GetSkuInformationByProductEdition")
        {
            if let Some(start) = line.find("https://") {
                let end = line[start..]
                    .find('"')
                    .map(|i| start + i)
                    .unwrap_or(line.len());
                let url = line[start..end].to_string();
                if !api_urls.contains(&url) {
                    api_urls.push(url);
                }
            }
        }
    }

    // Try multiple productEdition values that Microsoft might use
    let product_editions = ["Windows11", "Windows 11", "Win11", "windows11"];
    let architecture = "x64";

    for api_url in &api_urls {
        for product_edition in &product_editions {
            let response = client
                .post(api_url)
                .header("Content-Type", "application/json")
                .header("Accept", "application/json")
                .header("User-Agent", "NVA-OS-Builder/0.1 (+offline build tool)")
                .header("Referer", page_url)
                .header("Origin", "https://www.microsoft.com")
                .json(&serde_json::json!({
                    "productEdition": product_edition,
                    "productLang": lang_code,
                    "architecture": architecture
                }))
                .send()
                .await;

            match response {
                Ok(resp) => {
                    let status = resp.status().as_u16();

                    if status == 403 || status == 429 {
                        return Err(DownloadError::MicrosoftBlocked(
                            "Microsoft blokuje API přístup (403/429). Otevřete prosím oficiální stránku pro ruční stažení.".to_string()
                        ));
                    }

                    if !resp.status().is_success() {
                        let text = resp.text().await.unwrap_or_default();
                        eprintln!(
                            "SKU API {} (edition={}) returned {}: {}",
                            api_url,
                            product_edition,
                            status,
                            &text[..text.len().min(200)]
                        );
                        continue; // Try next combination
                    }

                    let text = resp
                        .text()
                        .await
                        .map_err(|e| DownloadError::NetworkError(e.to_string()))?;

                    // Debug: log the response for troubleshooting
                    eprintln!(
                        "SKU API response for {} (edition={}): {}",
                        lang_code,
                        product_edition,
                        &text[..text.len().min(500)]
                    );

                    let sku_response: SkuInfoResponse =
                        serde_json::from_str(&text).map_err(|e| {
                            DownloadError::NetworkError(format!(
                                "SKU API parse chyba: {} | Response: {}",
                                e, text
                            ))
                        })?;

                    // Find the matching SKU for Windows 11 multi-edition x64
                    let matching_sku = sku_response.sku_list.clone().into_iter()
                        .find(|sku| {
                            sku.product_edition.eq_ignore_ascii_case("Windows11")
                                && sku.architecture.eq_ignore_ascii_case("x64")
                                && sku.product_lang.eq_ignore_ascii_case(lang_code)
                        })
                        .or_else(|| sku_response.sku_list.into_iter()
                            .find(|sku| {
                                sku.architecture.eq_ignore_ascii_case("x64")
                                    && sku.product_lang.eq_ignore_ascii_case(lang_code)
                            }))
                        .ok_or_else(|| DownloadError::MicrosoftBlocked(
                            format!("SKU pro Windows 11 multi-edition x64 ({}) nenalezeno. Microsoft může blokovat automatizovaný přístup.", lang_code)
                        ))?;

                    return Ok(matching_sku);
                }
                Err(e) => {
                    eprintln!(
                        "SKU API {} (edition={}) request failed: {}",
                        api_url, product_edition, e
                    );
                    continue; // Try next combination
                }
            }
        }
    }

    Err(DownloadError::MicrosoftBlocked(
        "Všechny SKU API endpointy a varianty vrátily chybu. Microsoft může blokovat automatizovaný přístup. Otevřete prosím oficiální stránku pro ruční stažení.".to_string()
    ))
}

/// Step 2: Call Microsoft's GetProductDownloadLinksBySku API
async fn get_product_download_links(
    client: &Client,
    sku_id: &str,
    lang_code: &str,
) -> Result<IsoDownloadInfo, DownloadError> {
    let api_urls = vec![
        "https://www.microsoft.com/software-download/api/getproductdownloadlinksbysku".to_string(),
        "https://www.microsoft.com/software-download/api/getproductdownloadlinksbysku/".to_string(),
    ];

    let page_url = "https://www.microsoft.com/software-download/windows11";

    for api_url in &api_urls {
        let response = client
            .post(api_url)
            .header("Content-Type", "application/json")
            .header("Accept", "application/json")
            .header("User-Agent", "NVA-OS-Builder/0.1 (+offline build tool)")
            .header("Referer", page_url)
            .header("Origin", "https://www.microsoft.com")
            .json(&serde_json::json!({
                "skuId": sku_id,
                "productEdition": "Windows11",
                "productLang": lang_code,
                "architecture": "x64"
            }))
            .send()
            .await;

        match response {
            Ok(resp) => {
                let status = resp.status().as_u16();

                if status == 403 || status == 429 {
                    return Err(DownloadError::MicrosoftBlocked(
                        "Microsoft blokuje download link API (403/429). Otevřete prosím oficiální stránku pro ruční stažení.".to_string()
                    ));
                }

                if !resp.status().is_success() {
                    let text = resp.text().await.unwrap_or_default();
                    eprintln!(
                        "Download link API {} returned {}: {}",
                        api_url,
                        status,
                        &text[..text.len().min(200)]
                    );
                    continue;
                }

                let text = resp
                    .text()
                    .await
                    .map_err(|e| DownloadError::NetworkError(e.to_string()))?;

                // Debug: log the response
                eprintln!(
                    "Download link API response for SKU {}: {}",
                    sku_id,
                    &text[..text.len().min(500)]
                );

                let download_response: DownloadLinkResponse =
                    serde_json::from_str(&text).map_err(|e| {
                        DownloadError::NetworkError(format!(
                            "Download link API parse chyba: {} | Response: {}",
                            e, text
                        ))
                    })?;

                // Find the ISO download link
                let iso_link = download_response.download_links.into_iter()
                    .find(|link| link.file_name.to_lowercase().ends_with(".iso"))
                    .ok_or_else(|| DownloadError::MicrosoftBlocked(
                        "ISO download link nenalezen v API odpovědi. Microsoft může blokovat automatizovaný přístup.".to_string()
                    ))?;

                return Ok(IsoDownloadInfo {
                    url: iso_link.download_link,
                    filename: iso_link.file_name,
                    language: DownloadLanguage::from_microsoft_code(lang_code)
                        .unwrap_or(DownloadLanguage::Czech),
                });
            }
            Err(e) => {
                eprintln!("Download link API {} request failed: {}", api_url, e);
                continue;
            }
        }
    }

    Err(DownloadError::MicrosoftBlocked(
        "Všechny download link API endpointy vrátily chybu. Microsoft může blokovat automatizovaný přístup. Otevřete prosím oficiální stránku pro ruční stažení.".to_string()
    ))
}

impl DownloadLanguage {
    fn from_microsoft_code(code: &str) -> Option<Self> {
        match code.to_lowercase().as_str() {
            "cs-cz" => Some(DownloadLanguage::Czech),
            "sk-sk" => Some(DownloadLanguage::Slovak),
            "en-us" => Some(DownloadLanguage::English),
            _ => None,
        }
    }
}

/// Fetch ESD catalog from Microsoft's official MCT catalog via FWLink
/// Uses https://go.microsoft.com/fwlink/?LinkId=2156292 which redirects to a .cab file containing products.xml
pub async fn fetch_esd_catalog(client: &Client) -> Result<Vec<EsdCatalogEntry>, DownloadError> {
    // Microsoft FWLink for Windows 11 MCT catalog (Products-Win11-24H2-6B.cab)
    const FWLINK_URL: &str = "https://go.microsoft.com/fwlink/?LinkId=2156292";

    // Download the CAB file
    let cab_bytes = download_cab_file(client, FWLINK_URL).await?;

    // Extract products.xml from CAB using expand.exe (Windows) or parse directly
    let xml_content = extract_products_xml_from_cab(&cab_bytes).await?;

    // Parse the XML catalog
    parse_esd_catalog_xml(&xml_content)
}

/// Download the CAB file from FWLink (follows redirects)
async fn download_cab_file(client: &Client, url: &str) -> Result<Vec<u8>, DownloadError> {
    let response = client
        .get(url)
        .header("User-Agent", "NVA-OS-Builder/0.1 (+offline build tool)")
        .header("Accept", "application/octet-stream, */*")
        .send()
        .await
        .map_err(|e| DownloadError::NetworkError(format!("Stažení CAB selhalo: {}", e)))?;

    if !response.status().is_success() {
        let status = response.status().as_u16();
        let text = response.text().await.unwrap_or_default();
        return Err(DownloadError::HttpError(status, text));
    }

    let bytes = response
        .bytes()
        .await
        .map_err(|e| DownloadError::NetworkError(format!("Čtení CAB selhalo: {}", e)))?;

    Ok(bytes.to_vec())
}

/// Extract products.xml from CAB using expand.exe on Windows
#[cfg(windows)]
async fn extract_products_xml_from_cab(cab_bytes: &[u8]) -> Result<String, DownloadError> {
    use std::fs::File;
    use std::io::Write;

    // Keep concurrent catalog loads isolated and clean up even on early errors.
    let temp_dir = CatalogTempDir::new()
        .map_err(|e| DownloadError::IoError(format!("Nelze vytvořit dočasný adresář: {e}")))?;
    let cab_path = temp_dir.path().join("products.cab");
    let extract_dir = temp_dir.path().join("extract");

    // Write CAB to temp file (must be named products.cab)
    let mut file = File::create(&cab_path)
        .map_err(|e| DownloadError::IoError(format!("Nelze vytvořit dočasný CAB: {}", e)))?;
    file.write_all(cab_bytes)
        .map_err(|e| DownloadError::IoError(format!("Nelze zapsat CAB: {}", e)))?;
    drop(file); // Ensure file is closed before expand.exe reads it

    // Clean up previous extraction
    if extract_dir.exists() {
        std::fs::remove_dir_all(&extract_dir)
            .map_err(|e| DownloadError::IoError(format!("Nelze vyčistit adresář: {}", e)))?;
    }
    std::fs::create_dir_all(&extract_dir)
        .map_err(|e| DownloadError::IoError(format!("Nelze vytvořit adresář: {}", e)))?;

    // Extract CAB - it contains a file named "products.cab" which is actually the XML
    let output1 = Command::new("expand.exe")
        // Pass Windows paths as native OsStr values. Converting a path under a
        // non-ASCII user profile to UTF-8 can fail and must never panic here.
        .arg(&cab_path)
        .arg("-F:*")
        .arg(&extract_dir)
        .creation_flags(CREATE_NO_WINDOW)
        .output()
        .map_err(|e| DownloadError::IoError(format!("expand.exe selhalo: {}", e)))?;

    if !output1.status.success() {
        let stderr = String::from_utf8_lossy(&output1.stderr);
        return Err(DownloadError::CatalogParseError(format!(
            "expand.exe selhalo: {}",
            stderr
        )));
    }

    // The extracted file is named "products.cab" but contains XML content
    let xml_path = extract_dir.join("products.cab");

    let xml_content = if xml_path.exists() {
        // Read as bytes first, then convert to string with lossy UTF-8 handling
        let bytes = std::fs::read(&xml_path).map_err(|e| {
            DownloadError::CatalogParseError(format!("Nelze přečíst products.cab (XML): {}", e))
        })?;
        String::from_utf8_lossy(&bytes).to_string()
    } else {
        return Err(DownloadError::CatalogParseError(
            "products.cab (XML) nenalezen po extrakci CAB".to_string(),
        ));
    };

    Ok(xml_content)
}

/// Fallback for non-Windows: try to parse CAB directly (limited support)
#[cfg(not(windows))]
async fn extract_products_xml_from_cab(cab_bytes: &[u8]) -> Result<String, DownloadError> {
    // Try to find XML content directly in the CAB bytes (MSCF header)
    let cab_str = String::from_utf8_lossy(cab_bytes);

    // Look for products.xml content in the CAB
    if let Some(start) = cab_str.find("<MCT>") {
        if let Some(end) = cab_str[start..].find("</MCT>") {
            return Ok(cab_str[start..start + end + 6].to_string());
        }
    }

    Err(DownloadError::CatalogParseError(
        "Nelze extrahovat XML z CAB na non-Windows platformě. Použijte Windows.".to_string(),
    ))
}

/// Parse ESD catalog from Microsoft's products.xml XML format
fn parse_esd_catalog_xml(xml_content: &str) -> Result<Vec<EsdCatalogEntry>, DownloadError> {
    use std::str::FromStr;

    let doc = roxmltree::Document::parse(xml_content)
        .map_err(|e| DownloadError::CatalogParseError(format!("XML parse chyba: {}", e)))?;

    let mut entries = Vec::new();

    // Determine catalog build from XML (e.g., from first entry's filename)
    let catalog_build = extract_catalog_build(xml_content);

    // Find all File elements
    for file_node in doc.descendants().filter(|n| n.tag_name().name() == "File") {
        let filename = get_child_text(&file_node, "FileName").unwrap_or_default();
        let language_code = get_child_text(&file_node, "LanguageCode").unwrap_or_default();
        let language = get_child_text(&file_node, "Language").unwrap_or_default();
        let edition = get_child_text(&file_node, "Edition").unwrap_or_default();
        let architecture = get_child_text(&file_node, "Architecture").unwrap_or_default();
        let size_str = get_child_text(&file_node, "Size").unwrap_or_default();
        let sha1 = get_child_text(&file_node, "Sha1").unwrap_or_default();
        let file_path = get_child_text(&file_node, "FilePath").unwrap_or_default();

        // Skip if missing required fields
        if filename.is_empty() || file_path.is_empty() || language_code.is_empty() {
            continue;
        }

        let size_bytes = u64::from_str(&size_str).unwrap_or(0);

        // Microsoft MCT catalog provides SHA1 - store it honestly with correct algorithm
        let hash_algorithm = HashAlgorithm::Sha1;
        let hash_value = sha1;

        // Determine product/version/build from filename
        // Format: 26100.4349.250607-1500.ge_release_svc_refresh_CLIENTCONSUMER_RET_x64FRE_cs-cz.esd
        let (product, version, build) = parse_filename(&filename);

        entries.push(EsdCatalogEntry {
            product,
            version,
            build,
            language: language_code,
            architecture,
            edition,
            size_bytes,
            hash_algorithm,
            hash_value,
            esd_url: file_path,
            filename,
            catalog_build: catalog_build.clone(),
        });
    }

    if entries.is_empty() {
        return Err(DownloadError::CatalogParseError(
            "XML katalog neobsahuje platné ESD položky".to_string(),
        ));
    }

    Ok(entries)
}

fn extract_catalog_build(xml_content: &str) -> Option<String> {
    // Try to extract build info from first FileName in XML
    if let Some(start) = xml_content.find("<FileName>") {
        let rest = &xml_content[start + 10..];
        let end = rest.find("</FileName>").unwrap_or(0);
        if end == 0 {
            return None;
        }
        let filename = &rest[..end];
        // Format: 26100.4349.250607-1500.ge_release_svc_refresh_CLIENTCONSUMER_RET_x64FRE_cs-cz.esd
        let parts: Vec<&str> = filename.split('_').collect();
        if parts.len() >= 2 {
            // Return something like "24H2" based on version
            if filename.contains("26100") {
                return Some("24H2".to_string());
            }
            return Some(parts[1].to_string());
        }
    }
    None
}

fn get_child_text(node: &roxmltree::Node, tag: &str) -> Option<String> {
    node.children()
        .find(|n| n.tag_name().name() == tag)
        .and_then(|n| n.text())
        .map(|s| s.to_string())
}

fn parse_filename(filename: &str) -> (String, String, String) {
    // Filename format: 26100.4349.250607-1500.ge_release_svc_refresh_CLIENTCONSUMER_RET_x64FRE_cs-cz.esd
    let parts: Vec<&str> = filename.split('_').collect();

    let product = "Windows 11";
    let version = parts.first().copied().unwrap_or("26100").to_string();
    let build = parts.get(2).copied().unwrap_or("26100").to_string();

    (product.to_string(), version, build)
}

/// Parse ESD catalog from XML format (some Microsoft catalogs use XML)
fn parse_esd_xml_catalog(xml_text: &str) -> Result<Vec<EsdCatalogEntry>, DownloadError> {
    // Simple XML parsing for ESD catalog entries
    // This is a best-effort parser for Microsoft's XML catalog format
    let mut entries = Vec::new();

    // Look for product entries in XML
    for section in xml_text.split("<Product>").skip(1) {
        let end = section.find("</Product>").unwrap_or(section.len());
        let product_xml = &section[..end];

        // Extract fields using simple string parsing
        let product = extract_xml_field(product_xml, "ProductName");
        let version = extract_xml_field(product_xml, "Version");
        let build = extract_xml_field(product_xml, "Build");
        let language = extract_xml_field(product_xml, "Language");
        let architecture = extract_xml_field(product_xml, "Architecture");
        let edition = extract_xml_field(product_xml, "Edition");
        let size_str = extract_xml_field(product_xml, "Size");
        let sha256 = extract_xml_field(product_xml, "SHA256");
        let sha1 = extract_xml_field(product_xml, "SHA1");
        let esd_url = extract_xml_field(product_xml, "ESDUrl");
        let filename = extract_xml_field(product_xml, "FileName");

        if !product.is_empty() && !esd_url.is_empty() {
            let size_bytes = size_str.parse().unwrap_or(0);

            // Determine hash algorithm and value from catalog (prefer SHA1 if available, fallback to SHA256)
            let (hash_algorithm, hash_value) = if !sha1.is_empty() {
                (HashAlgorithm::Sha1, sha1)
            } else if !sha256.is_empty() {
                (HashAlgorithm::Sha256, sha256)
            } else {
                (HashAlgorithm::Sha256, String::new())
            };

            entries.push(EsdCatalogEntry {
                product,
                version,
                build,
                language,
                architecture,
                edition,
                size_bytes,
                hash_algorithm,
                hash_value,
                esd_url,
                filename,
                catalog_build: None,
            });
        }
    }

    if entries.is_empty() {
        return Err(DownloadError::CatalogParseError(
            "XML katalog neobsahuje platné ESD položky".to_string(),
        ));
    }

    Ok(entries)
}

fn extract_xml_field(xml: &str, field: &str) -> String {
    let start_tag = format!("<{}>", field);
    let end_tag = format!("</{}>", field);

    if let Some(start) = xml.find(&start_tag) {
        let content_start = start + start_tag.len();
        if let Some(end) = xml[content_start..].find(&end_tag) {
            return xml[content_start..content_start + end].to_string();
        }
    }
    String::new()
}

/// Find matching ESD entry for language
pub fn find_esd_entry<'a>(
    catalog: &'a [EsdCatalogEntry],
    lang: DownloadLanguage,
) -> Result<&'a EsdCatalogEntry, DownloadError> {
    let lang_code = lang.microsoft_code(); // e.g., "cs-cz"

    catalog
        .iter()
        .find(|entry| {
            entry.language.eq_ignore_ascii_case(&lang_code)
                && entry.architecture.eq_ignore_ascii_case("x64")
                && entry.edition.to_lowercase().contains("consumer")
        })
        .or_else(|| {
            catalog.iter().find(|entry| {
                entry.language.eq_ignore_ascii_case(&lang_code)
                    && entry.architecture.eq_ignore_ascii_case("x64")
            })
        })
        .ok_or_else(|| {
            DownloadError::NoMatchingEntry(format!(
                "ESD položka pro {} x64 nenalezena v katalogu",
                lang_code
            ))
        })
}

/// Download the ESD file with progress reporting and cancellation support
pub async fn download_esd(
    client: Client,
    entry: &EsdCatalogEntry,
    progress_tx: mpsc::Sender<DownloadProgress>,
    mut cancel_rx: mpsc::Receiver<()>,
) -> Result<PathBuf, DownloadError> {
    // Verify URL is on Microsoft domain
    if !entry.esd_url.contains("microsoft.com") && !entry.esd_url.contains("windows.net") {
        logger::error(
            "download",
            "download_esd",
            "invalid_url",
            None,
            Some(&format!("ESD URL není na Microsoft doméně (první 50 znaků: {})", &entry.esd_url[..entry.esd_url.len().min(50)])),
            None,
        );
        return Err(DownloadError::InvalidUrl(format!(
            "ESD URL není na Microsoft doméně: {} (pouze první 50 znaků logováno)",
            &entry.esd_url[..entry.esd_url.len().min(50)]
        )));
    }

    let start_time = std::time::Instant::now();
    logger::info(
        "download",
        "download_esd",
        "start",
        None,
        None,
        None,
    );

    let result = download_http_body(
        client,
        &entry.esd_url,
        &entry.filename,
        &progress_tx,
        &mut cancel_rx,
        start_time,
    )
    .await;

    match &result {
        Ok(_) => logger::info(
            "download",
            "download_esd",
            "complete",
            Some(start_time.elapsed().as_millis()),
            None,
            Some(100.0),
        ),
        Err(e) => logger::error(
            "download",
            "download_esd",
            "failed",
            Some(start_time.elapsed().as_millis()),
            Some(&e.to_string()),
            None,
        ),
    }

    result
}

async fn download_http_body(
    client: Client,
    url: &str,
    filename: &str,
    progress_tx: &mpsc::Sender<DownloadProgress>,
    cancel_rx: &mut mpsc::Receiver<()>,
    start_time: std::time::Instant,
) -> Result<PathBuf, DownloadError> {
    let response = client
        .get(url)
        .header("User-Agent", "NVA-OS-Builder/0.1 (+offline build tool)")
        .send()
        .await
        .map_err(|e| {
            DownloadError::NetworkError(format!("Stažení se nepodařilo spustit: {}", e))
        })?;

    if !response.status().is_success() {
        let status = response.status().as_u16();
        let text = response.text().await.unwrap_or_default();

        if status == 403
            || status == 429
            || text.to_lowercase().contains("blocked")
            || text.to_lowercase().contains("automated")
        {
            logger::error(
                "download",
                "download_esd",
                "blocked",
                Some(start_time.elapsed().as_millis()),
                Some("Microsoft blokuje automatizované stažení ESD"),
                None,
            );
            return Err(DownloadError::MicrosoftBlocked(
                "Microsoft blokuje automatizované stažení ESD. Otevřete prosím stránku Microsoftu pro ruční stažení.".to_string()
            ));
        }

        logger::error(
            "download",
            "download_esd",
            "http_error",
            Some(start_time.elapsed().as_millis()),
            Some(&format!("HTTP {}: {}", status, &text[..text.len().min(200)])),
            None,
        );
        return Err(DownloadError::HttpError(status, text));
    }

    let total_size = response.content_length();
    let mut downloaded: u64 = 0;
    let mut stream = response.bytes_stream();

    // Determine download directory (Downloads folder)
    let download_dir = dirs::download_dir().unwrap_or_else(|| PathBuf::from("."));
    let file_path = download_dir.join(filename);

    // Create file
    let file = File::create(&file_path)
        .map_err(|e| DownloadError::IoError(format!("Nelze vytvořit soubor: {}", e)))?;
    let mut writer = BufWriter::new(file);

    let mut last_report = start_time;

    while let Some(chunk_result) = stream.next().await {
        // Check for cancellation
        if cancel_rx.try_recv().is_ok() {
            let _ = std::fs::remove_file(&file_path);
            let _ = progress_tx.send(DownloadProgress {
                downloaded_bytes: downloaded,
                total_bytes: total_size,
                speed_bytes_per_sec: 0.0,
                percent: 0.0,
                cancelled: true,
                error: None,
                finished: false,
                file_path: None,
            });
            logger::warn(
                "download",
                "download_esd",
                "cancelled",
                Some(start_time.elapsed().as_millis()),
                None,
                None,
            );
            return Err(DownloadError::Cancelled);
        }

        let chunk = chunk_result
            .map_err(|e| DownloadError::NetworkError(format!("Chyba při čtení dat: {}", e)))?;
        writer
            .write_all(&chunk)
            .map_err(|e| DownloadError::IoError(format!("Chyba zápisu na disk: {}", e)))?;
        downloaded += chunk.len() as u64;

        // Report progress every ~200ms
        let now = std::time::Instant::now();
        if now.duration_since(last_report).as_millis() >= 200 {
            let elapsed = now.duration_since(start_time).as_secs_f64();
            let speed = if elapsed > 0.0 {
                downloaded as f64 / elapsed
            } else {
                0.0
            };
            let percent = if let Some(total) = total_size {
                if total > 0 {
                    (downloaded as f64 / total as f64) * 100.0
                } else {
                    0.0
                }
            } else {
                0.0
            };

            let _ = progress_tx.send(DownloadProgress {
                downloaded_bytes: downloaded,
                total_bytes: total_size,
                speed_bytes_per_sec: speed,
                percent,
                cancelled: false,
                error: None,
                finished: false,
                file_path: Some(file_path.clone()),
            });

            last_report = now;
        }
    }

    writer
        .flush()
        .map_err(|e| DownloadError::IoError(format!("Chyba při ukládání: {}", e)))?;
    drop(writer);

    // Final progress report
    let elapsed = start_time.elapsed().as_secs_f64();
    let speed = if elapsed > 0.0 {
        downloaded as f64 / elapsed
    } else {
        0.0
    };

    let _ = progress_tx.send(DownloadProgress {
        downloaded_bytes: downloaded,
        total_bytes: total_size,
        speed_bytes_per_sec: speed,
        percent: 100.0,
        cancelled: false,
        error: None,
        finished: true,
        file_path: Some(file_path.clone()),
    });

    Ok(file_path)
}

/// Verify hash of downloaded ESD against catalog entry (uses correct algorithm from catalog)
pub fn verify_esd_hash(
    file_path: &PathBuf,
    hash_algorithm: HashAlgorithm,
    expected_hash: &str,
) -> Result<bool, DownloadError> {
    use sha1::Sha1;
    use sha2::{Digest, Sha256};
    use std::io::Read;

    let mut file = File::open(file_path)
        .map_err(|e| DownloadError::IoError(format!("Nelze otevřít soubor pro hash: {}", e)))?;
    let mut buffer = vec![0u8; 8192];

    let computed_hash = match hash_algorithm {
        HashAlgorithm::Sha1 => {
            let mut hasher = Sha1::new();
            loop {
                let bytes_read = file
                    .read(&mut buffer)
                    .map_err(|e| DownloadError::IoError(format!("Chyba čtení pro hash: {}", e)))?;
                if bytes_read == 0 {
                    break;
                }
                hasher.update(&buffer[..bytes_read]);
            }
            hex::encode(hasher.finalize())
        }
        HashAlgorithm::Sha256 => {
            let mut hasher = Sha256::new();
            loop {
                let bytes_read = file
                    .read(&mut buffer)
                    .map_err(|e| DownloadError::IoError(format!("Chyba čtení pro hash: {}", e)))?;
                if bytes_read == 0 {
                    break;
                }
                hasher.update(&buffer[..bytes_read]);
            }
            hex::encode(hasher.finalize())
        }
    };

    let expected_lower = expected_hash.to_lowercase();
    let computed_lower = computed_hash.to_lowercase();

    Ok(computed_lower == expected_lower)
}

/// Download the ISO file with progress reporting and cancellation support
pub async fn download_iso(
    client: Client,
    download_info: IsoDownloadInfo,
    progress_tx: mpsc::Sender<DownloadProgress>,
    mut cancel_rx: mpsc::Receiver<()>,
) -> Result<PathBuf, DownloadError> {
    let response = client.get(&download_info.url).send().await.map_err(|e| {
        DownloadError::NetworkError(format!("Stažení se nepodařilo spustit: {}", e))
    })?;

    if !response.status().is_success() {
        let status = response.status().as_u16();
        let text = response.text().await.unwrap_or_default();

        // Check for Microsoft blocking
        if status == 403
            || status == 429
            || text.to_lowercase().contains("blocked")
            || text.to_lowercase().contains("automated")
        {
            return Err(DownloadError::MicrosoftBlocked(
                "Microsoft blokuje automatizované stažení. Otevřete prosím stránku Microsoftu pro ruční stažení.".to_string()
            ));
        }

        return Err(DownloadError::HttpError(status, text));
    }

    let total_size = response.content_length();
    let mut downloaded: u64 = 0;
    let mut stream = response.bytes_stream();

    // Determine download directory (Downloads folder)
    let download_dir = dirs::download_dir().unwrap_or_else(|| PathBuf::from("."));
    let file_path = download_dir.join(&download_info.filename);

    // Create file
    let file = File::create(&file_path)
        .map_err(|e| DownloadError::IoError(format!("Nelze vytvořit soubor: {}", e)))?;
    let mut writer = BufWriter::new(file);

    let start_time = std::time::Instant::now();
    let mut last_report = start_time;

    while let Some(chunk_result) = stream.next().await {
        // Check for cancellation
        if cancel_rx.try_recv().is_ok() {
            let _ = std::fs::remove_file(&file_path);
            let _ = progress_tx.send(DownloadProgress {
                downloaded_bytes: downloaded,
                total_bytes: total_size,
                speed_bytes_per_sec: 0.0,
                percent: 0.0,
                cancelled: true,
                error: None,
                finished: false,
                file_path: None,
            });
            return Err(DownloadError::Cancelled);
        }

        let chunk = chunk_result
            .map_err(|e| DownloadError::NetworkError(format!("Chyba při čtení dat: {}", e)))?;
        writer
            .write_all(&chunk)
            .map_err(|e| DownloadError::IoError(format!("Chyba zápisu na disk: {}", e)))?;
        downloaded += chunk.len() as u64;

        // Report progress every ~200ms
        let now = std::time::Instant::now();
        if now.duration_since(last_report).as_millis() >= 200 {
            let elapsed = now.duration_since(start_time).as_secs_f64();
            let speed = if elapsed > 0.0 {
                downloaded as f64 / elapsed
            } else {
                0.0
            };
            let percent = if let Some(total) = total_size {
                if total > 0 {
                    (downloaded as f64 / total as f64) * 100.0
                } else {
                    0.0
                }
            } else {
                0.0
            };

            let _ = progress_tx.send(DownloadProgress {
                downloaded_bytes: downloaded,
                total_bytes: total_size,
                speed_bytes_per_sec: speed,
                percent,
                cancelled: false,
                error: None,
                finished: false,
                file_path: Some(file_path.clone()),
            });

            last_report = now;
        }
    }

    writer
        .flush()
        .map_err(|e| DownloadError::IoError(format!("Chyba při ukládání: {}", e)))?;
    drop(writer);

    // Final progress report
    let elapsed = start_time.elapsed().as_secs_f64();
    let speed = if elapsed > 0.0 {
        downloaded as f64 / elapsed
    } else {
        0.0
    };

    let _ = progress_tx.send(DownloadProgress {
        downloaded_bytes: downloaded,
        total_bytes: total_size,
        speed_bytes_per_sec: speed,
        percent: 100.0,
        cancelled: false,
        error: None,
        finished: true,
        file_path: Some(file_path.clone()),
    });

    Ok(file_path)
}

/// Fido-like fallback: získá přímý odkaz na Windows 11 ISO z Microsoft software-download stránky.
/// Externí helper běžící na pozadí, použitý když ESD katalog selže.
pub async fn fetch_iso_url_fallback(
    client: &Client,
    lang: DownloadLanguage,
) -> Result<String, DownloadError> {
    let lang_code = lang.microsoft_code(); // cs-cz / sk-sk / en-us
    let page_url = "https://www.microsoft.com/software-download/windows11";

    let response = client
        .get(page_url)
        .header("User-Agent", "NVA-OS-Builder/0.1 (+offline build tool)")
        .send()
        .await
        .map_err(|e| {
            DownloadError::NetworkError(format!("Nelze načíst stránku Microsoftu: {}", e))
        })?;

    let html = response
        .text()
        .await
        .map_err(|e| DownloadError::NetworkError(e.to_string()))?;

    // Hledej přímý odkaz na .iso obsahující jazykový kód
    for line in html.lines() {
        if line.contains(".iso") && (line.contains(lang_code) || line.contains("Win11")) {
            if let Some(start) = line.find("https://") {
                let end = line[start..]
                    .find('"')
                    .map(|i| start + i)
                    .unwrap_or(line.len());
                let url = &line[start..end];
                if url.to_lowercase().contains(".iso")
                    && (url.contains(lang_code) || url.contains("Win11"))
                {
                    return Ok(url.to_string());
                }
            }
        }
    }

    Err(DownloadError::NoMatchingEntry(format!(
        "Nepodařilo se najít přímý odkaz na ISO pro {} (Fido fallback selhal).",
        lang_code
    )))
}

/// Test function: verify we can get download info for cs-CZ without downloading the full ISO
pub async fn test_get_download_url_cs() -> Result<String, DownloadError> {
    let client = Client::builder()
        .user_agent("NVA-OS-Builder/0.1 (+offline build tool)")
        .timeout(Duration::from_secs(15))
        .build()
        .map_err(|e| DownloadError::NetworkError(format!("Nelze vytvořit HTTP klienta: {}", e)))?;

    let info = fetch_download_info(&client, DownloadLanguage::Czech).await?;
    Ok(info.url)
}

/// Test function: fetch ESD catalog and find cs-CZ entry (without downloading ESD)
pub async fn test_fetch_esd_catalog_cs() -> Result<EsdCatalogEntry, DownloadError> {
    let client = Client::builder()
        .user_agent("NVA-OS-Builder/0.1 (+offline build tool)")
        .timeout(Duration::from_secs(30))
        .build()
        .map_err(|e| DownloadError::NetworkError(format!("Nelze vytvořit HTTP klienta: {}", e)))?;

    let catalog = fetch_esd_catalog(&client).await?;
    let entry = find_esd_entry(&catalog, DownloadLanguage::Czech)?;
    Ok(entry.clone())
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn catalog_temp_directories_are_unique_and_cleaned_up() {
        let first = CatalogTempDir::new().expect("create first catalog temp directory");
        let second = CatalogTempDir::new().expect("create second catalog temp directory");

        assert_ne!(first.path(), second.path());
        let first_path = first.path().to_path_buf();
        let second_path = second.path().to_path_buf();
        assert!(first_path.is_dir());
        assert!(second_path.is_dir());

        drop(first);
        drop(second);
        assert!(!first_path.exists());
        assert!(!second_path.exists());
    }

    #[tokio::test]
    async fn test_download_language_codes() {
        assert_eq!(DownloadLanguage::Czech.code(), "cs");
        assert_eq!(DownloadLanguage::Czech.microsoft_code(), "cs-cz");
        assert_eq!(DownloadLanguage::Slovak.microsoft_code(), "sk-sk");
        assert_eq!(DownloadLanguage::English.microsoft_code(), "en-us");
    }

    #[tokio::test]
    async fn test_download_source_labels() {
        assert_eq!(DownloadSource::Iso.label(), "ISO (Multi-edition)");
        assert_eq!(
            DownloadSource::Esd.label(),
            "ESD (Media Creation Tool katalog)"
        );
    }

    #[tokio::test]
    #[ignore] // Run manually with: cargo test test_get_download_url_cs_integration -- --ignored --nocapture
    async fn test_get_download_url_cs_integration() {
        let client = Client::builder()
            .user_agent("NVA-OS-Builder/0.1 (+offline build tool)")
            .timeout(Duration::from_secs(30))
            .build()
            .expect("HTTP client");

        let info = fetch_download_info(&client, DownloadLanguage::Czech).await;
        match info {
            Ok(info) => {
                println!("SUCCESS! URL: {}", info.url);
                println!("Filename: {}", info.filename);
                assert!(info.url.contains("software-download.microsoft.com"));
                assert!(info.url.contains("Win11"));
                assert!(info.url.contains("cs-cz"));
            }
            Err(e) => {
                println!("ERROR (expected if Microsoft blocks): {}", e);
                assert!(
                    matches!(e, DownloadError::MicrosoftBlocked(_))
                        || matches!(e, DownloadError::HttpError(_, _))
                );
            }
        }
    }

    #[tokio::test]
    #[ignore] // Run manually with: cargo test test_fetch_esd_catalog_cs_integration -- --ignored --nocapture
    async fn test_fetch_esd_catalog_cs_integration() {
        let client = Client::builder()
            .user_agent("NVA-OS-Builder/0.1 (+offline build tool)")
            .timeout(Duration::from_secs(30))
            .build()
            .expect("HTTP client");

        let result = fetch_esd_catalog(&client).await;
        match result {
            Ok(catalog) => {
                println!("ESD Catalog loaded: {} entries", catalog.len());
                for entry in &catalog {
                    println!(
                        "  {} {} {} {} {} bytes {}:{}",
                        entry.product,
                        entry.version,
                        entry.language,
                        entry.edition,
                        entry.size_bytes,
                        entry.hash_algorithm.label(),
                        &entry.hash_value[..entry.hash_value.len().min(16)]
                    );
                }

                if let Ok(cs_entry) = find_esd_entry(&catalog, DownloadLanguage::Czech) {
                    println!(
                        "Found cs-CZ entry: {} {} {} bytes",
                        cs_entry.build, cs_entry.edition, cs_entry.size_bytes
                    );
                    println!(
                        "  ESD URL (truncated): {}...",
                        &cs_entry.esd_url[..cs_entry.esd_url.len().min(60)]
                    );
                    println!(
                        "  {}: {}",
                        cs_entry.hash_algorithm.label(),
                        cs_entry.hash_value
                    );
                    println!("  Filename: {}", cs_entry.filename);

                    // Verify Microsoft domain
                    assert!(
                        cs_entry.esd_url.contains("microsoft.com")
                            || cs_entry.esd_url.contains("windows.net")
                    );
                    assert!(!cs_entry.hash_value.is_empty());
                    assert!(cs_entry.size_bytes > 0);
                } else {
                    println!("cs-CZ entry not found in catalog");
                }
            }
            Err(e) => {
                println!(
                    "ERROR (expected if Microsoft blocks or catalog unavailable): {}",
                    e
                );
                assert!(
                    matches!(e, DownloadError::MicrosoftBlocked(_))
                        || matches!(e, DownloadError::HttpError(_, _))
                        || matches!(e, DownloadError::CatalogParseError(_))
                );
            }
        }
    }

    /// Integration test: download cs-CZ consumer x64 ESD and verify hashes
    #[tokio::test]
    #[ignore] // Run manually with: cargo test test_download_esd_cs_cz_integration -- --ignored --nocapture
    async fn test_download_esd_cs_cz_integration() {
        let client = Client::builder()
            .user_agent("NVA-OS-Builder/0.1 (+offline build tool)")
            .timeout(Duration::from_secs(600)) // 10 min timeout for download
            .build()
            .expect("HTTP client");

        // 1. Fetch catalog
        println!("1. Načítám ESD katalog z Microsoftu...");
        let catalog = match fetch_esd_catalog(&client).await {
            Ok(c) => {
                println!("   ✅ Katalog načten: {} položek", c.len());
                c
            }
            Err(e) => {
                println!("   ❌ Chyba při načítání katalogu: {}", e);
                panic!("Katalog fetch failed: {}", e);
            }
        };

        // 2. Find cs-CZ consumer x64 entry
        println!("\n2. Hledám cs-CZ consumer x64 položku...");
        let entry = match find_esd_entry(&catalog, DownloadLanguage::Czech) {
            Ok(e) => {
                println!("   ✅ Nalezena:");
                println!("      Build: {}", e.build);
                println!("      Edice: {}", e.edition);
                println!(
                    "      Velikost: {} bytes (~{:.2} GB)",
                    e.size_bytes,
                    e.size_bytes as f64 / (1024.0 * 1024.0 * 1024.0)
                );
                println!(
                    "      Hash algoritmus: {} ({})",
                    e.hash_algorithm.label(),
                    e.hash_value
                );
                println!("      Soubor: {}", e.filename);
                println!(
                    "      ESD URL: {}...",
                    &e.esd_url[..e.esd_url.len().min(80)]
                );
                e
            }
            Err(e) => {
                println!("   ❌ Položka nenalezena: {}", e);
                panic!("Entry not found: {}", e);
            }
        };

        // 3. Download ESD
        println!("\n3. Stahuji ESD soubor do Downloads...");
        let (progress_tx, mut progress_rx) = mpsc::channel::<DownloadProgress>(100);
        let (cancel_tx, cancel_rx) = mpsc::channel::<()>(1);

        let entry_clone = entry.clone();
        let client_clone = client.clone();
        let download_handle = tokio::spawn(async move {
            download_esd(client_clone, &entry_clone, progress_tx, cancel_rx).await
        });

        // Progress reporting
        let mut last_percent = 0.0;
        while let Some(progress) = progress_rx.recv().await {
            if progress.finished {
                println!("\n   ✅ Stažení dokončeno!");
                println!("      Staženo: {} bytes", progress.downloaded_bytes);
                if let Some(total) = progress.total_bytes {
                    println!("      Celkem: {} bytes", total);
                }
                if let Some(path) = &progress.file_path {
                    println!("      Uloženo: {}", path.display());
                }
                break;
            }
            if progress.cancelled {
                println!("\n   ❌ Stažení zrušeno");
                panic!("Download cancelled");
            }
            if let Some(e) = &progress.error {
                println!("\n   ❌ Chyba stažení: {}", e);
                panic!("Download error: {}", e);
            }
            if (progress.percent - last_percent).abs() >= 5.0 || progress.percent >= 100.0 {
                println!(
                    "   Progres: {:.1}% ({:.1} MB/s)",
                    progress.percent,
                    progress.speed_bytes_per_sec / (1024.0 * 1024.0)
                );
                last_percent = progress.percent;
            }
        }

        let file_path = match download_handle.await {
            Ok(Ok(path)) => path,
            Ok(Err(e)) => {
                println!("   ❌ Chyba stažení: {}", e);
                panic!("Download failed: {}", e);
            }
            Err(e) => {
                println!("   ❌ Task panicked: {}", e);
                panic!("Task panicked: {}", e);
            }
        };

        // 4. Verify SHA1 against catalog
        println!("\n4. Ověřuji SHA1 proti katalogu...");
        let sha1_ok = match verify_esd_hash(&file_path, HashAlgorithm::Sha1, &entry.hash_value) {
            Ok(ok) => ok,
            Err(e) => {
                println!("   ❌ Chyba při ověřování SHA1: {}", e);
                panic!("SHA1 verification error: {}", e);
            }
        };
        println!(
            "   SHA1 shoda: {}",
            if sha1_ok { "✅ ANO" } else { "❌ NE" }
        );

        // 5. Compute SHA256 for manifest
        println!("\n5. Počítám SHA256 pro manifest...");
        use sha2::{Digest, Sha256};
        use std::io::Read;
        let mut file = std::fs::File::open(&file_path).expect("open file");
        let mut buffer = vec![0u8; 8192];
        let mut hasher = Sha256::new();
        loop {
            let bytes_read = file.read(&mut buffer).expect("read file");
            if bytes_read == 0 {
                break;
            }
            hasher.update(&buffer[..bytes_read]);
        }
        let sha256 = hex::encode(hasher.finalize());
        println!("   SHA256: {}", sha256);

        // 6. Summary
        println!("\n=== SOUHRN ===");
        println!("Cesta: {}", file_path.display());
        println!(
            "Velikost: {} bytes ({:.2} GB)",
            entry.size_bytes,
            entry.size_bytes as f64 / (1024.0 * 1024.0 * 1024.0)
        );
        println!("Build: {}", entry.build);
        println!("SHA1 (katalog): {}", entry.hash_value);
        println!("SHA1 shoda: {}", if sha1_ok { "ANO" } else { "NE" });
        println!("SHA256 (manifest): {}", sha256);

        // Assertions
        assert!(sha1_ok, "SHA1 hash neodpovídá katalogu!");
        assert_eq!(
            std::fs::metadata(&file_path).expect("metadata").len(),
            entry.size_bytes
        );
        println!("\n✅ Všechny testy prošly!");
    }
}
