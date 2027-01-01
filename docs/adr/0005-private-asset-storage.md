# ADR-0005: Private asset storage behind `IAssetStore`

- **Status:** Accepted (design). Implementation in P1.
- **Date:** 2027-01-01
- **Requirements:** FR-01.2, FR-04.2, FR-04.3, NFR-01, NFR-02, AT-15

## Context

Avatars, uploads and scene images are private user data. Storing their bytes in relational tables bloats backups
and queries.

## Decision

1. Image bytes live **outside PostgreSQL** behind an application-level `IAssetStore`: write, open-read, delete,
   with content type and size.
2. The development implementation is a private local directory that is not under `wwwroot` and is configured
   via `Assets:RootPath` (the default under `/data/` is git-ignored). S3-compatible storage is an optional later
   implementation.
3. PostgreSQL stores asset metadata: owner, opaque storage key (a server-generated GUID path; user file names are
   never used as paths), content type, byte size, dimensions, hash, provenance (provider, model, seed, prompt
   version, reference asset ids), creation time and deletion state.
4. Media is served only through authorized endpoints that check ownership on every request. There are no static
   or public URLs.
5. Uploads are validated by size limit, magic-byte sniffing (PNG/JPEG/WebP only) and decoded dimensions.
   Declared content types are not trusted.
6. Canonical avatar selection references asset ids. Selecting or regenerating an avatar never overwrites or
   deletes history.

## Consequences

P1 implements `IAssetStore`, upload validation and authorized media endpoints, with tests for path traversal,
content-type spoofing and cross-account access (AT-15).
