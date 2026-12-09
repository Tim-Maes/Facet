# Best practices and review

## Explicit inclusion versus exclusion

| | `Include = [...]` | Exclude list |
|---|---|---|
| Property added to the source later | Not exposed until listed | Exposed automatically, in the type and in `Projection` |
| Suits | Public API responses, contracts consumed by other teams or services, DTOs near sensitive data | Internal read models, admin views, DTOs intended to mirror the entity |
| Ongoing cost | New fields must be added deliberately | New sensitive fields must be excluded deliberately |

Default to `Include` for anything that leaves the service boundary. Use an exclude list when mirroring the entity is the intent, and say so in the change description. Do not convert existing declarations from one style to the other unless the task asks for it.

## `SourceSignature`

- Computed from the members the facet includes (after `Include`/exclude and `IncludeFields`), by name and type.
- On an exclude-list facet it changes when a property is added to, removed from or retyped on the source, so FAC022 makes the change visible in review.
- On an `Include` facet it only covers the listed members; new source properties do not affect it (they are not exposed anyway).
- Recommended for stable contracts; unnecessary for internal or rapidly evolving DTOs.

## Contract evolution

- A Facet DTO follows its source type. When a public contract must stay stable while the domain model changes (versioned APIs, published schemas), consider a hand-written DTO, or a facet with `Include` plus tests that pin the contract's shape.
- Adding a member to a response is usually compatible; removing, renaming or changing the type of one is breaking. Facet makes these changes easy, which is a reason to review them, not to skip review.
- Request DTOs and response DTOs are different contracts. Do not reuse one type for both.

## Reverse mappings and updates

- Leave `GenerateToSource` off unless the feature creates or updates source objects from the DTO.
- Request facets used for updates should include only the members the caller may change. Identifiers, ownership, tenant, status and audit fields are normally set by the server.
- Prefer updating a loaded entity (`ApplyToSource`, `ApplyFacet`, `UpdateFromFacet`) over constructing a new one with `ToSource()`, which leaves unmapped members at their defaults.

## Custom mappings

- Each custom mapping is code to own. Before adding one, check whether `Include`, `NestedFacets`, `[MapFrom]`, `[MapWhen]` or `ConvertEnumsTo` can express the requirement.
- Mapping code transforms data. Validation, authorization, persistence and calls to external systems belong in application services.
- If a computed value is needed in queries, use an expression (`[MapFrom]` or `IFacetProjectionMapConfiguration`), not `Map`.

## When not to use Facet

- The project does not use Facet and the user has not agreed to add it.
- The target is not derived from a single source type, or most members need custom logic.
- The contract must be independent of the domain model's evolution and the team prefers it written out explicitly.
- The team's existing mapping approach (hand-written, another mapper) is the established convention for this area of the code.

## Reviewing existing declarations

When asked to review Facet usage, check each declaration for:

1. **Unintended exposure.** Exclude-list facets on public contracts; sensitive members (secrets, hashes, tokens, internal notes, costs, margins, credit data, tenant and audit fields) present in the generated type; navigations included without `NestedFacets` (raw entity types in the contract).
2. **Unnecessary custom mapping.** `Configuration.Map` or hooks that only rename or concatenate members (`[MapFrom]` suffices); logic that belongs in a service.
3. **Projection gaps.** Values set only in `Map` on DTOs that are used with `Projection`, `SelectFacet` or `ToFacetsAsync`; expressions marked `IncludeInProjection = false` without a reason.
4. **Unneeded reverse mapping.** `GenerateToSource = true` where nothing calls `ToSource`, `ApplyToSource` or update helpers.
5. **Diagnostics.** Unresolved Facet warnings, and any `#pragma`, `<NoWarn>` or `.editorconfig` entry that suppresses a FAC rule without a recorded reason.
6. **Record pitfalls.** CS8907 warnings on generated record facets (Facet 6.8.0 and earlier): a `[MapFrom]` or `[MapWhen]` property that the constructor never sets.
7. **Project-wide defaults.** `Facet_*` MSBuild properties that change behavior for every facet (for example `Facet_GenerateToSource`).

Report findings with the declaration, the risk and the proposed change. Do not apply contract changes found in a review without the user's agreement.
