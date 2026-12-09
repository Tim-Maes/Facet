---
name: facet
description: Use Facet for declarative, compile-time DTO generation, object mapping, model transformations and LINQ projections in .NET applications. Activate when creating or modifying DTOs, API contracts, mappings, projections or domain models in projects using Facet (the Facet NuGet packages, or attributes such as [Facet], [GenerateDtos], [Flatten], [Wrapper], [MapFrom] and [MapWhen]).
license: MIT
metadata:
  author: Tim Maes
  source: https://github.com/Tim-Maes/Facet
  written-for-facet-version: "6.8.0"
---

# Facet

Facet is a Roslyn source generator for .NET. A `partial` type marked with an attribute such as `[Facet(typeof(Source))]` receives generated properties, constructors, a LINQ `Projection` expression, a `FromSource` factory (class and struct facets) and, optionally, a `ToSource` reverse mapping. The generator is deterministic: your job is to write the smallest correct *declaration* of intent, not the mapping implementation.

Facet is not the right tool for every DTO. Use the decision rules below before writing anything.

## Ground rules

- Follow the conventions already present in the project (naming, `record` vs `class`, folder layout, how DTOs are tested). Do not introduce a second style.
- Do not add Facet to a project that does not use it unless the user asks for it or agrees to it. Adding a package is an architectural decision.
- Never edit generated code (`*.g.cs`, files under `obj/`). Change the declaration and rebuild.
- Never suppress a Facet diagnostic (`#pragma warning disable FAC...`, `<NoWarn>`, `.editorconfig` severity) just to get a green build. Fix the cause; see [diagnostics](references/diagnostics.md).
- Never invent attribute parameters, methods or diagnostics. Use only what this skill documents and what the installed version provides; when unsure, check the installed package's attribute definitions or build and read the compiler error.
- Reference members with `nameof(...)`, not string literals, wherever the API accepts member names.
- Keep business logic out of mapping configurations. Mapping code shapes data; it does not validate, authorize or persist.

## Workflow

1. **Inspect** the project: target framework, C# language version, existing DTOs and mapping style, and whether Facet is referenced.
2. **Determine the Facet version and packages** in use, and any project-wide `Facet_*` MSBuild defaults. See [getting-started](references/getting-started.md).
3. **Understand the requirement**: which members the contract must expose, must not expose, their types and nullability, and whether it is used in database queries, reverse mapping or patching.
4. **Identify the source model** and the transformation (subset, rename, computed value, nested object, flattening, CRUD set).
5. **Decide whether Facet fits** (next section).
6. **Write the minimal declaration** that expresses the requirement.
7. **Add custom mapping only when a declarative option cannot express it.**
8. **Build** the project.
9. **Resolve errors and Facet diagnostics** at their cause.
10. **Validate the result against the requirement**, not against the build: inspect the generated members (or the generated files) and, for queries, the translated SQL.
11. **Run the relevant tests**, and add or update tests for the contract when the project has them.

A successful build proves the declaration is valid. It does not prove the generated contract matches the specification.

## Is Facet the right tool?

Prefer a Facet declaration when the project already uses Facet and the target is mostly a *subset or reshaping* of an existing type: API responses, read models, query projections, request DTOs, flattened report rows, CRUD DTO sets.

Prefer a hand-written DTO or mapping when:

- the contract is not derived from one source type, or must evolve independently of the domain model (for example a versioned public API whose shape is frozen while the entity changes);
- most members would need custom mapping logic anyway;
- the mapping requires I/O, authorization decisions or business rules (keep those in services; a Facet async mapper is possible but often not clearer);
- the project does not use Facet and the user has not agreed to add it;
- the declaration would be harder to read than the class it replaces.

If you choose not to use Facet in a Facet project, say why.

## Choosing the declaration

| Requirement | Use | Reference |
|---|---|---|
| Subset of a type for an API or contract | `[Facet(typeof(T), Include = [...])]` | [dto-generation](references/dto-generation.md) |
| Everything except a few members (internal/admin views) | `[Facet(typeof(T), nameof(T.A), nameof(T.B))]` (exclude list) | [dto-generation](references/dto-generation.md) |
| Nested objects or collections as DTOs | `NestedFacets = [typeof(ChildDto)]` | [dto-generation](references/dto-generation.md) |
| Rename or computed value | `[MapFrom("...")]` on a property in the partial type | [mapping](references/mapping.md) |
| Conditional value | `[MapWhen("...")]` | [mapping](references/mapping.md) |
| Enums as `string`/`int` | `ConvertEnumsTo = typeof(string)` | [dto-generation](references/dto-generation.md) |
| Filter/query DTO with optional fields | `NullableProperties = true` | [dto-generation](references/dto-generation.md) |
| DTO back to entity | `GenerateToSource = true` (opt-in) | [mapping](references/mapping.md) |
| Logic no attribute can express | `Configuration = typeof(...)` | [mapping](references/mapping.md) |
| Value needed inside EF Core queries | `[MapFrom]` expression or `IFacetProjectionMapConfiguration` | [projections](references/projections.md) |
| Full Create/Update/Response/Query/Upsert/Patch set | `[GenerateDtos]` | [dto-generation](references/dto-generation.md) |
| Flatten a nested graph to columns | `[Flatten(typeof(T))]` | [dto-generation](references/dto-generation.md) |
| Live view that writes through to the source | `[Wrapper(typeof(T))]` | [dto-generation](references/dto-generation.md) |
| EF Core async queries and updates | `Facet.Extensions.EFCore` | [efcore](references/efcore.md) |

## Contract safety

- **Public, external or security-sensitive contracts: use `Include`.** With an exclude list, every member added to the source later is exposed automatically, in the type and in `Projection`. With `Include`, new members stay out until someone adds them. An exclude list is fine for internal views that are meant to mirror the entity; state the trade-off when you choose it.
- Before finishing, list the members of the generated type and compare them with the requirement. Look especially for passwords, hashes, tokens, internal notes, cost/margin/credit fields, tenant or audit columns, and soft-delete flags.
- **A navigation property included without a matching `NestedFacets` entry is copied as the raw entity type** (for example `List<OrderLine>`), which exposes the whole entity. Give every included navigation a nested facet, or leave it out.
- On a facet used as a stable contract with an exclude list, consider `SourceSignature` so source changes raise FAC022 for review (see [best-practices](references/best-practices.md)).
- `GenerateToSource` is off by default. Turn it on only when the code needs to create or update the source from the DTO. Prefer `Include` on update DTOs so a client cannot set members it should not (identifiers, ownership, status, audit fields).
- Respect nullability: do not use `NullableProperties = true` on response DTOs just to silence warnings.

## Projections

- `Projection` is an expression tree. Everything that must appear in a database query has to be translatable by the LINQ provider.
- `Configuration.Map(...)` runs in constructors and `FromSource` only. Properties set only there are left at their default values in `Projection` results. Use `[MapFrom]` expressions or `IFacetProjectionMapConfiguration` for values that queries need.
- Prefer `query.Select(Dto.Projection)` or `SelectFacet<TSource, TDto>()` over materializing entities and mapping in memory.
- Verify translation for EF Core: `query.Select(Dto.Projection).ToQueryString()` or the logged SQL. Details in [projections](references/projections.md).

## Modifying existing declarations

- Read the whole declaration and any `Configuration`, hook or `ToSourceConfiguration` types it references before changing it.
- Find every consumer of the DTO (serialization, API contracts, tests, front-end clients). Adding a member to a public response is a contract change; removing or renaming one is a breaking change.
- Check for project-wide `Facet_*` MSBuild properties: they change the defaults this skill describes.
- Do not switch an existing facet between include and exclude style, or between `record` and `class`, unless the task requires it.
- When `FAC022` appears after a model change, review what changed in the source before updating `SourceSignature`. Updating it is an acknowledgement, not a fix.

## Validating the result

- [ ] The build has no new errors or Facet warnings, and nothing was suppressed.
- [ ] The generated type has exactly the members, types and nullability the requirement asks for.
- [ ] No sensitive member is exposed directly, through an exclude list, or through a nested raw entity.
- [ ] Values needed in queries are produced by `Projection`, and the SQL was checked when it matters.
- [ ] Reverse mapping exists only if required, and cannot overwrite members the caller must not set.
- [ ] Tests covering the contract pass.

## References

Load only the file you need:

- [getting-started](references/getting-started.md): detecting Facet and its version, packages, project-wide defaults, viewing generated code, version-specific features.
- [dto-generation](references/dto-generation.md): `[Facet]` parameters, include/exclude, nested facets, collections, enums, records vs classes, `[GenerateDtos]`, `[Flatten]`, `[Wrapper]`.
- [mapping](references/mapping.md): `[MapFrom]`, `[MapWhen]`, custom configurations, hooks, reverse mapping, `Facet.Extensions` helpers, async mappers.
- [projections](references/projections.md): `Projection`, `SelectFacet`, query translation, `IFacetProjectionMapConfiguration`, expression mapping.
- [efcore](references/efcore.md): `Facet.Extensions.EFCore` queries and updates, EF model manifest for `[GenerateDtos]`.
- [diagnostics](references/diagnostics.md): every FAC diagnostic with its cause and correct fix.
- [best-practices](references/best-practices.md): contract design trade-offs, review checklist for existing declarations, when not to use Facet.
