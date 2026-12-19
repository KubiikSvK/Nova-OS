# Nova OS – Localization Standards

Supported cultures: en-US, cs-CZ, sk-SK.

All user-facing UI strings must use the existing localization mechanism and `.resw` resources. Do not hardcode visible text in XAML or C#. Keep keys consistent, preserve placeholders, use natural Czech and Slovak terminology, and make errors actionable.

For every UI change:
- Compare resource key sets across all three cultures.
- Detect missing/duplicate keys.
- Verify XAML `x:Uid` bindings.
- Verify runtime language behavior where feasible.
- Report untranslated or fallback-only entries.
