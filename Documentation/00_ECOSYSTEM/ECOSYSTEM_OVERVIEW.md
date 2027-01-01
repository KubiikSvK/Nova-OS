# NØVA Ecosystem --- Overview

## 1. Product vision

NØVA is a coherent family of Windows-focused products and developer
tools. It aims to provide a polished, trustworthy experience for
preparing a Windows installation, completing first-run setup, managing
the installed environment, and developing the NØVA ecosystem itself.

The ecosystem is not one giant application. It is a set of independently
owned products supported by shared technical foundations and a
consistent brand.

## 2. The ecosystem at a glance

``` mermaid
flowchart TB
  OS["NØVA OS product"]
  B["Builder"]
  W["Welcome"]
  CC["Control Center"]
  SC["NØVA OS Shared Contracts"]
  AP["NØVA Development Autopilot"]
  PL["NØVA Platform Layer"]
  OS --- B
  OS --- W
  OS --- CC
  OS --- SC
  B --> SC
  W --> SC
  CC --> SC
  B --> PL
  W --> PL
  CC --> PL
  AP --> PL
```

The diagram expresses intended ownership/dependency direction, not a
claim that every reference is currently implemented.

## 3. Product roles

### NØVA OS

The user-facing Windows environment product. It is built on genuine
Microsoft Windows media and aims to deliver a controlled, branded,
reproducible setup experience. It is not a new operating system kernel
and is not an unofficial Windows fork.

### NØVA OS Builder

Prepares Windows installation media. Its core responsibility is source
acquisition/selection, inspection, configuration, supported offline
image customization, output creation and validation.

### NØVA OS Welcome

Provides the first-run experience after Windows installation. It guides
users through remaining setup and post-install tasks that require a
running Windows environment.

### NØVA OS Control Center

Manages supported applications, updates, drivers, system options,
profiles and diagnostics on an already installed system.

### NØVA OS Shared Contracts

Contains NØVA OS product-level contracts shared by Builder, Welcome and
Control Center. It is not the same thing as NØVA Platform Layer.

### NØVA Development Autopilot

An independent development automation product. It coordinates
agent-driven engineering workflows, delegates work, executes tools,
verifies results, persists state and exposes real progress to its
operator.

### NØVA Platform Layer

A product-neutral technical foundation. It owns reusable contracts and
infrastructure capabilities such as diagnostics, security primitives and
process execution. It must not contain Builder-, Welcome-, Control
Center- or Autopilot-specific business logic.

## 4. End-to-end user journey

1.  A user selects or obtains genuine Windows installation media.
2.  Builder inspects the source and lets the user configure supported
    changes.
3.  Builder creates and validates installation media.
4.  Windows is installed using that media.
5.  Welcome handles first-run tasks that require a live OS and user
    session.
6.  Control Center provides ongoing management.
7.  Optional system-integrity capabilities may later detect
    configuration drift and report it safely.

The hand-off between Builder and post-installation components should use
a versioned configuration/installation manifest. The exact schema and
ownership require a dedicated implementation decision.

## 5. Product principles

-   Authentic sources and traceable provenance.
-   User control over editions, profiles, settings and output.
-   Truthful state: show only what is known.
-   No fake functionality or simulated success.
-   Security and compatibility before superficial optimization.
-   Host and Target are separate concepts in Builder.
-   Reproducible, resumable projects.
-   Localization for static and dynamic user-facing text.
-   Supported Windows customization mechanisms only.
-   Clear ownership boundaries between products.
-   Preserve existing user data and working behavior.
-   No unrequested Git commit or push.

## 6. What NØVA is not

-   Not a replacement Windows kernel or a separate OS distribution.
-   Not a tool that silently disables security controls for performance.
-   Not one monolithic executable containing every product
    responsibility.
-   Not a promise that every future capability already exists.
