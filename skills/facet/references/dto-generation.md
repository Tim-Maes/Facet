# DTO generation

## `[Facet]`

Apply to a `partial` class, record, struct or record struct. The keyword of the declaration decides the kind of type generated.

```csharp
[Facet(typeof(Source), /* exclude: */ nameof(Source.A), nameof(Source.B), /* named parameters */ ...)]
public partial class SourceDto;
```

### Member selection

| Form | Meaning |
|---|---|
| `[Facet(typeof(T))]` | All public properties of `T` (fields only with `IncludeFields = true`). |
| `[Facet(typeof(T), nameof(T.A), nameof(T.B))]` | Exclude list (constructor `params` argument, also written `exclude: [...]`). Everything else is included, including members added later. |
| `[Facet(typeof(T), Include = [nameof(T.A), nameof(T.B)])]` | Only the listed members. Members added to `T` later are not included. |

`Include` and an exclude list cannot be combined (FAC009). Unknown names are an error (FAC004). Properties inherited from base classes of `T` are included and can be listed.

Members you declare yourself in the partial type are kept, and they are where `[MapFrom]`, `[MapWhen]` and custom-mapped values live.

### Parameters

| Parameter | Default | Effect |
|---|---|---|
| `Include` | `null` | Whitelist of member names. |
| `IncludeFields` | `false` | Include public fields. |
| `NestedFacets` | `null` | Facet types used for nested objects and collection elements of matching source types. |
| `CollectionTargetType` | `null` | Open generic collection type for all mapped collections, for example `typeof(List<>)`. |
| `NullableProperties` | `false` | Make every generated property nullable (query and filter DTOs). |
| `ConvertEnumsTo` | `null` | `typeof(string)` or `typeof(int)`: convert enum properties; round-trips in `ToSource`. |
| `CopyAttributes` | `false` | Copy attributes (for example data annotations) from source members. |
| `CopyDocs` / `InheritDocs` | `true` / `true` | Copy XML documentation from source members. |
| `GenerateConstructor` | `true` | `Dto(Source source)` constructor. |
| `GenerateParameterlessConstructor` | `true` | `Dto()` constructor. |
| `ChainToParameterlessConstructor` | `false` | Generated source constructor calls `: this()` first. |
| `GenerateProjection` | `true` | `static Expression<Func<Source, Dto>> Projection`. |
| `GenerateToSource` | `false` | `ToSource()` and, when possible, `ApplyToSource(source)`. |
| `Configuration` | `null` | Custom mapping type, see [mapping](mapping.md). |
| `ToSourceConfiguration` | `null` | Custom reverse-mapping type. |
| `BeforeMapConfiguration` / `AfterMapConfiguration` | `null` | Hook types around automatic mapping. |
| `PreserveInitOnlyProperties` / `PreserveRequiredProperties` | `false` (true for records) | Keep `init` / `required` modifiers from the source. |
| `SetAccessor` | `PropertySetAccessor.Preserve` | Force `Set` or `Init` accessors on all generated properties. |
| `GenerateCopyConstructor` | `false` | `Dto(Dto other)`. |
| `GenerateEquality` | `false` | Value equality for class facets (ignored for records). |
| `MaxDepth` | `10` | Nesting depth limit for constructors and projections (0 = unlimited). |
| `MaxDepthToSource` | `0` | Depth limit for `ToSource` (0 = unlimited). |
| `PreserveReferences` | `true` | Track visited objects to survive circular references. |
| `SourceSignature` | `null` | Hash of tracked members; FAC022 when it no longer matches. |
| `FlattenTo` | `null` | Types for generated `FlattenTo()` methods that unpack a collection into rows. |
| `UseFullName` | `false` | Use full type names for generated file names. |

Project-wide `Facet_*` MSBuild properties can change these defaults; see [getting-started](getting-started.md).

## Nested objects and collections

```csharp
[Facet(typeof(OrderLine), Include = [nameof(OrderLine.Sku), nameof(OrderLine.Quantity), nameof(OrderLine.UnitPrice)])]
public partial class OrderLineResponse;

[Facet(typeof(Order),
    Include = [nameof(Order.Id), nameof(Order.Reference), nameof(Order.Lines)],
    NestedFacets = [typeof(OrderLineResponse)])]
public partial class OrderResponse;
// Lines: List<OrderLine> becomes List<OrderLineResponse>, in the constructor and in Projection.
```

- Without a `NestedFacets` entry, an included navigation keeps its entity type (`List<OrderLine>`), exposing the full entity. Always pair included navigations with a nested facet, or leave them out.
- Supported collections include arrays, `List<T>`, `ICollection<T>`, `IEnumerable<T>`, `IReadOnlyList<T>`, `IReadOnlyCollection<T>` and immutable collections. Use `CollectionTargetType` to change the collection type on the DTO.
- Every type in `NestedFacets` must itself be a facet (FAC007).
- For self-referencing or circular graphs keep the default `MaxDepth` and `PreserveReferences`, or choose a depth deliberately (FAC008, FAC010).

## Records versus classes

A `partial record` facet is generated as a positional record (`partial record Dto(int Id, ...)`), so it gets a primary constructor instead of a `FromSource` factory.

In Facet 6.8.0 and earlier, a property you declare in the record yourself with `[MapFrom]` or `[MapWhen]` also became a positional parameter and was hidden by your declaration: the compiler reports CS8907 ("Parameter ... is unread") on generated code, and the generated constructor leaves that property at its initializer value, although `Projection` fills it. Later versions assign these properties in the generated constructors instead. On an affected version, use a `partial class` for facets with their own mapped properties, or follow the existing project convention if it already handles this. Do not silence CS8907; it signals a property that is not being mapped.

## Enums, nullability and accessors

```csharp
[Facet(typeof(Customer), Include = [nameof(Customer.Id), nameof(Customer.Tier)], ConvertEnumsTo = typeof(string))]
public partial class CustomerTierDto;        // Tier: string ("Gold"); translated to a CASE expression in SQL

[Facet(typeof(Customer), Include = [nameof(Customer.Email), nameof(Customer.Tier)], NullableProperties = true, GenerateToSource = false)]
public partial class CustomerFilter;         // every property nullable, for query input

[Facet(typeof(Order), SetAccessor = PropertySetAccessor.Init)]
public partial class OrderSnapshot;          // { get; init; } on every property
```

## Multiple sources

`[Facet]` allows multiple attributes on one type, each with a different source type. Facet generates one constructor and one `ProjectionFrom{Source}` expression per source. Use this only when one contract genuinely has several sources.

## `[GenerateDtos]`: CRUD sets on the source type

Applied to the source class (or `[assembly: GenerateDtosFor(typeof(T))]` in another project since 6.6.10):

```csharp
[GenerateDtos(Types = DtoTypes.Create | DtoTypes.Update | DtoTypes.Response,
              OutputType = OutputType.Record,
              ExcludeAuditFields = true,
              ExcludeProperties = [nameof(Product.Password)])]
public class Product { ... }
// Generates CreateProductRequest (no Id), UpdateProductRequest, ProductResponse.
```

- `DtoTypes`: `Create`, `Update`, `Response`, `Query` (all properties nullable), `Upsert`, `Patch` (`Optional<T>` properties for JSON merge patch), `All`.
- Names: `Create{T}Request`, `Update{T}Request`, `Upsert{T}Request`, `{T}Response`, `{T}Query`, `{T}Patch`, with optional `Prefix`/`Suffix`.
- `OutputType`: `Class`, `Record` (default), `Struct`, `RecordStruct`, `Interface`, `Partial` modifier, `PartialClass`. Combining several concrete kinds is an error (FAC101); `Partial` alone is an error (FAC102).
- Other parameters: `IncludeProperties`, `ExcludeProperties`, `ExcludeNavigationProperties`, `ExcludeAuditFields`, `Namespace`, `ConvertEnumsTo`, `GenerateConstructors`, `GenerateProjections`, `GenerateReadOnlyProperties`, `RenameProperties`, `Preset`, `AdditionalAttributes`.
- `[GenerateAuditableDtos]` is obsolete; use `ExcludeAuditFields = true`.
- Use several `[GenerateDtos]` attributes for different exclusions per DTO type.

`[GenerateDtos]` is convenient for uniform CRUD surfaces, but it decides member sets by convention and exclusion. For contracts that need a reviewed member list, prefer individual `[Facet(..., Include = [...])]` declarations. EF Core navigation shaping for `[GenerateDtos]` is in [efcore](efcore.md).

## `[Flatten]`

```csharp
[Flatten(typeof(Person))]
public partial class PersonFlatDto;   // Id, FirstName, AddressStreet, AddressCity, AddressCountryName, ...
```

Parameters: exclude paths (`"Address.Country"`), `MaxDepth` (default 3), `NamingStrategy` (`Prefix` default, `LeafOnly`, `SmartLeaf`), `IgnoreNestedIds`, `IgnoreForeignKeyClashes`, `IncludeCollections`, `IncludeFields`, `GenerateProjection`, `GenerateParameterlessConstructor`, `UseFullName`. `LeafOnly` risks name collisions (FAC017). Generates a constructor and `Projection`; there is no reverse mapping.

## `[Wrapper]`

```csharp
[Wrapper(typeof(User), nameof(User.PasswordHash))]
public partial class UserView;        // properties delegate to the wrapped User instance
```

A wrapper holds a reference to the source and reads and writes through to it; it is not a DTO and must not be serialized as a detached contract. Parameters: exclude list or `Include`, `ReadOnly`, `NestedWrappers`, `CopyAttributes`, `IncludeFields`, `UseFullName`. `Unwrap()` returns the source. Diagnostics FAC018-FAC021.
