//! ISO servisní logika — read-only inspekce souboru .iso.
//! Detekce ISO9660 + Windows média, výpočet SHA-256, parsing adresářové struktury (setup.exe, sources/).

use sha2::{Digest, Sha256};
use std::collections::HashSet;
use std::fs;
use std::io::{Read, Seek, SeekFrom};
use std::path::PathBuf;

const SECTOR_SIZE: u64 = 2048;
const PVD_LBA: u64 = 16;

#[derive(Clone, Default)]
pub struct IsoInspection {
    pub sha256: Option<String>,
    pub is_windows_media: bool,
    pub has_setup_exe: bool,
    pub has_boot_wim: bool,
    pub has_install_wim: bool,
    pub has_install_esd: bool,
    pub parse_note: Option<String>,
    pub content_note: Option<String>,
}

#[derive(Clone, Default)]
struct DirEntry {
    name: String,
    is_dir: bool,
    lba: u64,
    data_len: u64,
}

fn read_sector(file: &mut fs::File, lba: u64) -> std::io::Result<Vec<u8>> {
    let mut buf = vec![0u8; SECTOR_SIZE as usize];
    file.seek(SeekFrom::Start(lba * SECTOR_SIZE))?;
    file.read_exact(&mut buf)?;
    Ok(buf)
}

fn parse_dir_records(buf: &[u8]) -> Vec<DirEntry> {
    let mut entries = Vec::new();
    let mut i = 0;
    while i + 33 <= buf.len() {
        let rec_len = buf[i] as usize;
        if rec_len == 0 {
            break;
        }
        if i + rec_len > buf.len() {
            break;
        }
        let flags = buf[i + 26];
        let is_dir = (flags & 0x01) != 0;
        let lba = u32::from_le_bytes([buf[i + 2], buf[i + 3], buf[i + 4], buf[i + 5]]) as u64;
        let data_len =
            u32::from_le_bytes([buf[i + 10], buf[i + 11], buf[i + 12], buf[i + 13]]) as u64;
        let name_len = buf[i + 32] as usize;
        let name_start = i + 33;
        let name_end = name_start + name_len;
        let name = if name_end <= i + rec_len {
            String::from_utf8_lossy(&buf[name_start..name_end])
                .trim()
                .to_string()
        } else {
            String::new()
        };
        if !name.is_empty() && name != "\0" && name != "\u{01}" {
            entries.push(DirEntry {
                name,
                is_dir,
                lba,
                data_len,
            });
        }
        i += rec_len;
    }
    entries
}

pub fn compute_inspection(path: &PathBuf) -> IsoInspection {
    let mut result = IsoInspection::default();
    let mut file = match fs::File::open(path) {
        Ok(f) => f,
        Err(_) => {
            result.parse_note = Some("Nelze otevřít soubor pro čtení.".to_string());
            return result;
        }
    };
    let mut buf = [0u8; 128];
    if file.seek(SeekFrom::Start(0x8000)).is_ok() && file.read_exact(&mut buf[..64]).is_ok() {
        if &buf[1..6] == b"CD001" {
            let system_id = String::from_utf8_lossy(&buf[8..40]).trim().to_string();
            let volume_id = String::from_utf8_lossy(&buf[40..72]).trim().to_string();
            let upper_volume = volume_id.to_ascii_uppercase();
            let looks_windows = system_id.eq_ignore_ascii_case("WINDOWS")
                || upper_volume.contains("WINDOWS")
                || upper_volume.contains("INSTALL")
                || upper_volume.starts_with("CCCOMA")
                || upper_volume.contains("_FRE_");
            result.is_windows_media = looks_windows;
            if !looks_windows {
                result.parse_note = Some(format!(
                    "ISO9660 médium detekováno, ale identifikátor ('{}' / '{}') neodpovídá Windows instalačnímu médiu.",
                    system_id, volume_id
                ));
            }

            // Parsovat adresářovou strukturu z kořenového adresáře (PVD, sektor 16)
            match read_sector(&mut file, PVD_LBA) {
                Ok(pvd) => {
                    let root_dir_lba = u32::from_le_bytes([
                        pvd[156 + 2],
                        pvd[156 + 3],
                        pvd[156 + 4],
                        pvd[156 + 5],
                    ]) as u64;
                    let root_data_len = u32::from_le_bytes([
                        pvd[156 + 10],
                        pvd[156 + 11],
                        pvd[156 + 12],
                        pvd[156 + 13],
                    ]) as u64;
                    let sectors_to_read = ((root_data_len + SECTOR_SIZE - 1) / SECTOR_SIZE).min(8);
                    let mut root_buf = Vec::new();
                    for s in 0..sectors_to_read {
                        match read_sector(&mut file, root_dir_lba + s as u64) {
                            Ok(sector) => root_buf.extend_from_slice(&sector),
                            Err(_) => break,
                        }
                    }
                    let root_entries = parse_dir_records(&root_buf);

                    let mut found_files: HashSet<String> = HashSet::new();
                    let mut sources_dir: Option<DirEntry> = None;

                    for entry in &root_entries {
                        let upper = entry.name.to_ascii_uppercase();
                        if upper == "SETUP.EXE" {
                            result.has_setup_exe = true;
                            found_files.insert("setup.exe".to_string());
                        }
                        if upper == "BOOT.WIM" {
                            result.has_boot_wim = true;
                            found_files.insert("boot.wim".to_string());
                        }
                        if upper == "INSTALL.WIM" {
                            result.has_install_wim = true;
                            found_files.insert("install.wim".to_string());
                        }
                        if upper == "INSTALL.ESD" {
                            result.has_install_esd = true;
                            found_files.insert("install.esd".to_string());
                        }
                        if entry.is_dir && upper == "SOURCES" {
                            sources_dir = Some(entry.clone());
                        }
                    }

                    // Parsovat složku sources/ pokud existuje
                    if let Some(sources) = sources_dir {
                        let sectors_to_read =
                            ((sources.data_len + SECTOR_SIZE - 1) / SECTOR_SIZE).min(16);
                        let mut sources_buf = Vec::new();
                        for s in 0..sectors_to_read {
                            match read_sector(&mut file, sources.lba + s as u64) {
                                Ok(sector) => sources_buf.extend_from_slice(&sector),
                                Err(_) => break,
                            }
                        }
                        let sources_entries = parse_dir_records(&sources_buf);
                        for entry in &sources_entries {
                            let upper = entry.name.to_ascii_uppercase();
                            if upper == "BOOT.WIM" {
                                result.has_boot_wim = true;
                                found_files.insert("sources/boot.wim".to_string());
                            }
                            if upper == "INSTALL.WIM" {
                                result.has_install_wim = true;
                                found_files.insert("sources/install.wim".to_string());
                            }
                            if upper == "INSTALL.ESD" {
                                result.has_install_esd = true;
                                found_files.insert("sources/install.esd".to_string());
                            }
                        }
                    }

                    if !found_files.is_empty() {
                        let mut files: Vec<_> = found_files.into_iter().collect();
                        files.sort();
                        result.content_note = Some(format!("Nalezeno: {}", files.join(", ")));
                    } else {
                        result.content_note =
                            Some("Žádné známé instalační soubory (setup.exe, boot.wim, install.wim/esd) nebyly nalezeny v kořeni nebo ve složce sources.".to_string());
                    }
                }
                Err(e) => {
                    result.content_note = Some(format!(
                        "Nelze přečíst primární volume descriptor pro adresářovou strukturu: {}",
                        e
                    ));
                }
            }
        } else {
            result.parse_note = Some("Primární volume descriptor neobsahuje podpis CD001 — soubor není platné ISO9660 médium.".to_string());
        }
    } else {
        result.parse_note =
            Some("Nelze přečíst primární volume descriptor (offset 0x8000).".to_string());
    }
    match compute_sha256(path) {
        Ok(digest) => result.sha256 = Some(digest),
        Err(e) => result.parse_note = Some(format!("SHA-256 nelze vypočítat: {}", e)),
    }
    result
}

pub fn compute_sha256(path: &PathBuf) -> std::io::Result<String> {
    let mut file = fs::File::open(path)?;
    let mut hasher = Sha256::new();
    let mut buf = [0u8; 64 * 1024];
    loop {
        let n = file.read(&mut buf)?;
        if n == 0 {
            break;
        }
        hasher.update(&buf[..n]);
    }
    Ok(hex::encode(hasher.finalize()))
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::hash_catalog::{
        HashCatalog, HashLanguage, HashStatus, now_unix, parse_catalog_hashes, verify_hash,
    };
    use crate::manifest::BuildManifest;
    use std::collections::HashMap;

    #[test]
    fn inspects_windows_iso_content() {
        let path =
            PathBuf::from("C:/Users/jvane/Downloads/Windows11_Client_x64_cs-cz_26300_9457.iso");
        let insp = compute_inspection(&path);
        assert!(
            insp.is_windows_media,
            "Windows ISO should be detected as Windows media"
        );
        assert!(insp.sha256.is_some(), "SHA-256 should be computed");
        assert_eq!(
            insp.sha256.as_deref(),
            Some("9c616600b6845dbd24eb705e35d0eec4311d0f6a88a35cb2b134fa487244796a")
        );
        println!("WINDOWS ISO content_note: {:?}", insp.content_note);
    }

    #[test]
    fn rejects_linux_mint_iso() {
        let path = PathBuf::from("C:/Users/jvane/Downloads/linuxmint-27-cinnamon-64bit.iso");
        let insp = compute_inspection(&path);
        assert!(
            !insp.is_windows_media,
            "Linux Mint should NOT be detected as Windows media"
        );
        println!("LINUX MINT ISO content_note: {:?}", insp.content_note);
    }
}
