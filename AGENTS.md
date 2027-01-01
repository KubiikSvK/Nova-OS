## graphify

This project has a knowledge graph at graphify-out/ with god nodes, community structure, and cross-file relationships.

When the user types `/graphify`, use the installed graphify skill or instructions before doing anything else.

Rules:
- When graphify-out/graph.json exists, use the graph before your first grep, search or source-file read for a codebase question, and put this rule in every subagent prompt that explores code. For a precise structural lookup, run a terse `file:line` command — `graphify def NAME`, `graphify callers NAME` / `graphify callees NAME` (add `--depth 3` for callers of callers), `graphify chain FROM TO`, `graphify importers FILE`, `graphify tests NAME`, or `graphify outline FILE`; `callers` already cross-checks with rg, so do not grep again to confirm. Use `graphify query "<question>"` for a broad question about how a feature spans files. Read raw files only for the lines these commands point to. Use `graphify path "<A>" "<B>"` for relationships and `graphify explain "<concept>"` for focused concepts. When the answer is under a Markdown heading, `graphify section "<heading>"` prints that section's text, so the .md need not be opened. These return a scoped subgraph, usually much smaller than GRAPH_REPORT.md or raw grep output.
- Dirty graphify-out/ files are expected after hooks or incremental updates; dirty graph files are not a reason to skip graphify. Only skip graphify if the task is about stale or incorrect graph output, or the user explicitly says not to use it.
- If graphify-out/wiki/index.md exists, use it for broad navigation instead of raw source browsing.
- Read graphify-out/GRAPH_REPORT.md only for broad architecture review or when query/path/explain do not surface enough context.
- After modifying code, run `graphify update .` to keep the graph current (AST-only, no API cost).
- A committed graphify-out/graph.json is rewritten whole on every build, so a large diff to it in a pull request is expected. Do not flag it as churn or suggest skipping the graph rebuild or its hooks.
# NØVA OS™ — Project Agent Instructions

## Product identity
- Product name: NØVA OS™. Never write NOVA OS.
- Tagline: Your setup. Your experience.
- This repository is the NØVA OS Reborn™ development workspace.
- Preserve the established visual identity and product decisions.

## Authoritative technology direction
- Primary language: Rust.
- Desktop UI framework: GPUI.
- Builder and Control Center are separate desktop applications.
- Shared functionality belongs in reusable Rust crates.
- UI components and design tokens belong to the shared NØVA Design System.
- WinUI 3, WPF, MAUI and the previous C# UI architecture are not the target architecture.
- Existing C# code may be consulted as a behavioral and domain-logic reference; do not extend it as the new application foundation.
- Do not introduce a second UI framework or parallel prototype.

## Architecture and growth
- Design for a maintainable, extensible multi-application workspace.
- Separate domain logic, application services, platform integration and UI.
- Keep shared crates independent of individual application internals.
- Avoid circular dependencies and unnecessary coupling.
- Establish clear public APIs between shared crates and applications.
- Prefer small, composable modules over monolithic crates.
- Do not create speculative abstractions without a concrete use case.
- Preserve compatibility between applications when changing shared contracts.

## GPUI
- Use GPUI's native application, window, entity, view, element, action and context model.
- Keep UI rendering responsive.
- Never block the UI thread with long-running work.
- Use GPUI executors and asynchronous operations appropriately.
- Use cx.notify() when state changes require a redraw.
- Verify APIs against the repository's actual GPUI dependency version.
- GPUI is pre-1.0; treat upgrades as potentially breaking changes.
- Keep gpui and gpui_platform compatible and upgrade them together.
- Do not copy Zed-specific architecture blindly.

## Windows platform
- Windows 11 is the primary target.
- Prefer GPUI's supported Windows rendering and platform integration.
- Isolate Win32, DirectWrite and Direct3D integration behind narrow platform abstractions when required.
- Do not implement a parallel rendering engine.
- Use PowerShell for Windows provisioning and deep Windows configuration where appropriate.
- Prefer built-in Windows capabilities over unnecessary third-party utilities.

## NØVA Design System
- Maintain shared design tokens and reusable GPUI components.
- Visual identity: Graphite Black, Deep Cosmic Purple, Violet Accent and Silver.
- Support consistent typography, spacing, radii, borders, shadows and interaction states.
- Maintain consistent navigation, menus, dialogs, tooltips and notifications.
- Integrate Lucide icons consistently.
- Use Mica where supported and appropriate.
- Avoid hardcoded, duplicated styling across applications.

## Rust engineering
- Follow idiomatic stable Rust unless a specific feature requires otherwise.
- Respect ownership, borrowing, lifetimes, Send and Sync constraints.
- Prefer Result-based error handling over panic-based control flow.
- Avoid unwrap() and expect() in production paths unless invariants are explicitly justified.
- Minimize unsafe code. Document and justify every unsafe block.
- Use async execution appropriately and avoid unnecessary runtime duplication.
- Follow existing Cargo workspace conventions and dependency policies.
- Do not change Rust edition or MSRV without an explicit technical reason.

## Testing and quality
- Test domain logic independently of GPUI.
- Test UI behavior using GPUI testing facilities supported by the pinned version.
- Run cargo fmt --check and relevant tests after changes.
- Run Clippy on affected workspace targets when practical.
- Add regression tests for defects.
- Never report unexecuted tests as passing.
- Benchmark production-shaped workloads; do not invent performance results.

## Agent and subagent coordination
- Split substantial work into clearly scoped tasks.
- Assign explicit ownership, file scope and acceptance criteria.
- Delegate independent research and implementation.
- Avoid simultaneous edits to the same files.
- Integrate and validate all subagent contributions.
- Keep one agent responsible for architectural consistency.
- Do not run repetitive full audits during routine implementation; audit at milestones.

## Documentation and Git
- Keep documentation synchronized with actual implementation.
- Preserve README.md, Documentation/ and docs/ unless a task explicitly requires changes.
- Preserve GitHub Pages configuration.
- Never commit or push without explicit user authorization.
- Never rewrite history or discard user changes without explicit authorization.

## Definition of done
- Requested behavior is implemented.
- Relevant tests and builds have actually been run.
- Errors and limitations are reported honestly.
- Documentation is updated when necessary.
- No unrelated functionality has been silently removed.

# Graphify Codebase Intelligence

## Mandatory codebase exploration
- Before answering codebase architecture questions or modifying unfamiliar code, consult the existing Graphify knowledge graph.
- Use `graphify-out/graph.json` as the primary structural index before broad grep, search or source exploration.
- For broad repository orientation, consult `graphify-out/wiki/index.md`.
- Use `GRAPH_REPORT.md` for architecture reviews, not as a substitute for source verification.

## Graphify CLI
Use the installed Graphify CLI for structural exploration:
- `graphify query` — search the code graph.
- `graphify def` — locate symbol definitions.
- `graphify callers` — inspect callers.
- `graphify callees` — inspect dependencies called by a symbol.
- `graphify chain` — trace execution chains.
- `graphify importers` — inspect import relationships.
- `graphify tests` — locate related tests.
- `graphify outline` — inspect file structure.
- `graphify path` — inspect relationships between symbols.
- `graphify explain` — explain graph relationships.
- `graphify section` — inspect documentation sections.

Check `graphify --help` and the installed Graphify skill references for exact command syntax.

## Graph maintenance
- After meaningful source-code changes, run `graphify update .`.
- Treat generated graph output as derived data.
- Expect graph output to become dirty after updates.
- Do not manually edit generated graph files.
- Keep graph documentation and source structure consistent.
- Do not claim graph data is current unless it has been updated.

## Source of truth
- Graphify accelerates navigation; actual source code remains authoritative.
- Verify important conclusions against implementation and tests.
- Never infer behavior solely from graph relationships.
