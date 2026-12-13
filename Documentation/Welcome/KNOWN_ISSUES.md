# Known Issues

- Project status fields are static (IProjectDataService returns empty defaults; ProjectService is separate, CRUD-backed).
- Source image inspection not implemented (WindowsSourceViewModel is an empty placeholder).
- ISO generation disabled by safety policy (BuildIsoViewModel is an empty placeholder; DISM/ISO excluded by design).
- Granular component selection is placeholder only.
- Language change requires app restart (WinUI resource limitation).
- Sidebar still uses simplified "NØ" glyph; proper brand symbol asset pending.
- No runtime visual verification performed in this environment.