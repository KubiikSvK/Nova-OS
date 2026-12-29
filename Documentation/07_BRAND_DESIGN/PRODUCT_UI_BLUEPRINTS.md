# Product UI Blueprints

These are conceptual screen requirements, not screenshots of implemented
screens. Any rendered mockup must be labelled Concept unless verified
against a running build.

## NØVA OS Builder

**Dashboard:** project overview, Host facts, Target context, Windows
source, profile, readiness and actual build history. No Quick Actions
section.\
**Wizard:** four visible stages --- Source, Configuration,
Customization, Build & Output.\
**Settings:** application preferences, storage paths, language,
diagnostics and tool configuration.

## NØVA Welcome

**Welcome home:** progress checklist, device context and clear next
step.\
**Recommendations:** optional drivers/apps with source, publisher and
compatibility.\
**Review & apply:** consent, progress, retry and results.\
**Completion:** summary of completed/skipped/failed tasks.

## NØVA Control Center

**Overview:** actual system health and profile state.\
**Applications:** installed state, publisher, version and update
availability.\
**Drivers:** detected device, installed version, recommendation source
and rollback availability.\
**Profiles:** current profile, individual settings and impact.\
**Diagnostics:** collected evidence, export and privacy notice.

## NØVA Development Autopilot

**Command Center:** active workflows, blocked tasks, provider status and
recent verified outcomes.\
**Agent Hub:** agent registry, role, capability, CLI/provider health and
assigned skill.\
**Workflow Studio:** dependency graph, task states, delegation and retry
lineage.\
**Live Execution:** stdout/stderr, exit code, cancellation and artifact
links.\
**History:** durable run records and restart recovery.\
**Skills Center:** loaded skill metadata, validation and version.\
**Provider Center:** FreeLLMAPI connection, model routing, quota/blocker
state.\
**Build & Tests:** actual command, environment, exit code, test summary
and evidence.

## NØVA Platform

No consumer dashboard is required by default. Diagnostics may be exposed
through product-owned UIs or developer tools without creating a
Platform-owned product UI.
