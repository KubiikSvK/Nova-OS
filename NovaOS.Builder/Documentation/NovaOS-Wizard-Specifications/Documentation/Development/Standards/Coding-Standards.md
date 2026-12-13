# Nova OS – Coding Standards

- Follow existing formatting and naming conventions.
- Prefer clear names and focused methods.
- Avoid speculative abstractions.
- Respect nullable reference types and project settings.
- Validate external inputs at service boundaries.
- Handle expected failures explicitly; do not swallow unexpected exceptions.
- Dispose owned streams, responses, processes and resources.
- Use async I/O and avoid `.Result`, `.Wait()` and blocking.
- Do not hardcode user-facing strings.
- Justify new dependencies and review their licenses.
- Keep public contracts strongly typed and stable.
- Comment non-obvious decisions, not obvious code.
