# Security, Integrity and Trust Model

## 1. Security objectives

NØVA OS Builder processes operating-system installation media and launches privileged Windows servicing tools. Its security model must prioritize:

- integrity of the downloaded and selected source;
- immutability of user-owned source files;
- path and file-operation safety;
- controlled external process execution;
- preservation of Windows security and servicing components;
- honest reporting of verification and build status;
- recoverable cleanup of mounted images and temporary data.

## 2. Trust boundaries

| Boundary | Input / actor | Required control |
|---|---|---|
| Microsoft download endpoints | Remote URL/content | HTTPS, safe HTTP client behavior, size/hash validation where trusted references exist |
| Bundled Fido script | Repository/package content | Pin version/hash, verify before execution, review updates |
| PowerShell process | Builder -> OS process | ArgumentList, bounded execution, cancellation, timeout, output capture |
| User-selected source | Local filesystem | Read-only treatment; never delete or overwrite |
| Temporary workspace | Builder-owned filesystem paths | Explicit ownership, canonical path checks, safe cleanup |
| DISM / mount operations | Windows servicing stack | Narrow privilege requirements, exit-code checks, mount lifecycle tracking |
| Generated ISO | Build output | Verify structure, metadata, hash and boot/install behavior |
| Injected setup assets | Build artifacts | Validate source, version, signature and runtime compatibility |

## 3. Fido integration

The current `FidoProvider`:
- requires a configured script path and existing file;
- verifies the script with `IFidoIntegrityVerifier` before each invocation;
- compares the script against a trusted SHA-256 value;
- starts the configured PowerShell executable with `ProcessStartInfo.ArgumentList`, not a shell-concatenated command line;
- requests URL resolution only (`-GetUrl`); the Fido internal BITS download path is not used;
- requires a successful exit code and exactly one HTTP(S) URL.

### Residual risks

- Verification followed by execution leaves a time-of-check/time-of-use window if the script can be replaced between those operations.
- A pinned hash must be updated deliberately when the bundled script is upgraded.
- PowerShell execution policy bypass is used for this process. This makes the integrity check and trusted packaging especially important; it is not a general recommendation to bypass execution policy for arbitrary scripts.
- A hash verifies exact bytes against a trusted expected value; it does not independently prove who authored those bytes.

A stronger future design could verify an embedded resource or signed artifact and reduce the mutable on-disk script window.

## 4. HTTP download safety

The current download service includes several useful controls:
- only absolute HTTP/HTTPS URLs are accepted;
- the destination directory must already exist;
- filenames must be `.iso` and cannot contain path separators, rooted paths, traversal fragments or invalid Windows characters;
- normalized final paths must remain inside the destination directory;
- writes use a unique temporary staging file;
- existing destination files are not overwritten;
- a final conflict check reduces race risk;
- Content-Length mismatch causes staging cleanup;
- cancellation and I/O/HTTP failures remove the partial file where possible.

Current limitations:
- no resume support;
- no explicit maximum download size;
- Content-Length may be absent and does not prove integrity;
- the service itself accepts HTTP as well as HTTPS. The Fido integration is expected to return Microsoft HTTPS URLs, but the lower-level service does not enforce HTTPS-only;
- no trusted Microsoft hash/signature validation is performed by the downloader itself.

## 5. Source and workspace safety

The original local ISO must remain untouched. The accepted design requires all write operations to occur against a project-owned working copy.

Current build code copies mounted ISO contents to a randomly named temporary directory before modifying the copied media and WIM. This is safer than modifying the original ISO directly, but the temporary workspace is deleted at the end of the run and is not durable/recoverable.

The planned stable workspace must not be implemented with broad recursive deletion alone. Cleanup must:
1. resolve the canonical workspace path;
2. confirm it is under the configured NØVA workspace root;
3. validate project ownership and manifest identity;
4. refuse reparse-point/symlink escapes;
5. ensure no active process or mount owns the directory;
6. record cleanup intent/result;
7. never target a user-selected source path or arbitrary output directory.

## 6. Protected Windows components

The tweak catalog explicitly marks the following as protected:
- Windows Defender;
- Windows Firewall;
- Windows Update / servicing;
- Windows Recovery.

The build pipeline must preserve these components regardless of profile. Any new tweak needs a risk classification, target phase, reversibility assessment and compatibility tests.

## 7. External process requirements

For DISM, PowerShell, robocopy and oscdimg, production process orchestration should provide:
- executable path discovery and validation;
- safe argument construction;
- stdout/stderr streaming to a structured log;
- exit-code checking;
- cancellation and timeout;
- process-tree termination where safe;
- no orphan processes;
- mount-state tracking and cleanup;
- actionable error messages with operation IDs.

The current build code checks process exit codes in its helper but does not yet provide full cancellation, timeout, live DISM output or durable operation recovery.

## 8. Output integrity and authenticity

The Builder calculates SHA-256 for inspected sources and generated output. These hashes are useful for:
- detecting accidental changes;
- identifying exact files;
- recording reproducible build artifacts;
- comparing a file to a trusted reference when one exists.

They do **not** prove Microsoft origin or file authenticity by themselves. A generated ISO should be validated separately for:
- expected edition/index metadata;
- expected file structure;
- expected boot catalog/BIOS and UEFI support;
- successful installation in a disposable VM;
- successful first-boot provisioning;
- expected security/servicing defaults.

## 9. Security release gate

A release candidate must not be considered ready until:
- original-source immutability is tested;
- workspace cleanup is ownership-safe;
- Fido script version/hash is reviewed and pinned;
- download path validation and cancellation tests pass;
- all external process exit codes are handled;
- DISM mount recovery is tested after forced interruption;
- Defender, Firewall, Windows Update and Recovery remain intact;
- generated ISO is installed in a disposable VM;
- injected packages and setup scripts are verified on first boot.
