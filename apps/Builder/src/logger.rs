use chrono::Local;
use std::fs::{self, OpenOptions};
use std::io::Write;

/// Cesta k logu v AppData (LOCALAPPDATA/NØVA OS/builder.log).
pub fn log_path() -> std::path::PathBuf {
    let base = dirs::data_local_dir()
        .unwrap_or_else(|| std::path::PathBuf::from("."));
    base.join("NØVA OS").join("builder.log")
}

fn ensure_dir() {
    if let Some(parent) = log_path().parent() {
        let _ = fs::create_dir_all(parent);
    }
}

/// Zápis jednoho strukturovaného řádku. Selhání zápisu se tiše ignoruje.
pub fn log(
    level: &str,
    area: &str,
    action: &str,
    status: &str,
    duration_ms: Option<u128>,
    error: Option<&str>,
    progress: Option<f64>,
) {
    ensure_dir();
    let ts = Local::now().format("%Y-%m-%dT%H:%M:%S%.3f").to_string();
    let mut parts = vec![format!("[{}]", ts), format!("[{}]", level), format!("[{}]", area)];
    parts.push(format!("action={}", action));
    parts.push(format!("status={}", status));
    if let Some(d) = duration_ms {
        parts.push(format!("duration_ms={}", d));
    }
    if let Some(p) = progress {
        parts.push(format!("progress={:.1}%", p));
    }
    if let Some(e) = error {
        // Sanitize: nesmí obsahovat tokeny/hesla — jen zkrácený text
        let safe = e.chars().take(300).collect::<String>().replace('\n', " ");
        parts.push(format!("error={}", safe));
    }
    let line = parts.join(" ") + "\n";
    let path = log_path();
    if let Ok(mut f) = OpenOptions::new().create(true).append(true).open(&path) {
        let _ = f.write_all(line.as_bytes());
        let _ = f.flush();
    }
}

pub fn info(area: &str, action: &str, status: &str, duration_ms: Option<u128>, error: Option<&str>, progress: Option<f64>) {
    log("INFO", area, action, status, duration_ms, error, progress);
}
pub fn warn(area: &str, action: &str, status: &str, duration_ms: Option<u128>, error: Option<&str>, progress: Option<f64>) {
    log("WARN", area, action, status, duration_ms, error, progress);
}
pub fn error(area: &str, action: &str, status: &str, duration_ms: Option<u128>, error: Option<&str>, progress: Option<f64>) {
    log("ERROR", area, action, status, duration_ms, error, progress);
}