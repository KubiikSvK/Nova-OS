// Diagnostics provider - event logs, reliability, performance, export (read-only)

use serde::{Deserialize, Serialize};
use std::process::Command;
use std::os::windows::process::CommandExt;
use chrono::{DateTime, Local, TimeZone};

const CREATE_NO_WINDOW: u32 = 0x08000000;

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct EventLogEntry {
    pub time_created: String,
    pub level: String,
    pub source: String,
    pub event_id: u32,
    pub message: String,
    pub category: String,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct ReliabilityRecord {
    pub date: String,
    pub stability_index: f32,
    pub events: Vec<ReliabilityEvent>,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct ReliabilityEvent {
    pub time: String,
    pub type_: String, // "Application", "Windows", "Misc"
    pub summary: String,
    pub description: String,
    pub path: String,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct PerformanceCounter {
    pub name: String,
    pub value: f64,
    pub unit: String,
    pub category: String,
}

#[derive(Debug, Clone, Serialize, Deserialize, Default)]
pub struct SystemHealthReport {
    pub generated_at: String,
    pub overall_health: String,
    pub critical_issues: Vec<HealthIssue>,
    pub warnings: Vec<HealthIssue>,
    pub info: Vec<HealthIssue>,
}

#[derive(Debug, Clone, Serialize, Deserialize, Default)]
pub struct HealthIssue {
    pub title: String,
    pub description: String,
    pub severity: String, // "Critical", "Warning", "Info"
    pub category: String,
    pub recommendation: String,
}

pub async fn fetch_event_logs(log_name: &str, max_entries: usize) -> Result<Vec<EventLogEntry>, String> {
    let mut entries = Vec::new();

    let ps_script = format!(
        r#"
        Get-WinEvent -LogName "{}" -MaxEvents {} -ErrorAction SilentlyContinue |
        Select-Object TimeCreated, LevelDisplayName, ProviderName, Id, Message, TaskDisplayName |
        ConvertTo-Json -Depth 3
        "#,
        log_name, max_entries
    );

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", &ps_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    let items = if json.is_array() { json.as_array().unwrap() } else { &vec![json] };
                    for item in items {
                        entries.push(EventLogEntry {
                            time_created: item.get("TimeCreated").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            level: item.get("LevelDisplayName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            source: item.get("ProviderName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            event_id: item.get("Id").and_then(|v| v.as_u64()).unwrap_or(0) as u32,
                            message: item.get("Message").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            category: item.get("TaskDisplayName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                        });
                    }
                }
            }
        }
    }

    Ok(entries)
}

pub async fn fetch_system_logs(max_entries: usize) -> Result<Vec<EventLogEntry>, String> {
    fetch_event_logs("System", max_entries).await
}

pub async fn fetch_application_logs(max_entries: usize) -> Result<Vec<EventLogEntry>, String> {
    fetch_event_logs("Application", max_entries).await
}

pub async fn fetch_reliability_history() -> Result<Vec<ReliabilityRecord>, String> {
    let mut records = Vec::new();

    let ps_script = r#"
        $rac = Get-CimInstance -Namespace root\wmi -ClassName ReliabilityMonitor
        $results = @()
        foreach ($r in $rac) {
            $events = @()
            if ($r.ReliabilityEvents) {
                foreach ($e in $r.ReliabilityEvents) {
                    $events += @{
                        Time = $e.Time
                        Type = $e.Type
                        Summary = $e.Summary
                        Description = $e.Description
                        Path = $e.Path
                    }
                }
            }
            $results += @{
                Date = $r.Date
                StabilityIndex = $r.StabilityIndex
                Events = $events
            }
        }
        $results | ConvertTo-Json -Depth 4
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", ps_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    let items = if json.is_array() { json.as_array().unwrap() } else { &vec![json] };
                    for item in items {
                        let events = item.get("Events").and_then(|v| v.as_array())
                            .map(|arr| arr.iter().filter_map(|v| {
                                v.as_object().map(|obj| ReliabilityEvent {
                                    time: obj.get("Time").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                    type_: obj.get("Type").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                    summary: obj.get("Summary").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                    description: obj.get("Description").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                    path: obj.get("Path").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                                })
                            }).collect())
                            .unwrap_or_default();

                        records.push(ReliabilityRecord {
                            date: item.get("Date").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            stability_index: item.get("StabilityIndex").and_then(|v| v.as_f64()).unwrap_or(10.0) as f32,
                            events,
                        });
                    }
                }
            }
        }
    }

    Ok(records)
}

pub async fn fetch_performance_counters() -> Result<Vec<PerformanceCounter>, String> {
    let mut counters = Vec::new();

    let ps_script = r#"
        $counters = @(
            @{Name="Processor Time"; Category="Processor"; Counter="% Processor Time"; Instance="_Total"},
            @{Name="Available Memory"; Category="Memory"; Counter="Available MBytes"; Instance=""},
            @{Name="Pages/sec"; Category="Memory"; Counter="Pages/sec"; Instance=""},
            @{Name="Disk Read Bytes/sec"; Category="PhysicalDisk"; Counter="Disk Read Bytes/sec"; Instance="_Total"},
            @{Name="Disk Write Bytes/sec"; Category="PhysicalDisk"; Counter="Disk Write Bytes/sec"; Instance="_Total"},
            @{Name="Network Received"; Category="Network Interface"; Counter="Bytes Received/sec"; Instance=""},
            @{Name="Network Sent"; Category="Network Interface"; Counter="Bytes Sent/sec"; Instance=""},
            @{Name="System Uptime"; Category="System"; Counter="System Up Time"; Instance=""}
        )
        $results = @()
        foreach ($c in $counters) {
            try {
                $counter = Get-Counter -Counter "\$($c.Category)($($c.Instance))\\$($c.Counter)" -SampleInterval 1 -MaxSamples 1 -ErrorAction Stop
                $value = $counter.CounterSamples[0].CookedValue
                $results += @{
                    Name = $c.Name
                    Value = $value
                    Unit = switch ($c.Counter) {
                        "% Processor Time" { "%" }
                        "Available MBytes" { "MB" }
                        "Pages/sec" { "/sec" }
                        "Disk Read Bytes/sec" { "B/s" }
                        "Disk Write Bytes/sec" { "B/s" }
                        "Bytes Received/sec" { "B/s" }
                        "Bytes Sent/sec" { "B/s" }
                        "System Up Time" { "s" }
                        default { "" }
                    }
                    Category = $c.Category
                }
            } catch {
                $results += @{
                    Name = $c.Name
                    Value = 0
                    Unit = ""
                    Category = $c.Category
                }
            }
        }
        $results | ConvertTo-Json -Depth 3
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", ps_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    let items = if json.is_array() { json.as_array().unwrap() } else { &vec![json] };
                    for item in items {
                        counters.push(PerformanceCounter {
                            name: item.get("Name").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            value: item.get("Value").and_then(|v| v.as_f64()).unwrap_or(0.0),
                            unit: item.get("Unit").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            category: item.get("Category").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                        });
                    }
                }
            }
        }
    }

    Ok(counters)
}

pub async fn generate_health_report() -> Result<SystemHealthReport, String> {
    let mut critical = Vec::new();
    let mut warnings = Vec::new();
    let mut info = Vec::new();

    // Check Windows Update
    let wu_script = r#"
        $session = New-Object -ComObject Microsoft.Update.Session
        $searcher = $session.CreateUpdateSearcher()
        $result = $searcher.Search("IsInstalled=0 and Type='Software'")
        $result.Updates.Count
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", wu_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(count) = text.trim().parse::<u32>() {
                    if count > 0 {
                        warnings.push(HealthIssue {
                            title: "Dostupné aktualizace Windows".to_string(),
                            description: format!("Systém má {} čekajících aktualizací", count),
                            severity: "Warning".to_string(),
                            category: "Windows Update".to_string(),
                            recommendation: "Nainstalujte aktualizace v Nastavení > Windows Update".to_string(),
                        });
                    } else {
                        info.push(HealthIssue {
                            title: "Systém je aktuální".to_string(),
                            description: "Žádné čekající aktualizace".to_string(),
                            severity: "Info".to_string(),
                            category: "Windows Update".to_string(),
                            recommendation: "Pravidelně kontrolujte aktualizace".to_string(),
                        });
                    }
                }
            }
        }
    }

    // Check disk space
    let disk_script = r#"
        Get-CimInstance Win32_LogicalDisk -Filter "DriveType=3" |
        Select-Object DeviceID, Size, FreeSpace |
        ForEach-Object {
            $pct = [math]::Round(($_.FreeSpace / $_.Size) * 100, 1)
            @{Drive=$_.DeviceID; FreePct=$pct; FreeGB=[math]::Round($_.FreeSpace/1GB,1); TotalGB=[math]::Round($_.Size/1GB,1)}
        } | ConvertTo-Json
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", disk_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    let items = if json.is_array() { json.as_array().unwrap() } else { &vec![json] };
                    for item in items {
                        let free_pct = item.get("FreePct").and_then(|v| v.as_f64()).unwrap_or(100.0);
                        let drive = item.get("Drive").and_then(|v| v.as_str()).unwrap_or("");
                        if free_pct < 10.0 {
                            critical.push(HealthIssue {
                                title: format!("Kritické místo na disku {}", drive),
                                description: format!("Zbývá jen {:.1}% volného místa", free_pct),
                                severity: "Critical".to_string(),
                                category: "Storage".to_string(),
                                recommendation: "Uvolněte místo nebo přidejte úložiště".to_string(),
                            });
                        } else if free_pct < 20.0 {
                            warnings.push(HealthIssue {
                                title: format!("Málo místa na disku {}", drive),
                                description: format!("Zbývá {:.1}% volného místa", free_pct),
                                severity: "Warning".to_string(),
                                category: "Storage".to_string(),
                                recommendation: "Zvažte čištění disku".to_string(),
                            });
                        } else {
                            info.push(HealthIssue {
                                title: format!("Disk {} OK", drive),
                                description: format!("{:.1}% volného místa", free_pct),
                                severity: "Info".to_string(),
                                category: "Storage".to_string(),
                                recommendation: "".to_string(),
                            });
                        }
                    }
                }
            }
        }
    }

    // Check Defender status
    let defender_script = r#"
        try {
            $defender = Get-MpComputerStatus -ErrorAction Stop
            @{
                RealTimeEnabled = $defender.RealTimeProtectionEnabled
                AMServiceEnabled = $defender.AMServiceEnabled
                AntispywareEnabled = $defender.AntispywareEnabled
                LastScan = $defender.LastFullScanSource
                LastQuickScan = $defender.LastQuickScanSource
            } | ConvertTo-Json
        } catch {
            @{Error = $_.Exception.Message} | ConvertTo-Json
        }
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", defender_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    if json.get("Error").is_none() {
                        let rt = json.get("RealTimeEnabled").and_then(|v| v.as_bool()).unwrap_or(false);
                        if !rt {
                            critical.push(HealthIssue {
                                title: "Windows Defender: Reálná ochrana vypnutá".to_string(),
                                description: "Reálná ochrana není aktivní".to_string(),
                                severity: "Critical".to_string(),
                                category: "Security".to_string(),
                                recommendation: "Zapněte reálnou ochranu v Bezpečnost Windows".to_string(),
                            });
                        } else {
                            info.push(HealthIssue {
                                title: "Windows Defender: Reálná ochrana aktivní".to_string(),
                                description: "Systém je chráněn v reálném čase".to_string(),
                                severity: "Info".to_string(),
                                category: "Security".to_string(),
                                recommendation: "".to_string(),
                            });
                        }
                    }
                }
            }
        }
    }

    // Check for pending reboot
    let reboot_script = r#"
        $pending = (Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending" -ErrorAction SilentlyContinue) -ne $null
        $pending2 = (Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired" -ErrorAction SilentlyContinue) -ne $null
        @{Pending = ($pending -or $pending2)} | ConvertTo-Json
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", reboot_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    if json.get("Pending").and_then(|v| v.as_bool()).unwrap_or(false) {
                        warnings.push(HealthIssue {
                            title: "Vyžadován restart systému".to_string(),
                            description: "Systém vyžaduje restart pro dokončení aktualizací nebo změn".to_string(),
                            severity: "Warning".to_string(),
                            category: "System".to_string(),
                            recommendation: "Restartujte počítač co nejdříve".to_string(),
                        });
                    }
                }
            }
        }
    }

    // Overall health
    let overall = if !critical.is_empty() { "Critical" } else if !warnings.is_empty() { "Warning" } else { "Healthy" };

    Ok(SystemHealthReport {
        generated_at: Local::now().format("%Y-%m-%d %H:%M:%S").to_string(),
        overall_health: overall.to_string(),
        critical_issues: critical,
        warnings,
        info,
    })
}

pub async fn export_diagnostics_json() -> Result<String, String> {
    let system_logs = fetch_system_logs(50).await.unwrap_or_default();
    let app_logs = fetch_application_logs(50).await.unwrap_or_default();
    let reliability = fetch_reliability_history().await.unwrap_or_default();
    let perf = fetch_performance_counters().await.unwrap_or_default();
    let health = generate_health_report().await.unwrap_or_default();

    let export = serde_json::json!({
        "generated_at": Local::now().format("%Y-%m-%d %H:%M:%S").to_string(),
        "system_logs": system_logs,
        "application_logs": app_logs,
        "reliability_history": reliability,
        "performance_counters": perf,
        "health_report": health,
    });

    Ok(serde_json::to_string_pretty(&export).unwrap_or_default())
}