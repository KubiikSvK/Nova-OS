# WIZ-02 – ISO Inspection and Source Persistence

Status: IMPLEMENTATION AUDIT REQUIRED.

Reuse `WindowsImageInspector`; do not create a competing pipeline. Verify mount lifecycle, `sources/install.wim` or `sources/install.esd`, DISM indexes, editions/architecture, SHA-256, cleanup/unmount, timeout, cancellation and narrowly scoped UAC behavior.

Trust semantics:
- SHA-256 is a content fingerprint, not authenticity proof.
- `ChecksumCalculated` means only hash calculation.
- Structural validation must not be presented as Microsoft authenticity.
- Do not introduce a Microsoft checksum catalog unless separately specified.

Persist source path/type, selected image/index, index metadata and hash state. On restore, verify source existence and fingerprint; invalidate derived metadata if source changed. Handle unavailable files safely.

Acceptance: accurate metadata, invalid media blocked, stale state invalidated, cleanup attempted on success/failure/timeout/cancellation, persistence survives restart, tests cover restore/invalidation. Document UAC runtime checks not covered by unit tests.
