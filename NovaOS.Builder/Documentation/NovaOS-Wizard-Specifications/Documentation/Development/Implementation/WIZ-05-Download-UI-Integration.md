# WIZ-05 – Download UI Integration

Status: NOT VERIFIED.

Integrate approved URL resolver and download service into Windows source selection. Do not implement downloading in the ViewModel.

Orchestration: validate selection → resolve URL through `IFidoProvider` → download through `IWindowsIsoDownloadService` → report progress → support cancellation → handle result → inspect completed ISO using existing `WindowsImageInspector` → update project state only after inspection succeeds.

Define or reuse clear states: Idle, Resolving, Downloading, Cancelling, Inspecting, Completed, Failed.

Display selection, actual bytes, total/percentage when known, speed, ETA when known and actionable errors. Prevent duplicate concurrent downloads unless explicitly supported.

Do not save an ISO as valid source before inspection succeeds. Prevent stale metadata and late callbacks from overriding cancellation/failure. Test navigation/lifecycle. Localize every visible string.

Acceptance: responsive full UI flow, correct progress, reliable cancellation, successful inspection, consistent failure state and complete localization.
