# WIZ-01 – Windows Source Selection

Status: IMPLEMENTATION AUDIT REQUIRED.

Support local ISO selection and official Microsoft download flow (Fido resolves URL; Nova OS downloads). Fido is not a downloader.

Inspect existing UI and preserve correct functionality. User can browse local ISO, choose supported release/edition/language/architecture for online flow, see source origin, cancel operations and continue only after validation.

All sources use the same existing `WindowsImageInspector`. Do not create a second validation pipeline.

Persist source path/type and selected image/index at project scope. Restore valid selections across navigation. Detect missing/changed files. Clear stale editions, hashes and metadata after invalidation.

Display source, source type, architecture, build/version, editions, SHA-256 if calculated and structural validation. SHA-256 is a fingerprint, not proof of authenticity. `ChecksumCalculated` means only that a hash was calculated.

Acceptance: local/downloaded sources share inspection; invalid media cannot proceed; state survives navigation; changed/missing source invalidates stale state; cancellation cannot leave false success; UI is localized; tests cover selection, restore and invalidation.
