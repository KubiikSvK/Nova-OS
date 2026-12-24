# WORK — AI working documents (唯一 writable documentation area)

This is the **only** directory where AI agents may create or update documentation files.

## Allowed contents

- `reviews/` — code/documentation review reports.
- `proposals/` — proposed changes to canonical documentation or architecture.
- `plans/` — temporary implementation plans.
- `evidence/` — build/test/audit outputs and evidence indexes (never secrets).
- `scratch/` — short-lived working notes.

Agents may create these subdirectories when needed, but must not create another writable documentation area elsewhere.

## Required header for every work document

```yaml
status: draft | review | approved | rejected | superseded
owner: <agent or person>
created: YYYY-MM-DD
last_updated: YYYY-MM-DD
scope: <specific task>
source_of_truth: <canonical paths / commit / evidence>
expires_or_review_by: YYYY-MM-DD
```

## Lifecycle

1. Create a focused document in the appropriate WORK subfolder.
2. Include evidence, exact affected canonical paths, proposed edits and risks.
3. Never present a WORK draft as canonical truth.
4. Require owner approval before any canonical documentation change.
5. After approved integration, mark the work item `superseded` or `closed` and retain it only when useful for auditability; otherwise remove it under the owner's retention policy.
6. Do not use WORK as a permanent mirror of `Documentation/`.

## Hard boundaries

- No credentials, tokens, private keys, personal data or production secrets.
- No unbounded logs or generated build artifacts.
- Do not place application source code here.
- Do not edit parent documentation from an agent task.
