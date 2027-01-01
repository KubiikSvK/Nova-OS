# Developer Onboarding

## 1. Understand before changing

Read in order: 1. Ecosystem overview. 2. Architecture and boundaries. 3.
The product blueprint for the component you will change. 4. Security
baseline and test strategy. 5. Relevant ADRs and implementation report.
6. Current source and project files.

## 2. Prepare environment

-   Install the documented .NET 10 SDK and Windows App SDK prerequisites
    for Windows products.
-   Install Node.js only where the React dashboard toolchain is present.
-   Install Windows ADK/OSCDIMG only when Builder workflows require
    them.
-   Configure FreeLLMAPI only for Autopilot provider execution.
-   Never request, print or commit API keys.
-   Use the repository's pinned versions and setup scripts when
    available.

## 3. Build and test

Use the canonical solution for the product being changed. Confirm actual
solution paths before execution. Run focused tests first, then the full
relevant suite. Record exact commands and results.

## 4. Contribution rules

-   Preserve uncommitted user changes.
-   Do not run destructive Git commands without explicit approval.
-   Do not commit or push without explicit approval.
-   Do not publish releases or deploy without explicit approval.
-   Keep changes within the owning product.
-   Update docs and tests with behavior changes.
-   Record architectural decisions in ADRs.
-   Update Graphify after meaningful code changes when the repository's
    Graphify workflow is configured.

## 5. Definition of done

A task is done only when implementation, tests, error paths, docs,
security implications and evidence are addressed. A successful build
alone is not enough.
