# NØVA Development Autopilot & NØVA Platform Layer

**Documentation set:** NOVA-AUTO-DOCS-001  
**Status:** Proposed architecture / implementation baseline  
**Date:** 2026-12-18  
**Owner:** NØVA product owner

## Purpose

This documentation defines the architecture, boundaries, operating model, security model and first implementation phase for:

1. **NØVA Development Autopilot** — a Windows-hosted autonomous software-development orchestrator.
2. **NØVA Platform Layer** — reusable infrastructure and contracts shared by NØVA applications.
3. **AI connectivity** — existing FreeLLMAPI gateway on Windows, currently exposed at `http://localhost:31415`, used by Claude Code and Codex CLI.

The immediate product target is the existing NØVA OS Builder. The architecture must remain reusable for other NØVA projects without coupling the Autopilot to Builder internals.

## Document map

- `Autopilot/ARCHITECTURE.md` — system architecture, components, workflows and data model.
- `Autopilot/SECURITY_AND_AUTONOMY.md` — permissions, trust boundaries, policy enforcement and recovery.
- `Platform/ARCHITECTURE.md` — NØVA Platform Layer architecture and reusable capabilities.
- `Implementation/PHASE_1_SPEC.md` — MVP scope, implementation order and acceptance criteria.
- `Implementation/CLAUDE_IMPLEMENTATION_PROMPT.md` — ready-to-use Claude Code prompt.

## Governing constraints

- Existing NØVA OS repository: `KubiikSvK/Nova-OS`.
- Required target branch: `worktree-enable-windows-targeting`.
- Never use or modify `main`.
- Frozen vision: `Documentation/Technical/VISION_BASELINE.md`, baseline `NOVA-VISION-001`, version 1.0.
- The frozen vision must not be edited. A conflict must be reported and resolved through a separately approved amendment.
- Existing NØVA OS projects and contracts must be inspected before introducing duplicate abstractions.
- No changes to the NØVA OS repository are authorized merely by this documentation. The Autopilot implementation begins in its own repository/workspace.
- Autonomous mode means autonomous development inside an explicitly bounded workspace. It does not mean unrestricted host or account access.

## Architecture decision summary

| Decision | Direction |
|---|---|
| Host | Windows development workstation |
| Runtime | .NET 10 initially; verify installed SDK and compatibility before pinning |
| UI | WinUI 3 desktop application; headless orchestration core |
| Architecture | Modular monolith first |
| Persistence | SQLite with migrations |
| Agent execution | Claude Code CLI and Codex CLI process adapters |
| AI gateway | Existing FreeLLMAPI, `localhost:31415` |
| Git isolation | One dedicated task branch/worktree per task |
| Build/test | Windows-native .NET/MSBuild/test runner |
| State | Durable task state, append-only execution events and artifacts |
| Autonomy | Autonomous within policy; escalation on protected or ambiguous operations |
| Initial target | One task end-to-end: plan → implement → test → review → integrate → verify |

## Important design principle

Do not build a distributed platform, plugin marketplace, agent swarm or generalized workflow engine in phase 1. Build a robust local modular application with stable contracts and explicit boundaries. Extract reusable packages or services only when a second real NØVA consumer justifies it.
