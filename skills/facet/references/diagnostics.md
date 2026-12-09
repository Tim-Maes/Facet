# Facet diagnostics

Fix the cause. Do not suppress a Facet diagnostic to make a build pass; suppression is only appropriate when the user decides a specific rule does not apply to their project. Severities below are defaults; projects can change them in `.editorconfig`.

| ID | Severity | Meaning | Correct fix |
|---|---|---|---|
| FAC001 | Error | A `Facet.Extensions` method (`ToFacet`, `SelectFacet`, ...) is called with a type argument that is not a facet. | Use the facet type, or add the missing `[Facet]` declaration. |
| FAC002 | Info | Single-generic overload used (`ToFacet<TDto>()`). | Use `ToFacet<TSource, TDto>()` and similar two-generic overloads. |
| FAC003 | Error | `[Facet]` type is not `partial`. | Add `partial` to the declaration. |
| FAC004 | Error | A name in `Include` or the exclude list does not exist on the source type. | Correct the name, preferably with `nameof(Source.Member)`. If the member was removed from the source, decide whether the contract should drop it. |
| FAC005 | Error | Source type cannot be resolved or is not accessible. | Fix the `typeof(...)`, `using` directive, project reference or accessibility. |
| FAC006 | Error | `Configuration` type has no usable mapping contract. | Implement `IFacetMapConfiguration<TSource, TTarget>`, `IFacetProjectionMapConfiguration<TSource, TTarget>`, or a static `Map(TSource, TTarget)` method. |
| FAC007 | Warning | A type in `NestedFacets` is not a facet. | Declare it with `[Facet(typeof(Child))]`, or remove it. |
| FAC008 | Warning | `MaxDepth = 0` together with `PreserveReferences = false`: possible stack overflow on cycles. | Restore a positive `MaxDepth` or `PreserveReferences = true`. |
| FAC009 | Error | Both `Include` and an exclude list on `[Facet]`. | Choose one style (see [best-practices](best-practices.md)). |
| FAC010 | Warning | Unusual `MaxDepth` value. | Use a deliberate depth; the default is 10. |
| FAC011 | Error | `[GenerateDtos]` on a non-class type. | Put it on a class, or use `[GenerateDtosFor]` / `[Facet]`. |
| FAC012 | Warning | `ExcludeProperties` names a member that does not exist. | Correct the name with `nameof`. |
| FAC013 | Warning | `[GenerateDtos(Types = DtoTypes.None)]` generates nothing. | Select DTO types, or remove the attribute. |
| FAC014 | Error | `[Flatten]` type is not `partial`. | Add `partial`. |
| FAC015 | Error | `[Flatten]` source type cannot be resolved. | Fix the type reference. |
| FAC016 | Warning | Unusual `MaxDepth` on `[Flatten]`. | Use a deliberate depth; the default is 3. |
| FAC017 | Info | `LeafOnly` naming may produce name collisions. | Use `Prefix` or `SmartLeaf`, or exclude colliding paths. |
| FAC018 | Error | `[Wrapper]` type is not `partial`. | Add `partial`. |
| FAC019 | Error | `[Wrapper]` include/exclude name does not exist. | Correct the name with `nameof`. |
| FAC020 | Error | `[Wrapper]` source type cannot be resolved. | Fix the type reference. |
| FAC021 | Error | Both `Include` and exclude list on `[Wrapper]`. | Choose one. |
| FAC022 | Warning | Members tracked by `SourceSignature` changed. | Review what changed in the source and whether the contract should change. Then update `SourceSignature` to the value in the message (or use the IDE code fix). Updating it is an acknowledgement, not a fix. |
| FAC023 | Warning | `GenerateToSource = true` but `ToSource` cannot be generated; the message gives the reason. | Address the reason (for example an inaccessible setter), or set `GenerateToSource = false` if reverse mapping is not needed. |
| FAC024 | Error | `[MapFrom]` names a source member that does not exist. | Correct the member name or path. |
| FAC025 | Warning | Unusual `MaxDepthToSource` value. | Use a deliberate depth; 0 means unlimited. |
| FAC100 | Warning | The `[GenerateDtos]` generator hit an error for a type. | Read the message, simplify or correct the attribute; report a bug if the declaration is valid. |
| FAC101 | Error | `OutputType` combines several concrete kinds. | Use at most one of `Class`, `Record`, `Struct`, `RecordStruct` (optionally with `Interface` and `Partial`). |
| FAC102 | Error | `OutputType.Partial` without an output kind. | Combine `Partial` with a kind, or use `OutputType.PartialClass`. |
| FAC103 | Error | EF model manifest cannot be read. | Regenerate it with the EF migrations tooling, or remove it from `AdditionalFiles`. |
| FAC104 | Error | EF model manifest version not supported. | Align `Facet` and `Facet.Extensions.EFCore` versions and regenerate the manifest. |
| FAC105 | Error | A shaped `[GenerateDtos]` type has no manifest entry. | Generate or refresh the manifest and check the `AdditionalFiles` path; for a non-entity type set `ExcludeNavigationProperties = false`. |
| FAC106 | Warning | A property is unknown to the EF model manifest (it was added after the manifest was written). | Add the migration so the manifest is regenerated, or mark the property `[NotMapped]` if EF does not map it. |
| FAC107 | Info | DTO coverage summary of manifest entities. | Informational. |
| FAC108 | Info | An entity has no or partial DTO coverage. | Informational; the IDE code fix can add `[GenerateDtosFor]` if DTOs are wanted. |

## Compiler diagnostics on generated code

- **CS8907** "Parameter 'X' is unread" in a generated record (Facet 6.8.0 and earlier): a `[MapFrom]` or `[MapWhen]` property you declared in a `partial record` facet hides the generated positional parameter, so the generated constructor does not set it. Upgrade Facet if the user agrees, or use a `partial class` facet (see [dto-generation](dto-generation.md)).
- **Nullable warnings** in generated code usually come from source members whose nullability does not match the facet's intended contract. Fix nullability on the source or declare the property explicitly; do not set `NullableProperties = true` on a response DTO to hide them.
- **Errors after renaming a source member** usually surface as FAC004 or FAC024 at the declaration. Update the declaration rather than the generated code.

## Getting an initial `SourceSignature`

Set a placeholder such as `SourceSignature = "00000000"` and build. FAC022 reports the current signature; copy it into the attribute. Each facet has its own signature, computed only from the members it includes.
