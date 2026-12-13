# NØVA OS Shared Contracts

Shared .NET contracts used by NØVA OS Builder, Control Center and Welcome.

## WindowsSourceSelection

Canonical model for a selected Windows installation source.

Fields:
- IsoPath
- Sha256 (content fingerprint, not proof of authenticity)
- ChecksumCalculated
- ImageInspectionStatus
- SourceType
- WindowsVersion
- Architecture
- Edition
- Language
- SelectedImageIndex
- ImageIndexes

## WindowsImageIndexInfo

Canonical model for a discovered image index within a Windows source.

## Serialization

Types are serialized via source-generated `JsonSerializerContext` in each consuming app. Shared types are registered in each app's `BuildProjectJsonContext`.

## Media Trust

- SHA-256 is a content fingerprint, not proof of authenticity.
- Automatic Microsoft hash catalog verification does not exist.
- Structural inspection is separate from authenticity verification.
- Fido integration is planned, not implemented.