# WIZ-03 – Fido URL Resolution

Status: REPORTED APPROVED/CLOSED. Reopen only for a concrete defect.

Fido resolves Microsoft download URLs; it does not download ISO files. Keep `IFidoProvider`/`FidoProvider` independent from the downloader.

Preserve pinned upstream version/commit and license attribution. Invoke only URL-resolution CLI mode; never browser GUI or Fido BITS/download behavior. Capture stdout/stderr safely, accept exactly one full-line HTTP(S) URL, reject empty/malformed/multiple outputs, handle missing script/PowerShell, timeout and cancellation, and maintain clear process lifecycle ownership.

Tests must be deterministic and not require live Microsoft endpoints. Do not refactor this phase without a concrete integration blocker.
