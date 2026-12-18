# Builder Pipeline — Windows Source to Output ISO

## 1. Purpose and intended product behavior

Builder turns an official Windows installation source into a NØVA OS installation image. The intended flow is:

1. Select or download a Windows source.
2. Inspect the source and identify image indexes/metadata.
3. Apply the universal NØVA offline baseline and branding; no usage-profile selection is performed.
4. Prepare an isolated working copy of the installation media.
5. Service the selected Windows image offline.
6. Rebuild a bootable ISO.
7. Verify the output and record a build manifest.

The product decision baseline is Windows 11 Pro only. Standard Windows 11 Pro is the intended output edition; Home, Pro N and other editions are not intended targets. This constraint is an accepted product requirement, but the audited build code still selects an image index from project state and defaults to index 1. The Pro-only selection/export pipeline is therefore **not implemented end-to-end**.

## 2. Source acquisition

### Local source

The Wizard source step supports a file picker for `.iso`, `.wim` and `.esd`. The selected path is inspected. Local source files are expected to remain user-owned and immutable.

### Official download flow

The current Fido integration is split into two responsibilities:

- `FidoProvider` runs the bundled Fido PowerShell script to resolve one official download URL.
- `WindowsIsoDownloadService` downloads that URL using a named `HttpClient`.

The Fido provider:
- checks that the script exists;
- verifies the script against a trusted SHA-256 value before execution;
- starts PowerShell through `ProcessStartInfo.ArgumentList`;
- passes the selected Windows version, edition, language and architecture;
- handles cancellation and timeout from the process runner;
- requires exactly one URL in successful output.

The HTTP download service:
- accepts HTTP(S) source URLs;
- requires an existing destination directory and a safe `.iso` filename;
- rejects rooted paths, separators, traversal fragments and invalid filename characters;
- streams response bytes to a uniquely named temporary file;
- reports bytes, percentage, speed and ETA when content length is known;
- checks the received byte count against Content-Length when available;
- performs a final destination-conflict check;
- moves the completed staging file into place without overwriting;
- removes partial staging files on cancellation and errors.

Resume support is explicitly disabled/not implemented. The current implementation still requires a destination directory and filename. It does not yet use the accepted project-owned automatic TEMP workspace design.

## 3. Source inspection

`WindowsImageInspector` is responsible for:
- confirming the source file exists;
- calculating SHA-256;
- distinguishing ISO from WIM/ESD input;
- mounting ISO media where applicable;
- locating `install.wim` or `install.esd`;
- querying image metadata using DISM;
- discovering edition/index information and architecture/build/language metadata;
- returning warnings/errors and inspection results;
- attempting cleanup of temporary inspection resources and mounted media.

The Wizard persists the source path, source type, checksum, architecture, Windows build/version, image indexes, selected edition/index and inspection status.

**Integrity note:** SHA-256 is a content fingerprint. The locally calculated hash is not an authenticity verdict unless compared with a trusted Microsoft-published reference or validated signature.

## 4. Wizard stages

| Step | Class | Responsibility |
|---|---|---|
| 1 — Windows Source | `WindowsSourceWizardStep` | Select/inspect source, resolve/download release, persist metadata |
| 2 — Build ISO | `BuildIsoWizardStep` | Output settings, universal offline baseline and ISO build |
| 3 — Completion | `CompletionWizardStep` | Output summary, path, size, hash and next steps |

The Wizard ViewModel owns the logical current step, navigation state and transition lock. Step classes own step-specific validation and lifecycle callbacks. See [Architecture](ARCHITECTURE.md) for the UI composition caveat.

## 5. Current ISO build implementation

The inspected `BuildIsoWizardStep.BuildAsync` currently performs approximately this sequence:

1. Create a unique temporary directory named `NovaOS_Build_{GUID}`.
2. Mount the source ISO with PowerShell `Mount-DiskImage` (or use the directory containing a non-ISO source).
3. Copy the source media contents into the temporary work directory using `robocopy /E`.
4. Dismount the source ISO when the copy step finishes.
5. Locate `sources/install.wim` or `sources/install.esd`.
6. Mount the selected image index with DISM.
7. Apply only the approved universal offline baseline and branding metadata; do not write a usage-profile marker or apply profile-specific tweaks.
8. Inject `Autounattend.xml` into the copied media.
9. Copy Welcome/Control Center MSIX files into the offline image if those packages are present beside the Builder executable.
10. Inject `SetupComplete.cmd`.
11. Commit the mounted image with DISM.
12. Create an ISO using `oscdimg` and BIOS/UEFI boot files.
13. Calculate SHA-256 for the output.
14. Append a `BuildManifest`, set project status to `BuildCompleted` and save project state.
15. Delete the temporary work directory in `finally`.

The code checks `robocopy` exit codes 0–7 as success and treats 8 or greater as failure. The process helper checks exit codes and includes process output/error text in thrown exceptions.

## 6. Important implementation gaps

The existing pipeline is a functional starting point, not yet the final safe/recoverable architecture:

- **Edition selection:** selected image index is used directly, with fallback to index 1. The builder does not discover and export only standard Windows 11 Pro by edition metadata.
- **ESD handling:** the code mounts the source image selected from WIM/ESD. The accepted plan requires validating ESD-to-WIM export behavior and producing a Pro-only working WIM. That export stage is not demonstrated in the current code.
- **Workspace:** a random temporary build directory is created per run and deleted in `finally`. No stable per-project `ProjectWorkspaceService` or durable workspace manifest is present in the inspected implementation.
- **Recovery:** no durable recovery journal for interrupted DISM mounts/workspace state is shown.
- **Cancellation:** the visible build flow has no user-facing CancellationToken path across all external processes.
- **Progress/logging:** progress is coarse stage-based. DISM output callback is ignored; the process helper reads complete stdout/stderr after process completion rather than streaming live logs.
- **oscdimg discovery:** path is hardcoded to one Windows ADK installation path.
- **Privilege model:** elevation/UAC behavior and permissions for mount/servicing are not handled as an explicit preflight workflow.
- **Output safety:** robust output-path conflict checks and available-disk-space preflight need verification/addition.
- **Success criteria:** SHA-256 and file existence are checked, but ISO bootability, image index correctness, edition identity and installability require integration validation.
- **MSIX provisioning:** file copy is conditional; package registration, signatures, dependencies and first-boot installation are not proven by the copy alone.

## 7. Accepted target architecture

The following decisions are accepted product/architecture requirements, not claims about current implementation:

### Source immutability

- Never modify the user's original local ISO.
- Keep a Fido-downloaded original ISO in a project-owned source area during the build lifecycle.
- Copy installation media into a project workspace before modification.
- Perform DISM operations on a separate working image, never on the user's original source.

### Project workspace

A proposed stable workspace root is:

`%TEMP%/NovaOS/Projects/{ProjectId}/`

Proposed layout:

```text
Projects/
└── {ProjectId}/
    ├── Source/       # Downloaded ISO and source metadata
    ├── Media/        # Writable copy of installation media
    ├── Mount/        # Offline WIM mount point
    ├── Logs/         # Operation logs
    └── workspace.json
```

Local source ISO files remain in their original user-selected location. The workspace records ownership and operation state. Cleanup must verify that a directory belongs to NØVA OS and is safe to remove; it must never delete arbitrary user paths.

### Windows 11 Pro-only processing

- Discover the standard Windows 11 Pro image by metadata, not by assuming index 1.
- Exclude Home, Pro N and all other editions from the generated installation image.
- Export standard Pro to a separate working WIM.
- Preserve the original source ISO and source image.
- Validate the resulting WIM metadata before servicing.
- Build the final bootable ISO from a working copy of the installation media with the Pro-only image.

### Process lifecycle

Every external process should have:
- explicit executable discovery;
- argument-safe invocation;
- captured stdout/stderr;
- streamed progress/logging where available;
- exit-code validation;
- cancellation and timeout;
- process-tree cleanup where required;
- cleanup/recovery for mounted resources.

## 8. Build pipeline acceptance checklist

- [ ] Source file exists and is readable.
- [ ] Source inspection succeeds and records metadata.
- [ ] Source SHA-256 is recorded; authenticity is not overstated.
- [ ] Standard Windows 11 Pro is selected by metadata.
- [ ] Pro-only working image is created without changing the source.
- [ ] ESD export path is tested where ESD is supported.
- [ ] Project-owned workspace is created and recorded.
- [ ] Free-space preflight passes.
- [ ] DISM operations run asynchronously and report useful progress/logs.
- [ ] Cancellation and failure cleanup leave no orphaned mount.
- [ ] oscdimg is located through a supported discovery/configuration mechanism.
- [ ] Output path conflicts are handled without overwriting user data.
- [ ] Output ISO exists and is structurally validated.
- [ ] Final image metadata confirms standard Windows 11 Pro only.
- [ ] Build manifest records source, settings, tool versions, output and hash.
- [ ] Runtime test boots the ISO in a disposable VM and completes installation.


## 9. Universal baseline and profile boundary

The generated ISO is profile-neutral. Every build applies the same approved, hardware-independent offline baseline; the Wizard has no Gaming, Streaming, Everyday or Custom Profile selection step. The baseline is intended to prevent unwanted consumer provisioning and establish validated privacy/service/task defaults before first sign-in.

Do not put CPU scheduling, power plans, GPU configuration, RAM tuning, network tuning or other hardware-/usage-dependent performance tweaks into the offline ISO. Welcome performs hardware detection and initial post-install configuration. Control Center manages runtime usage profiles (Gaming, Streaming, Everyday), hardware-aware settings, custom overrides and rollback. Profile manifests may be packaged as data for those runtime components, but they must not cause Builder to produce different ISO variants.

The currently documented profile marker in the inspected build flow is not part of the target design and must be removed/replaced during a separately authorized implementation change. This document update changes the plan only; it does not change the build code.
