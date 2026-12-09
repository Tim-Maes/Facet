# Entity Framework Core

EF Core works with any facet through `Projection` (see [projections](projections.md)). The `Facet.Extensions.EFCore` package adds async helpers, selective updates and, for `[GenerateDtos]`, navigation-aware shaping from an EF model manifest. Check that the package is referenced before using its APIs.

## Async queries

```csharp
using Facet.Extensions.EFCore;

List<OrderResponse> all   = await db.Orders.Where(o => o.IsOpen).ToFacetsAsync<Order, OrderResponse>(ct);
OrderResponse? first      = await db.Orders.Where(o => o.Id == id).FirstFacetAsync<Order, OrderResponse>(ct);
OrderResponse single      = await db.Orders.Where(o => o.Id == id).SingleFacetAsync<Order, OrderResponse>(ct);
```

These project with the facet's `Projection`, so the same translation rules apply. Single-generic overloads (`ToFacetsAsync<OrderResponse>()`) exist; the two-generic overloads avoid a runtime lookup (FAC002). Since 6.7.0 the source type may be a subtype of the facet's source type (for example a table-per-hierarchy entity).

## Updating entities from a DTO

```csharp
var order = await db.Orders.FindAsync([id], ct);
if (order is null) return NotFound();

order.UpdateFromFacet(request, db);                       // sets only properties whose values differ
// or: var result = order.UpdateFromFacetWithChanges(request, db); result.ChangedProperties
await db.SaveChangesAsync(ct);
```

- `UpdateFromFacet` and `UpdateFromFacetWithChanges` take the `DbContext`; `UpdateFromFacetAsync` also exists.
- Every member on the request facet can be written to the entity. Use an `Include`-based request facet containing only the members the caller may change; never reuse a response DTO for updates.
- Keep validation and authorization in the endpoint or service, before the update.

## Custom async mappers on queries

`Facet.Extensions.EFCore.Mapping` provides `ToFacetsAsync`, `FirstFacetAsync` and `SingleFacetAsync` overloads that take an async mapper type or instance. They execute the query first and then run the mapper in memory. Use them only when enrichment genuinely needs I/O or services; prefer projection-safe options otherwise.

## `[GenerateDtos]` and the EF model manifest (6.6.10 and later)

EF entities carry navigations that do not belong in wire DTOs. When a project wires an EF model manifest (`{ContextName}.facetmodel.json`) into its `<AdditionalFiles>`, `[GenerateDtos]` in that project generates only what the EF model maps as data (scalar columns, complex types, primitive collections) and drops navigations, owned references and unmapped members.

- Setup (once): reference `Facet.Extensions.EFCore` in the `DbContext` project, set `<FacetEfDesignTime>true</FacetEfDesignTime>` there, generate the manifest with an EF migrations add/remove pair, and wire it into `<AdditionalFiles>` of the project containing the attributes. Commit the manifest. The full walkthrough is in the package README: https://github.com/Tim-Maes/Facet/blob/master/src/Facet.Extensions.EFCore/README.md
- `ExcludeNavigationProperties = false` opts a non-entity type out; `true` forces shaping. `IncludeProperties` forces a member back in.
- Running `dotnet ef` requires the startup project to reference `Microsoft.EntityFrameworkCore.Design` (since 6.7.0 the Facet package no longer brings it in).
- Diagnostics: FAC105 (no manifest entry for a shaped type), FAC106 (property unknown to the manifest: regenerate it with a migration or mark the property `[NotMapped]`), FAC103/FAC104 (manifest unreadable or from an incompatible version), FAC107/FAC108 (coverage information). Do not regenerate or edit the manifest by hand to silence them; regenerate it with the EF tooling after the model change is real.

The manifest only affects `[GenerateDtos]`. For `[Facet]` declarations, control navigations yourself with `Include` and `NestedFacets`.
