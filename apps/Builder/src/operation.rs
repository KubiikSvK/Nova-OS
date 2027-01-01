//! Operation state — základní stav dlouhých operací pro Builder Core.
//! Idle / Running / Succeeded / Failed / Cancelled + strukturovaná chyba.

use std::fmt;

#[derive(Clone, Copy, PartialEq, Eq)]
pub enum OperationStatus {
    Idle,
    Running,
    Succeeded,
    Failed,
    Cancelled,
}

impl OperationStatus {
    pub fn label(self) -> &'static str {
        match self {
            OperationStatus::Idle => "idle",
            OperationStatus::Running => "running",
            OperationStatus::Succeeded => "succeeded",
            OperationStatus::Failed => "failed",
            OperationStatus::Cancelled => "cancelled",
        }
    }
    pub fn is_terminal(self) -> bool {
        matches!(
            self,
            OperationStatus::Succeeded | OperationStatus::Failed | OperationStatus::Cancelled
        )
    }
}

#[derive(Clone, Debug)]
pub struct OperationError {
    pub code: String,
    pub message: String,
    pub detail: Option<String>,
}

impl OperationError {
    pub fn new(code: impl Into<String>, message: impl Into<String>) -> Self {
        Self {
            code: code.into(),
            message: message.into(),
            detail: None,
        }
    }
    pub fn with_detail(mut self, detail: impl Into<String>) -> Self {
        self.detail = Some(detail.into());
        self
    }
}

impl fmt::Display for OperationError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        write!(f, "[{}] {}", self.code, self.message)
    }
}

#[derive(Clone)]
pub struct OperationState {
    pub status: OperationStatus,
    pub progress_percent: Option<u8>,
    pub error: Option<OperationError>,
    pub started_at: Option<u64>,
    pub finished_at: Option<u64>,
    pub cancelled: bool,
}

impl OperationState {
    pub fn idle() -> Self {
        Self {
            status: OperationStatus::Idle,
            progress_percent: None,
            error: None,
            started_at: None,
            finished_at: None,
            cancelled: false,
        }
    }
    pub fn running() -> Self {
        Self {
            status: OperationStatus::Running,
            progress_percent: Some(0),
            error: None,
            started_at: Some(now_unix()),
            finished_at: None,
            cancelled: false,
        }
    }
    pub fn succeed() -> Self {
        Self {
            status: OperationStatus::Succeeded,
            progress_percent: Some(100),
            error: None,
            started_at: None,
            finished_at: Some(now_unix()),
            cancelled: false,
        }
    }
    pub fn fail(err: OperationError) -> Self {
        Self {
            status: OperationStatus::Failed,
            progress_percent: None,
            error: Some(err),
            started_at: None,
            finished_at: Some(now_unix()),
            cancelled: false,
        }
    }
    pub fn cancel() -> Self {
        Self {
            status: OperationStatus::Cancelled,
            progress_percent: None,
            error: None,
            started_at: None,
            finished_at: Some(now_unix()),
            cancelled: true,
        }
    }
    pub fn is_running(&self) -> bool {
        self.status == OperationStatus::Running
    }
    pub fn is_terminal(&self) -> bool {
        self.status.is_terminal()
    }
}

fn now_unix() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .map(|d| d.as_secs())
        .unwrap_or(0)
}
