# Graph Report - NOVA-OS  (2026-12-31)

## Corpus Check
- 129 files · ~82,566 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 17 file(s) not represented in the graph (top: (none) 6, .vsidx 5, .lock 1)

## Summary
- 1329 nodes · 1249 edges · 116 communities (107 shown, 9 thin omitted)
- Extraction: 100% EXTRACTED · 0% INFERRED · 0% AMBIGUOUS
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- Error Handling Patterns
- main.rs
- NØVA OS Builder — Product, Workflow & Implementation Blueprint
- Rust Performance Optimization Guide
- Async Patterns in Rust
- Common Concurrency Errors & Fixes
- Ownership: Comparison with Other Languages
- Common Ownership Errors & Fixes
- Lifetime Patterns
- Concurrency: Comparison with Other Languages
- Thread-Based Concurrency Patterns
- MainWindow.xaml.cs
- Ownership Best Practices
- NØVA OS™ — Project Agent Instructions
- Concurrency
- Error Handling: Library vs Application
- Rust Question Router
- GPUI Test Debugging
- Security audit
- Ecosystem Integration
- 3. Product roles
- Rule Summary by Section
- Checklist: Before Writing Unsafe Code
- Checklist: Reviewing Unsafe Code
- Error Handling
- Performance Optimization
- Common Unsafe Pitfalls and Fixes
- super
- Rust Coding Guidelines (50 Core Rules)
- NØVA OS — GPUI Development
- Tool Descriptions
- Ensure C-ABI Compatibility for Strings Between Rust and C
- NØVA Development Autopilot --- Product Blueprint
- NØVA Platform Layer --- Specification
- Ownership & Lifetimes
- Read Documentation Carefully When Using std::ffi Types
- Add SAFETY Comment Before Any Unsafe Block
- Section Details
- NØVA Brand Guidelines
- Negotiation Protocol
- Use Portable Type Aliases from std or libc
- Use References Instead of Raw Pointers When Calling Safe C Functions
- Ensure Consistent Data Layout for Custom Types
- Avoid Passing Trait Objects to C Interfaces
- Do Not Blindly Use Unsafe for Performance
- Ensure I/O Safety When Using Raw Handles
- Choose Appropriate Data Layout for Struct/Tuple/Enum
- Prefer NonNull<T> Over *mut T
- Use PhantomData<T> for Variance and Ownership with Pointer Generics
- Do Not Dereference Pointers Cast to Misaligned Types
- Do Not Manually Convert Immutable Pointer to Mutable
- Prefer pointer::cast Over `as` for Pointer Casting
- Unsafe Code Authors Must Verify Safety Invariants
- Consider Safety When Manually Implementing Auto Traits
- Provide Unsafe Counterparts for Performance Alongside Safe Methods
- Add Safety Section in Docs for Public Unsafe Functions
- Use assert! Instead of debug_assert! in Unsafe Functions
- Avoid Union Except for C Interop
- Do Not Use Union Variants Across Different Lifetimes
- NØVA Design System
- Product-specific focus
- Avoid Passing Strings Directly to C from Public Rust API
- Implement Drop for Rust Types Wrapping Memory-Managing C Pointers
- Handle Panics When Crossing FFI Boundaries
- Do Not Implement Drop for Types Passed to External Code
- Handle Errors Properly in FFI
- Exported Rust Functions Must Be Designed for Thread-Safety
- Be Careful with UB When Referencing #[repr(packed)] Struct Fields
- Document Invariant Assumptions for C-Provided Parameters
- Types Used in FFI Should Have Stable Layout
- Validate Non-Robust External Values
- Separate Data and Code When Passing Rust Closures to C
- Use Dedicated Opaque Type Pointers Instead of c_void for C Opaque Types
- Do Not Abuse Unsafe to Escape Compiler Safety Checks
- Do Not Create Aliases for Types/Methods Named "Unsafe"
- Do Not Modify Memory Variables of Other Processes or Dynamic Libraries
- Do Not Let String/Vec Auto-Drop Other Process's Memory
- Prefer Reentrant Versions of C-API or Syscalls
- Use Third-Party Crates for Bitfields
- Use MaybeUninit<T> for Uninitialized Memory
- Do Not Share Raw Pointers Across Threads
- Be Aware of Memory Safety Issues from Panics
- Do Not Expose Uninitialized Memory in Public APIs
- Avoid Double-Free from Panic Safety Issues
- Do Not Expose Raw Pointers in Public APIs
- Mutable Return from Immutable Parameter is Wrong
- Ecosystem Architecture & Ownership Boundaries
- NØVA OS Welcome --- Product & Technical Specification
- Product Evolution & Roadmap
- FFI Best Practices and Patterns
- Safe Abstraction Examples
- Unsafe Rust Checker
- NØVA OS --- Product Blueprint
- NØVA OS Control Center --- Product & Technical Specification
- Security Baseline
- ADR-NNNN: `<Decision title>`{=html}
- NØVA Ecosystem Blueprint
- Workflow Examples
- NØVA OS Shared Contracts --- Specification
- AUTO-CORE-002 --- Skills, Agents, Orchestration & Execution History
- Product UI Blueprints
- Build, Release & Operations
- Developer Onboarding
- Rule Template
- Implementation Status & Evidence Rules
- Requirements Traceability
- Welcome.csproj
- _index.md
- rules-index.md
- GLOSSARY.md
- ControlCenter
- nova-builder
- nova_design_system
- nova_shared_contracts
- deps_data.rs
- wallpaper prompts.md

## God Nodes (most connected - your core abstractions)
1. `NovaBuilderApp` - 17 edges
2. `Security audit` - 15 edges
3. `NØVA OS Builder — Product, Workflow & Implementation Blueprint` - 14 edges
4. `Concurrency` - 13 edges
5. `Checklist: Reviewing Unsafe Code` - 13 edges
6. `NØVA OS™ — Project Agent Instructions` - 12 edges
7. `Error Handling` - 12 edges
8. `Performance Optimization` - 12 edges
9. `Common Unsafe Pitfalls and Fixes` - 12 edges
10. `Ecosystem Integration` - 11 edges

## Surprising Connections (you probably didn't know these)
- `App` --inherits--> `Application`  [EXTRACTED]
  apps/Welcome/App.xaml.cs → apps/Welcome/App.xaml
- `MainWindow` --inherits--> `Window`  [EXTRACTED]
  apps/Welcome/MainWindow.xaml.cs → apps/Welcome/MainWindow.xaml

## Import Cycles
- None detected.

## Communities (116 total, 9 thin omitted)

### Community 0 - "Error Handling Patterns"
Cohesion: 0.06
Nodes (31): Add Context at Boundaries, and_then (flatMap), Basic Usage, Basic Usage, Chaining Options, Combinator Style, Converting Option to Result, Custom Conversion with From (+23 more)

### Community 1 - "main.rs"
Cohesion: 0.08
Nodes (18): COLOR_BORDER, COLOR_PANEL, COLOR_PANEL_ALT, COLOR_SILVER, COLOR_SUCCESS, COLOR_TEXT_PRIMARY, COLOR_TEXT_SECONDARY, COLOR_VIOLET (+10 more)

### Community 2 - "NØVA OS Builder — Product, Workflow & Implementation Blueprint"
Cohesion: 0.06
Nodes (32): 10. Final Validation, 11. Builder Core and implementation sequence, 12. Architecture and engineering requirements, 13. Completion standard, 1. Mission and responsibility boundary, 2.1 Windows target, 2.2 Source choices, 2.3 Source integrity and suitability (+24 more)

### Community 3 - "Rust Performance Optimization Guide"
Cohesion: 0.07
Nodes (28): 1. Avoid Unnecessary Allocations, 2. Reuse Allocations, 3. Use Appropriate Collections, 4. Pre-allocate Capacity, Async Performance, Avoid Blocking in Async, Avoid Collecting When Not Needed, Avoid String Concatenation in Loops (+20 more)

### Community 4 - "Async Patterns in Rust"
Cohesion: 0.07
Nodes (26): Async Patterns in Rust, Backpressure Patterns, Basic Spawn, Bounded Channels, Broadcast (Multi-Consumer), Cancellation Patterns, Channel Patterns, Error Handling in Async (+18 more)

### Community 5 - "Common Concurrency Errors & Fixes"
Cohesion: 0.07
Nodes (26): Async Common Errors, Blocking in Async Context, Channel Errors, Common Concurrency Errors & Fixes, Data Race Prevention, Deadlock Patterns, Disconnected Channel, E0277: Cannot Send Between Threads (+18 more)

### Community 6 - "Ownership: Comparison with Other Languages"
Cohesion: 0.08
Nodes (25): Common Pattern Translation, Comparison, Concepts Other Languages Lack, From C/C++, From Functional Languages (Haskell, ML), From GC Languages (Java, Go, Python), Learning Curve Areas, Memory Management (+17 more)

### Community 7 - "Common Ownership Errors & Fixes"
Cohesion: 0.08
Nodes (25): Common Ownership Errors & Fixes, E0382: Use of Moved Value, E0499: Cannot Borrow as Mutable More Than Once, E0502: Cannot Borrow as Mutable While Immutable Borrow Exists, E0507: Cannot Move Out of Borrowed Content, E0515: Return Local Reference, E0597: Borrowed Value Does Not Live Long Enough, E0716: Temporary Value Dropped While Borrowed (+17 more)

### Community 8 - "Lifetime Patterns"
Cohesion: 0.08
Nodes (24): 'a: 'b (Outlives), Avoid Overusing 'static, Basic Lifetime Annotation, Common Lifetime Mistakes, Common Use: Closure Bounds, Covariance, for<'a> Syntax, Higher-Ranked Trait Bounds (HRTB) (+16 more)

### Community 9 - "Concurrency: Comparison with Other Languages"
Cohesion: 0.08
Nodes (24): Async Models Comparison, Atomic Comparison, Channel Comparison, Concurrency: Comparison with Other Languages, Concurrency Model, From C++, From Go, From Java (+16 more)

### Community 10 - "Thread-Based Concurrency Patterns"
Cohesion: 0.09
Nodes (22): Arc + Mutex (Read-Write), Arc + RwLock (Read-Heavy), Atomic for Simple Types, Barrier (Wait for All), Basic Thread Spawn, Catching Panics, Channel Patterns, Condvar (Condition Variable) (+14 more)

### Community 11 - "MainWindow.xaml.cs"
Cohesion: 0.09
Nodes (5): Application, App, Window, MainWindow, Welcome

### Community 12 - "Ownership Best Practices"
Cohesion: 0.09
Nodes (21): 1. Avoid Unnecessary Clones, 1. Efficient Iteration, 1. Owned Fields vs References, 1. Prefer Borrowing Over Ownership, 1. Preserve Context in Errors, 2. Builder Pattern with Ownership, 2. Collecting Results, 2. Ownership in Result Chains (+13 more)

### Community 13 - "NØVA OS™ — Project Agent Instructions"
Cohesion: 0.11
Nodes (18): Agent and subagent coordination, Architecture and growth, Authoritative technology direction, Definition of done, Documentation and Git, GPUI, Graph maintenance, graphify (+10 more)

### Community 14 - "Concurrency"
Cohesion: 0.11
Nodes (18): Anti-Patterns, Async-Specific Patterns, Avoid MutexGuard Across Await, Common Errors, Concurrency, Core Question, Decision Flowchart, Domain Detection Table (+10 more)

### Community 15 - "Error Handling: Library vs Application"
Cohesion: 0.12
Nodes (16): Application Error Design, CLI Error Handling, Converting Library Errors, Error Handling Layers, Error Handling: Library vs Application, Example: Application Error Handling, Example: Library Error Type, HTTP API Error Response (+8 more)

### Community 16 - "Rust Question Router"
Cohesion: 0.12
Nodes (16): Core Principle, CRITICAL: Dual-Skill Loading, CRITICAL: Negotiation Protocol Trigger, Default Project Settings, Error Code Routing, Functional Routing Table, INSTRUCTIONS FOR CLAUDE, Keyword Conflict Resolution (+8 more)

### Community 17 - "GPUI Test Debugging"
Cohesion: 0.12
Nodes (15): Attribute arguments, Common diagnosis patterns, Environment variables, General Rust test debugging vars often useful with GPUI tests, GPUI Test Debugging, GPUI test macro / scheduler execution, Lower-level scheduler tests, Non-determinism / wrong thread (+7 more)

### Community 18 - "Security audit"
Cohesion: 0.12
Nodes (15): 1. Characterise the target and build a threat model, 2. Risk tier, 3. Severity and verdict rule, 4. Methodology, 5. Automated tooling sweep, 6. Manual review — security-sensitive surfaces, 7. Supply chain & CI/CD security, 8. Repository security posture — [Codex: Principles/Open-Source-Principles.md — Secure by Design] (+7 more)

### Community 19 - "Ecosystem Integration"
Cohesion: 0.13
Nodes (14): Anti-Patterns, Cargo Features, Core Question, Crate Selection Criteria, Current Dependencies (Auto-Injected), Ecosystem Integration, Error Code Reference, Integration Decision → Implementation (+6 more)

### Community 20 - "3. Product roles"
Cohesion: 0.13
Nodes (14): 1. Product vision, 2. The ecosystem at a glance, 3. Product roles, 4. End-to-end user journey, 5. Product principles, 6. What NØVA is not, NØVA Development Autopilot, NØVA Ecosystem --- Overview (+6 more)

### Community 21 - "Rule Summary by Section"
Cohesion: 0.14
Nodes (13): Clippy Lint Mapping, Essential Checklist, FFI (18 rules), General Principles (3 rules), I/O Safety (1 rule), Memory Layout (6 rules), Quick Decision Tree, Raw Pointers (6 rules) (+5 more)

### Community 22 - "Checklist: Before Writing Unsafe Code"
Cohesion: 0.14
Nodes (13): 1. Do You Really Need Unsafe?, 2. What Unsafe Operation Do You Need?, 3. Safety Invariants, 4. Panic Safety, 5. Documentation, 6. Testing and Verification, Checklist: Before Writing Unsafe Code, Decision Flowchart (+5 more)

### Community 23 - "Checklist: Reviewing Unsafe Code"
Cohesion: 0.14
Nodes (13): 10. Testing Requirements, 1. Surface-Level Checks, 2. Pointer Validity, 3. Memory Safety, 4. Type Safety, 5. Panic Safety, 6. FFI-Specific Checks, 7. Concurrency Checks (+5 more)

### Community 24 - "Error Handling"
Cohesion: 0.15
Nodes (12): Anti-Patterns, Common Errors, Core Question, Decision Flowchart, Error → Design Question, Error Handling, Library vs Application, Quick Reference (+4 more)

### Community 25 - "Performance Optimization"
Cohesion: 0.15
Nodes (12): Anti-Patterns, Common Mistakes, Common Techniques, Core Question, Optimization Priority, Performance Decision → Implementation, Performance Optimization, Quick Reference (+4 more)

### Community 26 - "Common Unsafe Pitfalls and Fixes"
Cohesion: 0.15
Nodes (12): Common Unsafe Pitfalls and Fixes, Pitfall 10: Forget Doesn't Run Destructors, Pitfall 1: Dangling Pointer from Local, Pitfall 2: CString Lifetime, Pitfall 3: Vec set_len with Uninitialized Data, Pitfall 4: Reference to Packed Field, Pitfall 5: Mutable Aliasing Through Raw Pointers, Pitfall 6: Transmute to Wrong Size (+4 more)

### Community 27 - "super"
Cohesion: 0.21
Nodes (8): add(), it_works(), add(), it_works(), add(), it_works(), add(), it_works()

### Community 28 - "Rust Coding Guidelines (50 Core Rules)"
Cohesion: 0.17
Nodes (11): Async, Concurrency, Data Types, Deprecated → Better, Error Handling, Macros, Memory, Naming (Rust-Specific) (+3 more)

### Community 29 - "NØVA OS — GPUI Development"
Cohesion: 0.17
Nodes (11): Agent behavior, API and dependency discipline, Application architecture, Git safety, GPUI fundamentals, NØVA Design System, NØVA OS — GPUI Development, Performance (+3 more)

### Community 30 - "Tool Descriptions"
Cohesion: 0.17
Nodes (11): Available Commands, cargo audit, clippy, geiger, Integration Flow, lockbud, miri, OS-Checker Integration (+3 more)

### Community 31 - "Ensure C-ABI Compatibility for Strings Between Rust and C"
Cohesion: 0.17
Nodes (11): C to Rust (C Allocates, Rust Borrows), C to Rust (Ownership Transfer), Checklist, Encoding Considerations, Ensure C-ABI Compatibility for Strings Between Rust and C, Rationale, Related Rules, Rust to C (Caller Allocates) (+3 more)

### Community 32 - "NØVA Development Autopilot --- Product Blueprint"
Cohesion: 0.17
Nodes (11): 10. Acceptance criteria, 1. Mission, 2. Product operating model, 3. Dynamic multi-agent design, 4. Provider policy, 5. Runtime requirements, 6. Workflow lifecycle, 7. Web and desktop operator experience (+3 more)

### Community 33 - "NØVA Platform Layer --- Specification"
Cohesion: 0.17
Nodes (11): Acceptance, Adoption and package policy, Design rules, Initial module boundaries from Plan A Rev. 3, Mission, Nova.Platform.Contracts, Nova.Platform.Diagnostics, Nova.Platform.Processes (+3 more)

### Community 34 - "Ownership & Lifetimes"
Cohesion: 0.18
Nodes (10): Anti-Patterns, Core Question, Error Code Reference, Error → Design Question, Ownership & Lifetimes, Quick Reference, Related Skills, Thinking Prompt (+2 more)

### Community 35 - "Read Documentation Carefully When Using std::ffi Types"
Cohesion: 0.18
Nodes (10): c_void and Opaque Types, Checklist, Common Pitfalls, CString vs CStr, Key Types in std::ffi, OsString vs OsStr, Read Documentation Carefully When Using std::ffi Types, Related Rules (+2 more)

### Community 36 - "Add SAFETY Comment Before Any Unsafe Block"
Cohesion: 0.18
Nodes (10): Add SAFETY Comment Before Any Unsafe Block, Bad Example, Checklist, Clippy Configuration, Good Example, Rationale, Related Rules, SAFETY Comment Format (+2 more)

### Community 37 - "Section Details"
Cohesion: 0.18
Nodes (10): 1. General Principles (`general-`), 2. Safety Abstraction (`safety-`), 3. Raw Pointers (`ptr-`), 4. Union (`union-`), 5. Memory Layout (`mem-`), 6. FFI (`ffi-`), 7. I/O Safety (`io-`), Section Details (+2 more)

### Community 38 - "NØVA Brand Guidelines"
Cohesion: 0.18
Nodes (10): 1. Brand concept, 2. Naming, 3. Color palette --- working tokens, 4. Typography, 5. Logo system, 6. Product differentiation, 7. Imagery and illustration, 8. Brand governance (+2 more)

### Community 39 - "Negotiation Protocol"
Cohesion: 0.20
Nodes (9): Integration with 3-Strike Rule, Negotiation Decision Flow, Negotiation Dispatch, Negotiation Protocol, Negotiation Routing Examples, Orchestrator Evaluation, Refinement Loop, Related Documents (+1 more)

### Community 40 - "Use Portable Type Aliases from std or libc"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Good Example, Platform Differences, Rationale, Related Rules, Summary, Type Mapping Reference (+1 more)

### Community 41 - "Use References Instead of Raw Pointers When Calling Safe C Functions"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Converting Between References and Pointers, Good Example, Rationale, Related Rules, Summary, Use References Instead of Raw Pointers When Calling Safe C Functions (+1 more)

### Community 42 - "Ensure Consistent Data Layout for Custom Types"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Ensure Consistent Data Layout for Custom Types, Good Example, Layout Verification, Rationale, Related Rules, repr Options (+1 more)

### Community 43 - "Avoid Passing Trait Objects to C Interfaces"
Cohesion: 0.20
Nodes (9): Alternatives to Trait Objects, Avoid Passing Trait Objects to C Interfaces, Bad Example, Checklist, Good Example, Rationale, Related Rules, Summary (+1 more)

### Community 44 - "Do Not Blindly Use Unsafe for Performance"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Do Not Blindly Use Unsafe for Performance, Good Example, Measurement Workflow, Rationale, Related Rules, Summary (+1 more)

### Community 45 - "Ensure I/O Safety When Using Raw Handles"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Ensure I/O Safety When Using Raw Handles, Good Example, I/O Safety Types (Rust 1.63+), Rationale, Related Rules, Summary (+1 more)

### Community 46 - "Choose Appropriate Data Layout for Struct/Tuple/Enum"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Choose Appropriate Data Layout for Struct/Tuple/Enum, Good Example, Layout Guarantees, Rationale, Related Rules, Repr Attributes (+1 more)

### Community 47 - "Prefer NonNull<T> Over *mut T"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Good Example, NonNull API, Prefer NonNull<T> Over *mut T, Rationale, Related Rules, Summary (+1 more)

### Community 48 - "Use PhantomData<T> for Variance and Ownership with Pointer Generics"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Drop Check, Good Example, PhantomData Patterns, Rationale, Related Rules, Summary (+1 more)

### Community 49 - "Do Not Dereference Pointers Cast to Misaligned Types"
Cohesion: 0.20
Nodes (9): Alignment Check Helpers, Architecture Notes, Bad Example, Checklist, Do Not Dereference Pointers Cast to Misaligned Types, Good Example, Rationale, Related Rules (+1 more)

### Community 50 - "Do Not Manually Convert Immutable Pointer to Mutable"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Do Not Manually Convert Immutable Pointer to Mutable, Good Example, Rationale, Related Rules, Summary, The UnsafeCell Exception (+1 more)

### Community 51 - "Prefer pointer::cast Over `as` for Pointer Casting"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Good Example, Pointer Method Reference, Prefer pointer::cast Over `as` for Pointer Casting, Provenance Considerations, Rationale, Related Rules (+1 more)

### Community 52 - "Unsafe Code Authors Must Verify Safety Invariants"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Good Example, Invariant Documentation Template, Rationale, Related Rules, Safety Invariants to Verify, Summary (+1 more)

### Community 53 - "Consider Safety When Manually Implementing Auto Traits"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Consider Safety When Manually Implementing Auto Traits, Decision Tree, Good Example, Rationale, Related Rules, Summary (+1 more)

### Community 54 - "Provide Unsafe Counterparts for Performance Alongside Safe Methods"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Good Example, Naming Conventions, Provide Unsafe Counterparts for Performance Alongside Safe Methods, Rationale, Related Rules, Standard Library Patterns (+1 more)

### Community 55 - "Add Safety Section in Docs for Public Unsafe Functions"
Cohesion: 0.20
Nodes (9): Add Safety Section in Docs for Public Unsafe Functions, Bad Example, Checklist, Good Example, Rationale, Related Rules, Safety Documentation Template, Summary (+1 more)

### Community 56 - "Use assert! Instead of debug_assert! in Unsafe Functions"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Good Example, Hybrid Approach, Rationale, Related Rules, Summary, Use assert! Instead of debug_assert! in Unsafe Functions (+1 more)

### Community 57 - "Avoid Union Except for C Interop"
Cohesion: 0.20
Nodes (9): Alternatives to Union, Avoid Union Except for C Interop, Bad Example, Checklist, Good Example, Rationale, Related Rules, Summary (+1 more)

### Community 58 - "Do Not Use Union Variants Across Different Lifetimes"
Cohesion: 0.20
Nodes (9): Bad Example, Checklist, Do Not Use Union Variants Across Different Lifetimes, Good Example, Rationale, Related Rules, Safe Union Patterns, Summary (+1 more)

### Community 59 - "NØVA Design System"
Cohesion: 0.20
Nodes (9): 1. Design goals, 2. Foundations, 3. Component specification template, 4. Core component inventory, 5. Interaction rules, 6. Accessibility baseline, 7. Platform mapping, 8. Design-to-code governance (+1 more)

### Community 60 - "Product-specific focus"
Cohesion: 0.20
Nodes (9): Autopilot, Builder, Control Center, Platform, Product-specific focus, Quality & Test Strategy, Test evidence requirements, Test pyramid (+1 more)

### Community 61 - "Avoid Passing Strings Directly to C from Public Rust API"
Cohesion: 0.22
Nodes (8): Avoid Passing Strings Directly to C from Public Rust API, Bad Example, Checklist, Good Example, Rationale, Related Rules, String Type Comparison, Summary

### Community 62 - "Implement Drop for Rust Types Wrapping Memory-Managing C Pointers"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Complete Pattern with Multiple Resources, Good Example, Implement Drop for Rust Types Wrapping Memory-Managing C Pointers, Rationale, Related Rules, Summary

### Community 63 - "Handle Panics When Crossing FFI Boundaries"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, FFI Error Handling Pattern, Good Example, Handle Panics When Crossing FFI Boundaries, Rationale, Related Rules, Summary

### Community 64 - "Do Not Implement Drop for Types Passed to External Code"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Do Not Implement Drop for Types Passed to External Code, Good Example, Ownership Patterns, Rationale, Related Rules, Summary

### Community 65 - "Handle Errors Properly in FFI"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Error Handling Patterns, Good Example, Handle Errors Properly in FFI, Rationale, Related Rules, Summary

### Community 66 - "Exported Rust Functions Must Be Designed for Thread-Safety"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Exported Rust Functions Must Be Designed for Thread-Safety, Good Example, Rationale, Related Rules, Summary, Synchronization Patterns

### Community 67 - "Be Careful with UB When Referencing #[repr(packed)] Struct Fields"
Cohesion: 0.22
Nodes (8): Bad Example, Be Careful with UB When Referencing #[repr(packed)] Struct Fields, Checklist, Good Example, Rationale, Related Rules, Safe Alternatives, Summary

### Community 68 - "Document Invariant Assumptions for C-Provided Parameters"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Document Invariant Assumptions for C-Provided Parameters, Documentation Template, Good Example, Rationale, Related Rules, Summary

### Community 69 - "Types Used in FFI Should Have Stable Layout"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Good Example, Rationale, Related Rules, Stable Types for FFI, Summary, Types Used in FFI Should Have Stable Layout

### Community 70 - "Validate Non-Robust External Values"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Good Example, Rationale, Related Rules, Summary, Validate Non-Robust External Values, Validation Patterns

### Community 71 - "Separate Data and Code When Passing Rust Closures to C"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Good Example, Rationale, Related Rules, Separate Data and Code When Passing Rust Closures to C, Summary, Trampoline Pattern

### Community 72 - "Use Dedicated Opaque Type Pointers Instead of c_void for C Opaque Types"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Good Example, Opaque Type Pattern, Rationale, Related Rules, Summary, Use Dedicated Opaque Type Pointers Instead of c_void for C Opaque Types

### Community 73 - "Do Not Abuse Unsafe to Escape Compiler Safety Checks"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Do Not Abuse Unsafe to Escape Compiler Safety Checks, Good Example, Legitimate Uses of Unsafe, Rationale, Related Rules, Summary

### Community 74 - "Do Not Create Aliases for Types/Methods Named "Unsafe""
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Common Violations, Do Not Create Aliases for Types/Methods Named "Unsafe", Good Example, Rationale, Related Rules, Summary

### Community 75 - "Do Not Modify Memory Variables of Other Processes or Dynamic Libraries"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Do Not Modify Memory Variables of Other Processes or Dynamic Libraries, Good Example, Memory Ownership Rules, Rationale, Related Rules, Summary

### Community 76 - "Do Not Let String/Vec Auto-Drop Other Process's Memory"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Do Not Let String/Vec Auto-Drop Other Process's Memory, Good Example, Memory Allocation Compatibility, Rationale, Related Rules, Summary

### Community 77 - "Prefer Reentrant Versions of C-API or Syscalls"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Common Non-Reentrant Functions, Good Example, Prefer Reentrant Versions of C-API or Syscalls, Rationale, Related Rules, Summary

### Community 78 - "Use Third-Party Crates for Bitfields"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Good Example, Rationale, Recommended Crates, Related Rules, Summary, Use Third-Party Crates for Bitfields

### Community 79 - "Use MaybeUninit<T> for Uninitialized Memory"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Good Example, MaybeUninit API, Rationale, Related Rules, Summary, Use MaybeUninit<T> for Uninitialized Memory

### Community 80 - "Do Not Share Raw Pointers Across Threads"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Do Not Share Raw Pointers Across Threads, Good Example, Rationale, Related Rules, Summary, When Raw Pointers Across Threads Are Valid

### Community 81 - "Be Aware of Memory Safety Issues from Panics"
Cohesion: 0.22
Nodes (8): Bad Example, Be Aware of Memory Safety Issues from Panics, Checklist, Good Example, Key Patterns, Rationale, Related Rules, Summary

### Community 82 - "Do Not Expose Uninitialized Memory in Public APIs"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Do Not Expose Uninitialized Memory in Public APIs, Good Example, Patterns for Uninitialized Memory, Rationale, Related Rules, Summary

### Community 83 - "Avoid Double-Free from Panic Safety Issues"
Cohesion: 0.22
Nodes (8): Avoid Double-Free from Panic Safety Issues, Bad Example, Checklist, Good Example, Patterns to Avoid Double-Free, Rationale, Related Rules, Summary

### Community 84 - "Do Not Expose Raw Pointers in Public APIs"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Do Not Expose Raw Pointers in Public APIs, Good Example, Patterns for Safe Pointer APIs, Rationale, Related Rules, Summary

### Community 85 - "Mutable Return from Immutable Parameter is Wrong"
Cohesion: 0.22
Nodes (8): Bad Example, Checklist, Good Example, Mutable Return from Immutable Parameter is Wrong, Rationale, Related Rules, Summary, The Only Valid Pattern

### Community 86 - "Ecosystem Architecture & Ownership Boundaries"
Cohesion: 0.22
Nodes (8): 1. Canonical products and solutions, 2. Dependency rules, 3. Platform module baseline from Plan A Rev. 3, 4. Shared Contracts vs Platform, 5. Structural migration vs feature work, 6. Architecture rules, 7. Decisions still requiring validation, Ecosystem Architecture & Ownership Boundaries

### Community 87 - "NØVA OS Welcome --- Product & Technical Specification"
Cohesion: 0.22
Nodes (8): Acceptance criteria, Functional areas --- target design, Integration, Intended user journey, Mission, NØVA OS Welcome --- Product & Technical Specification, Technical principles, UX requirements

### Community 88 - "Product Evolution & Roadmap"
Cohesion: 0.22
Nodes (8): Product Evolution & Roadmap, Release gates, Track A --- NØVA OS foundation, Track B --- Welcome, Track C --- Control Center, Track D --- Platform Layer, Track E --- Development Autopilot, Track F --- Brand and design

### Community 89 - "FFI Best Practices and Patterns"
Cohesion: 0.25
Nodes (7): FFI Best Practices and Patterns, Key FFI Guidelines, Pattern 1: Basic FFI Wrapper, Pattern 2: Callback Registration, Pattern 3: Opaque Handle Types, Pattern 4: Error Handling Across FFI, Pattern 5: Struct with C Layout

### Community 90 - "Safe Abstraction Examples"
Cohesion: 0.25
Nodes (7): Example 1: Simple Wrapper with Bounds Check, Example 2: Resource Wrapper with Drop, Example 3: Interior Mutability with UnsafeCell, Example 4: Iterator with Lifetime Tracking, Example 5: Builder Pattern with Delayed Initialization, Key Patterns, Safe Abstraction Examples

### Community 91 - "Unsafe Rust Checker"
Cohesion: 0.25
Nodes (7): Common Errors, Deprecated → Better, FFI Crates, Quick Reference, Required Documentation, Unsafe Rust Checker, When Unsafe is Valid

### Community 92 - "NØVA OS --- Product Blueprint"
Cohesion: 0.25
Nodes (7): Lifecycle, NØVA OS --- Product Blueprint, Product boundaries, Product-level acceptance, Purpose, System profiles, User experience principles

### Community 93 - "NØVA OS Control Center --- Product & Technical Specification"
Cohesion: 0.25
Nodes (7): Acceptance criteria, Architecture, Design rules, Intended capability areas, Main navigation --- proposed, Mission, NØVA OS Control Center --- Product & Technical Specification

### Community 94 - "Security Baseline"
Cohesion: 0.25
Nodes (7): Autopilot, Builder, Cross-product principles, Platform, Security Baseline, Threat modeling, Welcome and Control Center

### Community 95 - "ADR-NNNN: `<Decision title>`{=html}"
Cohesion: 0.25
Nodes (7): ADR-NNNN: `<Decision title>`{=html}, Consequences, Context, Decision, Implementation and verification, Options considered, Supersession

### Community 96 - "NØVA Ecosystem Blueprint"
Cohesion: 0.25
Nodes (7): Canonical architecture decisions captured here, Documentation map, Evidence labels, Important source and scope note, NØVA Ecosystem Blueprint, Replacement procedure, Start here

### Community 97 - "Workflow Examples"
Cohesion: 0.29
Nodes (6): Example 1: Error Code with Domain Context, Example 2: Design Question, Example 3: Comparative Query, Example 4: Multi-Layer Trace, Example 5: Intent Analysis Request, Workflow Examples

### Community 98 - "NØVA OS Shared Contracts --- Specification"
Cohesion: 0.29
Nodes (6): Candidate contract domains, NØVA OS Shared Contracts --- Specification, Proposed manifest envelope, Purpose, Rules, Testing

### Community 99 - "AUTO-CORE-002 --- Skills, Agents, Orchestration & Execution History"
Cohesion: 0.29
Nodes (6): AUTO-CORE-002 --- Skills, Agents, Orchestration & Execution History, Evidence required before marking complete, Initial skill set identified in the source extract, Required work areas, Security and reliability notes, Source scope

### Community 100 - "Product UI Blueprints"
Cohesion: 0.29
Nodes (6): NØVA Control Center, NØVA Development Autopilot, NØVA OS Builder, NØVA Platform, NØVA Welcome, Product UI Blueprints

### Community 101 - "Build, Release & Operations"
Cohesion: 0.29
Nodes (6): Build principles, Build, Release & Operations, CI expectations, Operations, Release engineering, Solution boundaries

### Community 102 - "Developer Onboarding"
Cohesion: 0.29
Nodes (6): 1. Understand before changing, 2. Prepare environment, 3. Build and test, 4. Contribution rules, 5. Definition of done, Developer Onboarding

### Community 103 - "Rule Template"
Cohesion: 0.33
Nodes (5): Checklist, Common Violations, Good Example, Related Rules, Rule Template

### Community 104 - "Implementation Status & Evidence Rules"
Cohesion: 0.33
Nodes (5): Baseline cautions, Evidence record template, Implementation Status & Evidence Rules, Required status labels, Why this exists

### Community 105 - "Requirements Traceability"
Cohesion: 0.33
Nodes (5): Matrix template, Purpose, Required chain, Requirement ID convention, Requirements Traceability

### Community 114 - "deps_data.rs"
Cohesion: 0.83
Nodes (3): DepInfo, DIRECT_DEPS, TRANSITIVE_DEPS

## Knowledge Gaps
- **13 isolated node(s):** `Home`, `Source`, `Configuration`, `Build`, `Completion` (+8 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1080 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **9 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **What connects `Home`, `Source`, `Configuration` to the rest of the system?**
  _13 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Error Handling Patterns` be split into smaller, more focused modules?**
  _Cohesion score 0.0625 - nodes in this community are weakly interconnected._
- **Should `main.rs` be split into smaller, more focused modules?**
  _Cohesion score 0.08414634146341464 - nodes in this community are weakly interconnected._
- **Should `NØVA OS Builder — Product, Workflow & Implementation Blueprint` be split into smaller, more focused modules?**
  _Cohesion score 0.06060606060606061 - nodes in this community are weakly interconnected._
- **Should `Rust Performance Optimization Guide` be split into smaller, more focused modules?**
  _Cohesion score 0.06896551724137931 - nodes in this community are weakly interconnected._
- **Should `Async Patterns in Rust` be split into smaller, more focused modules?**
  _Cohesion score 0.07407407407407407 - nodes in this community are weakly interconnected._
- **Should `Common Concurrency Errors & Fixes` be split into smaller, more focused modules?**
  _Cohesion score 0.07407407407407407 - nodes in this community are weakly interconnected._