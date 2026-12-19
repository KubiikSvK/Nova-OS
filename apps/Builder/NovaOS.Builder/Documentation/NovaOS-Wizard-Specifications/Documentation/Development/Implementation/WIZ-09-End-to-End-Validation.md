# WIZ-09 – End-to-End Validation and Hardening

Status: NOT VERIFIED.

Validate the complete wizard.

Scenarios:
- Local ISO: select → inspect → edition → configure → build → verify output → complete.
- Official download: Fido URL resolution → Nova OS download → real progress → inspect → configure → build → verify → complete.
- Invalid source: invalid/corrupt/truncated/missing/changed ISO.
- Network: DNS/network failure, HTTP error, interrupted transfer, cancellation, unknown content length.
- Navigation/persistence: forward/back, navigate away during operation, close/reopen, restart, restore and invalidate stale state.
- Build failures: invalid config, missing component, process failure, timeout, cancellation, disk-space constraints where safely testable, output conflict.

Runtime-only checks include UAC, actual ISO mounting, DISM, WinUI lifecycle and live download integration. Mark each Passed / Failed / Not run / Not applicable. Never claim unrun tests passed.

Acceptance: critical happy paths pass, failure paths leave consistent state, no known data-loss/overwrite defects, no blocking navigation/lifecycle issues, localization complete, builds/tests pass and remaining risks documented.
