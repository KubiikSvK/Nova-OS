// Window control provider - window management, clicking, automation (read-only inspection)

use serde::{Deserialize, Serialize};
use std::process::Command;
use std::os::windows::process::CommandExt;
use winapi::um::winuser::*;
use winapi::um::libloaderapi::GetModuleHandleW;
use winapi::shared::windef::*;
use winapi::shared::minwindef::*;
use std::ptr;

const CREATE_NO_WINDOW: u32 = 0x08000000;

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct WindowInfo {
    pub hwnd: u64,
    pub title: String,
    pub class_name: String,
    pub process_id: u32,
    pub process_name: String,
    pub rect: WindowRect,
    pub is_visible: bool,
    pub is_minimized: bool,
    pub is_maximized: bool,
    pub z_order: i32,
    pub style: u32,
    pub ex_style: u32,
    pub owner_hwnd: u64,
    pub thread_id: u32,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct WindowRect {
    pub left: i32,
    pub top: i32,
    pub right: i32,
    pub bottom: i32,
    pub width: i32,
    pub height: i32,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct WindowTreeNode {
    pub window: WindowInfo,
    pub children: Vec<WindowTreeNode>,
}

pub async fn fetch_all_windows() -> Result<Vec<WindowInfo>, String> {
    let ps_script = r#"
        Add-Type @"
        using System;
        using System.Runtime.InteropServices;
        using System.Text;
        public class Win32 {
            [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
            [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
            [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr hWnd);
            [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
            [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
            [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
            [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hWnd);
            [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);
            [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
            [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr hWnd, uint gaFlags);
            [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
            [DllImport("user32.dll")] public static extern long GetWindowLong(IntPtr hWnd, int nIndex);
            [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);
            public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
            [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
            public const uint GW_HWNDNEXT = 2;
            public const uint GA_ROOT = 2;
            public const int GWL_STYLE = -16;
            public const int GWL_EXSTYLE = -20;
        }
"@
        $windows = @()
        $proc = @{}
        Get-CimInstance Win32_Process | ForEach-Object { $proc[$_.ProcessId] = $_.Name }

        $callback = [Win32+EnumWindowsProc] {
            param($hWnd, $lParam)
            $len = [Win32]::GetWindowTextLength($hWnd)
            if ($len -gt 0) {
                $sb = New-Object System.Text.StringBuilder($len + 1)
                [Win32]::GetWindowText($hWnd, $sb, $sb.Capacity) | Out-Null
                $title = $sb.ToString()

                $classSb = New-Object System.Text.StringBuilder(256)
                [Win32]::GetClassName($hWnd, $classSb, $classSb.Capacity) | Out-Null
                $className = $classSb.ToString()

                $rect = New-Object Win32+RECT
                [Win32]::GetWindowRect($hWnd, [ref]$rect) | Out-Null

                $visible = [Win32]::IsWindowVisible($hWnd)
                $minimized = [Win32]::IsIconic($hWnd)
                $maximized = [Win32]::IsZoomed($hWnd)

                $pid = 0
                [Win32]::GetWindowThreadProcessId($hWnd, [ref]$pid) | Out-Null
                $procName = if ($proc.ContainsKey($pid)) { $proc[$pid] } else { "" }

                $style = [Win32]::GetWindowLong($hWnd, [Win32]::GWL_STYLE)
                $exStyle = [Win32]::GetWindowLong($hWnd, [Win32]::GWL_EXSTYLE)

                $owner = [Win32]::GetAncestor($hWnd, [Win32]::GA_ROOT)
                $ownerPtr = $owner.ToInt64()

                $threadId = [Win32]::GetWindowThreadProcessId($hWnd, [ref]$pid)

                $hwndPtr = $hWnd.ToInt64()

                $win = @{
                    Hwnd = $hwndPtr
                    Title = $title
                    ClassName = $className
                    ProcessId = $pid
                    ProcessName = $procName
                    Left = $rect.Left
                    Top = $rect.Top
                    Right = $rect.Right
                    Bottom = $rect.Bottom
                    Width = $rect.Right - $rect.Left
                    Height = $rect.Bottom - $rect.Top
                    IsVisible = $visible
                    IsMinimized = $minimized
                    IsMaximized = $maximized
                    Style = $style
                    ExStyle = $exStyle
                    OwnerHwnd = $ownerPtr
                    ThreadId = $threadId
                }
                $global:windows += $win
            }
            return $true
        }
        [Win32]::EnumWindows($callback, [IntPtr]::Zero) | Out-Null
        $global:windows | ConvertTo-Json -Depth 3
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", ps_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    let mut windows = Vec::new();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    let items = if json.is_array() { json.as_array().unwrap() } else { &vec![json] };
                    for (i, item) in items.iter().enumerate() {
                        windows.push(WindowInfo {
                            hwnd: item.get("Hwnd").and_then(|v| v.as_u64()).unwrap_or(0),
                            title: item.get("Title").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            class_name: item.get("ClassName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            process_id: item.get("ProcessId").and_then(|v| v.as_u64()).unwrap_or(0) as u32,
                            process_name: item.get("ProcessName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                            rect: WindowRect {
                                left: item.get("Left").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                                top: item.get("Top").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                                right: item.get("Right").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                                bottom: item.get("Bottom").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                                width: item.get("Width").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                                height: item.get("Height").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                            },
                            is_visible: item.get("IsVisible").and_then(|v| v.as_bool()).unwrap_or(false),
                            is_minimized: item.get("IsMinimized").and_then(|v| v.as_bool()).unwrap_or(false),
                            is_maximized: item.get("IsMaximized").and_then(|v| v.as_bool()).unwrap_or(false),
                            z_order: i as i32,
                            style: item.get("Style").and_then(|v| v.as_i64()).unwrap_or(0) as u32,
                            ex_style: item.get("ExStyle").and_then(|v| v.as_i64()).unwrap_or(0) as u32,
                            owner_hwnd: item.get("OwnerHwnd").and_then(|v| v.as_u64()).unwrap_or(0),
                            thread_id: item.get("ThreadId").and_then(|v| v.as_u64()).unwrap_or(0) as u32,
                        });
                    }
                }
            }
        }
    }

    Ok(windows)
}

pub async fn fetch_window_tree() -> Result<Vec<WindowTreeNode>, String> {
    let windows = fetch_all_windows().await?;

    // Build tree based on owner/parent relationships
    let mut window_map: std::collections::HashMap<u64, WindowInfo> = windows.iter().map(|w| (w.hwnd, w.clone())).collect();
    let mut children_map: std::collections::HashMap<u64, Vec<u64>> = std::collections::HashMap::new();

    for window in &windows {
        if window.owner_hwnd != 0 && window.owner_hwnd != window.hwnd {
            children_map.entry(window.owner_hwnd).or_default().push(window.hwnd);
        }
    }

    fn build_tree(
        hwnd: u64,
        window_map: &std::collections::HashMap<u64, WindowInfo>,
        children_map: &std::collections::HashMap<u64, Vec<u64>>,
    ) -> WindowTreeNode {
        let window = window_map.get(&hwnd).cloned().unwrap();
        let children = children_map.get(&hwnd).cloned().unwrap_or_default()
            .into_iter()
            .map(|child_hwnd| build_tree(child_hwnd, window_map, children_map))
            .collect();
        WindowTreeNode { window, children }
    }

    // Find root windows (no owner or owner not in list)
    let mut roots = Vec::new();
    for window in &windows {
        if window.owner_hwnd == 0 || !window_map.contains_key(&window.owner_hwnd) {
            roots.push(build_tree(window.hwnd, &window_map, &children_map));
        }
    }

    Ok(roots)
}

pub async fn find_window_by_title(title_substring: &str) -> Result<Option<WindowInfo>, String> {
    let windows = fetch_all_windows().await?;
    Ok(windows.into_iter().find(|w| w.title.to_lowercase().contains(&title_substring.to_lowercase())))
}

pub async fn find_window_by_class(class_name: &str) -> Result<Vec<WindowInfo>, String> {
    let windows = fetch_all_windows().await?;
    Ok(windows.into_iter().filter(|w| w.class_name.eq_ignore_ascii_case(class_name)).collect())
}

pub async fn get_foreground_window() -> Result<Option<WindowInfo>, String> {
    let ps_script = r#"
        Add-Type @"
        using System;
        using System.Runtime.InteropServices;
        public class Win32 {
            [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
            [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);
            [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr hWnd);
            [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
            [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
            [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
            [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hWnd);
            [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
            [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);
            [DllImport("user32.dll")] public static extern long GetWindowLong(IntPtr hWnd, int nIndex);
            public const int GWL_STYLE = -16;
            public const int GWL_EXSTYLE = -20;
            [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
        }
"@
        $hWnd = [Win32]::GetForegroundWindow()
        if ($hWnd -ne [IntPtr]::Zero) {
            $len = [Win32]::GetWindowTextLength($hWnd)
            $sb = New-Object System.Text.StringBuilder($len + 1)
            [Win32]::GetWindowText($hWnd, $sb, $sb.Capacity) | Out-Null
            $title = $sb.ToString()

            $classSb = New-Object System.Text.StringBuilder(256)
            [Win32]::GetClassName($hWnd, $classSb, $classSb.Capacity) | Out-Null
            $className = $classSb.ToString()

            $rect = New-Object Win32+RECT
            [Win32]::GetWindowRect($hWnd, [ref]$rect) | Out-Null

            $visible = [Win32]::IsWindowVisible($hWnd)
            $minimized = [Win32]::IsIconic($hWnd)
            $maximized = [Win32]::IsZoomed($hWnd)

            $pid = 0
            [Win32]::GetWindowThreadProcessId($hWnd, [ref]$pid) | Out-Null

            $style = [Win32]::GetWindowLong($hWnd, [Win32]::GWL_STYLE)
            $exStyle = [Win32]::GetWindowLong($hWnd, [Win32]::GWL_EXSTYLE)

            @{
                Hwnd = $hWnd.ToInt64()
                Title = $title
                ClassName = $className
                ProcessId = $pid
                Left = $rect.Left
                Top = $rect.Top
                Right = $rect.Right
                Bottom = $rect.Bottom
                Width = $rect.Right - $rect.Left
                Height = $rect.Bottom - $rect.Top
                IsVisible = $visible
                IsMinimized = $minimized
                IsMaximized = $maximized
                Style = $style
                ExStyle = $exStyle
            } | ConvertTo-Json
        }
    "#;

    let output = Command::new("powershell")
        .args(["-NoProfile", "-Command", ps_script])
        .creation_flags(CREATE_NO_WINDOW)
        .output();

    if let Ok(output) = output {
        if output.status.success() {
            if let Ok(text) = String::from_utf8(output.stdout) {
                if let Ok(json) = serde_json::from_str::<serde_json::Value>(&text) {
                    return Ok(Some(WindowInfo {
                        hwnd: json.get("Hwnd").and_then(|v| v.as_u64()).unwrap_or(0),
                        title: json.get("Title").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                        class_name: json.get("ClassName").and_then(|v| v.as_str()).unwrap_or("").to_string(),
                        process_id: json.get("ProcessId").and_then(|v| v.as_u64()).unwrap_or(0) as u32,
                        process_name: "".to_string(),
                        rect: WindowRect {
                            left: json.get("Left").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                            top: json.get("Top").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                            right: json.get("Right").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                            bottom: json.get("Bottom").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                            width: json.get("Width").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                            height: json.get("Height").and_then(|v| v.as_i64()).unwrap_or(0) as i32,
                        },
                        is_visible: json.get("IsVisible").and_then(|v| v.as_bool()).unwrap_or(false),
                        is_minimized: json.get("IsMinimized").and_then(|v| v.as_bool()).unwrap_or(false),
                        is_maximized: json.get("IsMaximized").and_then(|v| v.as_bool()).unwrap_or(false),
                        z_order: 0,
                        style: json.get("Style").and_then(|v| v.as_i64()).unwrap_or(0) as u32,
                        ex_style: json.get("ExStyle").and_then(|v| v.as_i64()).unwrap_or(0) as u32,
                        owner_hwnd: 0,
                        thread_id: 0,
                    }));
                }
            }
        }
    }

    Ok(None)
}