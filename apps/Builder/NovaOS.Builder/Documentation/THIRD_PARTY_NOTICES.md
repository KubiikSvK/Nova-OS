# Third-Party Notices

## Fido

- Project: Fido (ISO Downloader for Microsoft Windows and UEFI Shell)
- Author: Pete Batard <pete@akeo.ie>
- Source: https://github.com/pbatard/Fido
- Version: 1.72
- Commit: 266084e3765ab8bf96767bd55c51b0ee70934551
- License: GNU General Public License v3.0 (GPL-3.0)
- Usage in NØVA OS: Used strictly as a URL resolver via `-GetUrl`. Fido's
  internal BITS downloader is never invoked. The script is executed in a
  separate PowerShell process and only its stdout URL is consumed.
- GPL-3.0 obligations: The Fido.ps1 script is distributed verbatim and its
  copyright/license header is preserved. Derivative works that incorporate
  Fido must comply with GPL-3.0 terms. NØVA OS links to Fido only as an
  external process and does not statically link Fido code.
