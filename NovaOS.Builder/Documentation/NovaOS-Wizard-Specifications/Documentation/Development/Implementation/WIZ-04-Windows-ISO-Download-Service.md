# WIZ-04 – Windows ISO Download Service

Status: IN PROGRESS HISTORICALLY – VERIFY CURRENT REPOSITORY.

Implement an independent .NET downloader. Fido remains URL resolver only.

Expected contracts (adapt if equivalent types exist): WindowsIsoDownloadOptions, WindowsIsoDownloadProgress, WindowsIsoDownloadResult, IWindowsIsoDownloadService, WindowsIsoDownloadService.

HTTP:
- Use IHttpClientFactory/DI.
- Use `HttpCompletionOption.ResponseHeadersRead`.
- Stream to disk; never buffer full ISO in memory.
- Handle unknown Content-Length, HTTP errors and invalid URLs.
- Dispose resources and propagate CancellationToken.

Progress: actual bytes, total when known, percentage when known, speed, ETA and elapsed time. Unknown total means unknown percentage/ETA. No fabricated values, NaN, Infinity or negative values.

File safety:
- Unique temporary file in destination directory.
- Sanitize filename; do not trust remote Content-Disposition as final name.
- Prevent path traversal.
- Never overwrite silently.
- Use no-overwrite finalization.
- Verify expected length when known.
- Never expose incomplete data under final ISO name.
- Clean up only the operation's own temporary file.

Cancellation/failure must stop request/stream, dispose resources, clean partial file safely and return a distinct result. Preserve unrelated files.

Resume is disabled by default. Do not implement speculative Range support; safe restart is preferred.

Tests: success/exact content, progress, unknown length, HTTP failure, network interruption, cancellation, cleanup, destination protection, invalid URL/name, traversal and empty response.

Acceptance: independent of Fido, deterministic, safe against overwrite, ready for ViewModel integration.
