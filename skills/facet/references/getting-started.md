# Getting started: detecting Facet and its capabilities

## Is Facet installed?

Search the project and solution files for Facet package references:

```bash
# Package references in project files
grep -rn --include=*.csproj --include=*.props --include=*.targets 'Include="Facet' .

# Central package management (versions live here when ManagePackageVersionsCentrally is true)
grep -n 'Facet' Directory.Packages.props

# Resolved versions, including transitive references (requires a restore)
dotnet list package --include-transitive | grep -i facet
```

Also look for usage: `using Facet;` and attributes such as `[Facet(`, `[GenerateDtos`, `[Flatten(`, `[Wrapper(`.

A project can also reference Facet's source projects directly (`<ProjectReference ... OutputItemType="Analyzer" />`), which is how the Facet repository's own tests consume it.

## Packages

| Package | Provides | Namespace |
|---|---|---|
| `Facet` | The source generator and analyzers. Brings in `Facet.Attributes`. | `Facet` |
| `Facet.Attributes` | Attributes and enums (`FacetAttribute`, `GenerateDtosAttribute`, `MapFromAttribute`, `Optional<T>`, ...). | `Facet` |
| `Facet.Extensions` | `ToFacet`, `SelectFacet`, `SelectFacets`, `ToSource`, `ApplyFacet`, `ApplyFacetWithChanges` for any LINQ provider. | `Facet.Extensions` |
| `Facet.Mapping` | `IFacetMapConfiguration`, async and instance mappers, before/after hooks, `IFacetToSourceConfiguration`, `IFacetProjectionMapConfiguration`. | `Facet.Mapping` |
| `Facet.Mapping.Expressions` | `MapToFacet` for transforming predicates and selectors from entity to facet types. | `Facet.Mapping.Expressions` |
| `Facet.Extensions.EFCore` | `ToFacetsAsync`, `FirstFacetAsync`, `SingleFacetAsync`, `UpdateFromFacet`, design-time EF model manifest. | `Facet.Extensions.EFCore` |
| `Facet.Extensions.EFCore.Mapping` | EF Core query helpers that apply async custom mappers (with DI) after materialization. | `Facet.Extensions.EFCore.Mapping` |
| `Facet.Dashboard` | ASP.NET Core dashboard listing facets and their members. | `Facet.Dashboard` |

Only add a package when the task needs it and the user agrees. A static `Map` method is enough for `Configuration`; `Facet.Mapping` provides the interfaces that make the contract explicit and is required for hooks, async mappers and `IFacetProjectionMapConfiguration`.

## Requirements to check

- The facet type must be `partial` (FAC003 for `[Facet]`, FAC014 for `[Flatten]`, FAC018 for `[Wrapper]`).
- Collection expressions in attributes (`Include = [nameof(A.X)]`) need C# 12 or later. On older language versions use `Include = new[] { nameof(A.X) }`.
- Interfaces in `Facet.Mapping` use static abstract members, so the consuming project must target .NET 7 or later (the runtime packages ship builds for .NET 8 and later).

## Project-wide defaults

Projects can override attribute defaults with MSBuild properties in a `.csproj` or `Directory.Build.props`. Check for them before assuming a default:

```bash
grep -rn --include=*.csproj --include=*.props 'Facet_' .
```

Supported properties: `Facet_GenerateConstructor`, `Facet_GenerateParameterlessConstructor`, `Facet_GenerateProjection`, `Facet_GenerateToSource`, `Facet_IncludeFields`, `Facet_ChainToParameterlessConstructor`, `Facet_NullableProperties`, `Facet_CopyAttributes`, `Facet_CopyDocs`, `Facet_InheritDocs`, `Facet_UseFullName`, `Facet_GenerateCopyConstructor`, `Facet_GenerateEquality`, `Facet_MaxDepth`, `Facet_MaxDepthToSource`, `Facet_PreserveReferences`, and the generator-level `Facet_SplitGeneratedFiles`. A value set on an attribute overrides the project-wide default.

## Seeing the generated code

To write generated files to disk, add to the project file:

```xml
<PropertyGroup>
  <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
  <CompilerGeneratedFilesOutputPath>$(BaseIntermediateOutputPath)Generated</CompilerGeneratedFilesOutputPath>
</PropertyGroup>
```

Files appear under `obj/Generated/Facet/...`. Since 6.6.7 each facet produces `{Type}.Properties.g.cs` and `{Type}.Mappings.g.cs` unless `Facet_SplitGeneratedFiles` is `false`. Read these files to validate a contract; never edit them. Ask before changing the user's project file just to inspect output; you can also inspect members through tests or reflection.

## Version-specific features

The installed version decides which parameters exist. The table lists the first release tag in the Facet repository that contains each feature. Treat it as a guide and confirm against the installed package: a named argument the installed version does not have fails with compiler error CS0246 ("The type or namespace name '...' could not be found").

| Feature | First release |
|---|---|
| `[Flatten]` | 3.3.0 |
| `[Wrapper]` | 4.4.0 |
| `GenerateToSource` (replaced `GenerateBackTo`; opt-in since 5.0.0) | 4.4.2 |
| `[MapFrom]`, `[MapWhen]`, `SourceSignature` (FAC022), `FlattenTo` | 5.0.0 |
| `BeforeMapConfiguration`, `AfterMapConfiguration` | 5.3.0 |
| `[GenerateDtos(ExcludeAuditFields = true)]` (replaces obsolete `[GenerateAuditableDtos]`) | 5.3.2 |
| `ConvertEnumsTo` on `[Facet]` | 5.6.0 |
| `GenerateCopyConstructor`, `GenerateEquality` | 5.7.0 |
| `Facet_*` project-wide defaults | 5.8.0 |
| `ToSourceConfiguration` (`IFacetToSourceConfiguration`), `CollectionTargetType`, `[MapFrom(AsCollection = ...)]` | 6.0.0 |
| `IFacetProjectionMapConfiguration` | 6.1.1 |
| Multi-source facets (`ProjectionFrom{Source}`) | 6.2.0 |
| `CopyDocs`, `InheritDocs` | 6.4.5 |
| `MaxDepthToSource` | 6.5.0 |
| Generated `ApplyToSource(source)` | 6.5.2 |
| `OutputType.PartialClass` for `[GenerateDtos]` | 6.6.1 |
| `SetAccessor` (`PropertySetAccessor`) | 6.6.5 |
| Split generated files (`Facet_SplitGeneratedFiles`) | 6.6.7 |
| `[GenerateDtosFor]`, `DtoPreset`, `ExcludeNavigationProperties`, EF model manifest diagnostics (FAC103-FAC108) | 6.6.10 |
| .NET 11 builds of the runtime packages | 6.8.0 |

When a project pins an older version, use only the features it has. Do not upgrade Facet as a side effect of another task; propose it to the user instead.

## Minimal facet

```csharp
using Facet;

[Facet(typeof(Customer), Include = [nameof(Customer.Id), nameof(Customer.Email)])]
public partial class CustomerEmailDto;

// Generated: Id and Email properties, CustomerEmailDto(Customer), a parameterless constructor,
// static FromSource(Customer), and static Expression<Func<Customer, CustomerEmailDto>> Projection.
var dto = new CustomerEmailDto(customer);
var dtos = dbContext.Customers.Select(CustomerEmailDto.Projection);
```
