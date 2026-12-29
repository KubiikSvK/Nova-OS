# NØVA OS Shared Contracts --- Specification

## Purpose

`NovaOS.Shared.Contracts` is the NØVA OS product-level shared contract
assembly for communication and data exchange between Builder, Welcome
and Control Center.

It is distinct from `Nova.Platform.Contracts`.

## Candidate contract domains

-   Product configuration and profile identifiers.
-   Versioned installation/configuration manifest.
-   Shared application operation status and error representation.
-   Shared hardware/system-information DTOs where multiple OS apps
    genuinely consume them.
-   Inter-application messages/events only where a real communication
    mechanism exists.

## Rules

-   Contracts contain data and stable abstractions, not UI code or
    business workflows.
-   Avoid referencing WinUI controls or product implementation
    assemblies.
-   Use explicit schema/version fields for persisted or exchanged data.
-   Define nullability and unknown/unavailable semantics.
-   Do not move types into this assembly solely to make projects look
    uniform.
-   Avoid duplicate types already correctly owned by Platform.
-   Maintain backward compatibility or define explicit migration
    behavior.

## Proposed manifest envelope

``` json
{
  "schemaVersion": 1,
  "createdUtc": "2026-01-01T00:00:00Z",
  "source": { "product": "NOVA-OS-Builder", "version": "x.y.z" },
  "profileId": "gaming",
  "selectedOptions": [],
  "appliedOperations": [],
  "deferredOperations": [],
  "integrity": { "algorithm": "SHA-256", "value": "..." }
}
```

This is an illustrative target schema, not an approved production
contract. A trust/signature strategy and exact fields remain **DECISION
REQUIRED**.

## Testing

-   Serialization round-trip tests.
-   Version compatibility tests.
-   Unknown enum/value handling.
-   Null/empty/invalid data tests.
-   No dependency on UI frameworks.
