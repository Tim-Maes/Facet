# Projections

Every facet with `GenerateProjection = true` (the default) has:

```csharp
public static Expression<Func<TSource, TFacet>> Projection { get; }
```

It contains the member selection, `NestedFacets`, `ConvertEnumsTo`, `[MapFrom]` expressions and `[MapWhen]` conditions, so a query provider such as EF Core can translate it into a single query that selects only the needed columns.

## Using it

```csharp
var rows = await dbContext.Customers
    .Where(c => !c.IsDeleted)                 // filter on the entity before projecting
    .Select(CustomerSummary.Projection)
    .ToListAsync();

// Equivalent, via Facet.Extensions
var rows2 = await dbContext.Customers.SelectFacet<Customer, CustomerSummary>().ToListAsync();
```

- Filter, sort and page on the entity before `Select` where possible; after projection you can only use facet members.
- Prefer projection over loading entities and mapping in memory: it avoids over-fetching and keeps sensitive columns out of the query entirely.
- Nested facets are projected as part of the same expression, so EF Core joins navigations without `.Include()`.

## What is and is not in `Projection`

| Mechanism | In constructors | In `Projection` |
|---|---|---|
| Included members, `NestedFacets`, `ConvertEnumsTo` | yes | yes |
| `[MapFrom("expression")]` | yes | yes, unless `IncludeInProjection = false` |
| `[MapWhen]` | yes | yes, unless `IncludeInProjection = false` |
| `IFacetProjectionMapConfiguration.ConfigureProjection` | yes | yes |
| `IFacetMapConfiguration.Map`, hooks, async mappers | yes | **no** |

A property set only by `Map` is left at its default value in projected results, without an error. When a value is needed in queries, move it to `[MapFrom]` or `IFacetProjectionMapConfiguration`.

## `IFacetProjectionMapConfiguration`

Use it for expression-based mappings that must work in queries and in constructors (from `Facet.Mapping`, since 6.1.1):

```csharp
public class CustomerLabelConfig : IFacetProjectionMapConfiguration<Customer, CustomerLabel>
{
    public static void ConfigureProjection(IFacetProjectionBuilder<Customer, CustomerLabel> builder)
        => builder.Map(d => d.Label, s => s.LastName + ", " + s.FirstName);
}

[Facet(typeof(Customer), Include = [nameof(Customer.Id)], Configuration = typeof(CustomerLabelConfig))]
public partial class CustomerLabel
{
    public string Label { get; set; } = string.Empty;
}
```

- `ConfigureProjection` runs once to build the expression. Do not reference instance state or services.
- Expressions must be translatable by the provider. Facet cannot check this at compile time; EF Core throws at runtime for untranslatable expressions.
- The same type can also implement `IFacetMapConfiguration` for values that are only set in memory.
- Nested facet bindings are not generated inside a configured projection. To map a child facet there, pass the child's `Projection` (`builder.Map(t => t.Child, ChildDto.Projection)`), not `source.ToFacet<T>()`.

## Checking translation

Verify the SQL whenever a projection includes expressions, conditions or enum conversion:

```csharp
var sql = dbContext.Customers.Select(CustomerSummary.Projection).ToQueryString();
```

Confirm that only the expected columns are selected, that computed values are computed in SQL rather than missing, and that no sensitive column appears. Add a test with the real provider (or SQLite) when the query matters; the EF Core in-memory provider does not translate to SQL and hides translation errors.

## Expression mapping

`Facet.Mapping.Expressions` rewrites expressions written against the entity so they work against the facet:

```csharp
Expression<Func<User, bool>> isActive = u => u.IsActive;
Expression<Func<UserDto, bool>> dtoFilter = isActive.MapToFacet<UserDto>();
```

Also available: `MapToFacet<TFacet, TResult>` for selectors, `MapToFacetGeneric`, and `CombineWithAnd`, `CombineWithOr`, `Negate`. Use it when a rule is defined once on the entity but must also be applied to facets. Members are matched by name and compatible type, so an expression that uses a member the facet omits, or one whose type the facet converts (for example an enum turned into a string by `ConvertEnumsTo`), cannot be mapped and throws at runtime. For database queries, filtering on the entity before projecting is usually simpler.
