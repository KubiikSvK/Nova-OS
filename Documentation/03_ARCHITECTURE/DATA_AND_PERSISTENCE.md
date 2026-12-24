# Data and persistence

**Status: documentation-derived; verify current implementation.**

The Builder and Welcome architecture notes describe:

- `NovaConfiguration` with a schema version and selected profile.
- JSON serialization using source-generated `JsonSerializerContext` types.
- Configuration stored under the app's `ApplicationData.Current.LocalFolder`.
- Project files stored as JSON under a `Projects/` folder with an `index.json` index.
- Load fallback behavior for missing/invalid configuration and reset-to-default behavior.

These are statements from the supplied documentation, not a fresh code verification. Confirm exact file paths, atomicity, migration behavior, concurrency, error reporting, backup/recovery and schema compatibility from source and tests before relying on them.
