# Mapping

Prefer the most declarative option that expresses the requirement, in this order:

1. Plain member selection (`Include`, exclude list, `NestedFacets`, `ConvertEnumsTo`).
2. `[MapFrom]` for renames, navigation paths and simple computed expressions.
3. `[MapWhen]` for conditional values.
4. `IFacetProjectionMapConfiguration` for expression-based logic that must also work in queries.
5. `Configuration` (`IFacetMapConfiguration`) or hooks for logic no expression can capture.
6. Async or instance mappers only when the mapping genuinely needs I/O or injected services.

Each step down adds code to own and moves logic further from the query provider.

## `[MapFrom]`

Declared on a property of the partial type. On Facet 6.8.0 and earlier, use a `partial class` for these facets; see "Records versus classes" in [dto-generation](dto-generation.md).

```csharp
[Facet(typeof(User), Include = [nameof(User.Id)], GenerateToSource = true)]
public partial class UserDto
{
    [MapFrom(nameof(User.FirstName), Reversible = true)]   // rename, also mapped back by ToSource
    public string GivenName { get; set; } = string.Empty;

    [MapFrom("FirstName + \" \" + LastName")]              // computed expression, one-way
    public string FullName { get; set; } = string.Empty;

    [MapFrom("Company.Name")]                               // navigation path
    public string? CompanyName { get; set; }
}
```

| Parameter | Default | Effect |
|---|---|---|
| `Source` (constructor) | required | Source member name, dotted path or C# expression over source members. |
| `Reversible` | `false` | Include in `ToSource()`. Only meaningful for simple member names. |
| `IncludeInProjection` | `true` | Set `false` for expressions the query provider cannot translate; the value is then only set in constructors. |
| `AsCollection` | `null` | Open generic collection type for this property, for example `typeof(List<>)`. |

A simple name that does not exist on the source is error FAC024. Expressions are not validated by the analyzer; build and test them.

## `[MapWhen]`

```csharp
[MapWhen("Status == OrderStatus.Completed")]
public DateTime? CompletedAt { get; set; }

[MapWhen("HasPrice", Default = 0)]
public decimal Price { get; set; }
```

Supports boolean members, `==`, `!=`, comparisons, null checks and `!`. Several attributes on one property are combined with AND. Nested property paths such as `Address.City` are not supported in conditions. `IncludeInProjection` (default `true`) controls whether the condition is part of `Projection`.

## Custom configuration

```csharp
using Facet.Mapping;

public class UserDtoConfig : IFacetMapConfiguration<User, UserDto>
{
    public static void Map(User source, UserDto target)
        => target.Initials = $"{source.FirstName[0]}{source.LastName[0]}";
}

[Facet(typeof(User), Configuration = typeof(UserDtoConfig))]
public partial class UserDto
{
    public string Initials { get; set; } = string.Empty;
}
```

- `Map` runs after automatic mapping, in constructors and `FromSource`. It is **not** part of `Projection`; projected results keep default values for properties set only here. See [projections](projections.md).
- A type with a static `Map(TSource, TTarget)` method works without `Facet.Mapping`; otherwise FAC006.
- Keep `Map` free of side effects, I/O and business rules.
- `IFacetMapConfigurationWithReturn` and `IFacetMapConfigurationHybrid` are obsolete; do not use them in new code.

## Hooks

`BeforeMapConfiguration` (`IFacetBeforeMapConfiguration<TSource, TTarget>.BeforeMap`) and `AfterMapConfiguration` (`IFacetAfterMapConfiguration<TSource, TTarget>.AfterMap`). One class may implement both via `IFacetMapHooksConfiguration`. Order: BeforeMap, automatic mapping, `Configuration.Map`, AfterMap. Hooks are not part of `Projection` either.

## Reverse mapping

- `GenerateToSource = true` generates `ToSource()` and, unless the source is a positional record, `ApplyToSource(existingSource)`. FAC023 reports when `ToSource` cannot be generated (for example an inaccessible setter), with the reason.
- Members not on the facet get default values in `ToSource()`. To update an existing entity, prefer `ApplyToSource`, `ApplyFacet` or (EF Core) `UpdateFromFacet`, which leave other members untouched.
- `ToSourceConfiguration = typeof(X)` where `X : IFacetToSourceConfiguration<TFacet, TSource>` runs custom logic after the automatic reverse mapping.
- `MaxDepthToSource` limits how deep `ToSource` recurses into nested facets.
- Only generate reverse mappings when the feature needs them. Each one is a path through which a client can change the source.

## `Facet.Extensions` helpers

| Method | Use |
|---|---|
| `source.ToFacet<TSource, TFacet>()` | Map one object. The single-generic `ToFacet<TFacet>()` also works but is slower (FAC002). |
| `items.SelectFacets<TSource, TFacet>()` | Map an in-memory `IEnumerable`. |
| `query.SelectFacet<TSource, TFacet>()` | Project an `IQueryable` using `Projection`. |
| `facet.ToSource<TFacet, TSource>()` | Reverse map (requires `GenerateToSource`). |
| `source.ApplyFacet<TSource, TFacet>(facet)` | Copy the facet's values onto an existing source object. |
| `source.ApplyFacetWithChanges<TSource, TFacet>(facet)` | Same, returning `HasChanges` and `ChangedProperties`. |

Generic type arguments must be facet types (FAC001). Prefer the two-generic overloads.

## Async and dependency-injected mappers

`IFacetMapConfigurationAsync<TSource, TTarget>` (static `MapAsync`) and `IFacetMapConfigurationAsyncInstance<TSource, TTarget>` (instance, for DI), used through `ToFacetAsync` / `ToFacetsParallelAsync` from `Facet.Mapping` or the EF Core helpers in `Facet.Extensions.EFCore.Mapping`. These run after the data is loaded, so they do not affect SQL. Use them only for genuinely asynchronous enrichment, and consider whether that work belongs in a service instead of a mapper.
