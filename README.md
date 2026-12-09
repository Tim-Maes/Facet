<div align="center">
  <img
    src="https://raw.githubusercontent.com/Tim-Maes/Facet/master/assets/Facet.png"
    alt="Facet logo"
    width="400">
</div>

<div align="center">
"One part of a subject, situation, object that has many parts."
</div>

<br>

<div align="center">
  
[![CI](https://github.com/Tim-Maes/Facet/actions/workflows/build.yml/badge.svg)](https://github.com/Tim-Maes/Facet/actions/workflows/build.yml)
[![Test](https://github.com/Tim-Maes/Facet/actions/workflows/test.yml/badge.svg)](https://github.com/Tim-Maes/Facet/actions/workflows/test.yml)
[![CD](https://github.com/Tim-Maes/Facet/actions/workflows/release.yml/badge.svg)](https://github.com/Tim-Maes/Facet/actions/workflows/release.yml)
[![NuGet](https://img.shields.io/nuget/v/Facet.svg)](https://www.nuget.org/packages/Facet)
[![Downloads](https://img.shields.io/nuget/dt/Facet.svg)](https://www.nuget.org/packages/Facet)
[![GitHub](https://img.shields.io/github/license/Tim-Maes/Facet.svg)](https://github.com/Tim-Maes/Facet/blob/master/LICENSE.txt)
[![Discord](https://img.shields.io/discord/1443287393825329223?color=%237289da&label=Discord&logo=discord&logoColor=%237289da&style=flat-square)](https://discord.gg/yGDBhGuNMB)

</div>

---

<div align="center">

**Declare intent. Generate implementation.**

</div>

**Facet** is a declarative, compile-time source generation library for .NET. It generates DTOs, constructors, mappings and LINQ projections directly from your domain models.

Instead of hand-writing repetitive transformations, or asking an AI coding agent to write them for you, you declare the shape you want and let deterministic source generation produce the implementation at compile time. The result is ordinary C# that you can read, debug and step through.

- **Less code to write.** One attribute instead of a DTO class, a constructor, a projection and a reverse mapping.
- **Less code to generate.** A developer or coding agent writes the declaration, not the implementation.
- **Less code to maintain.** Generated code is rebuilt on every compile and is never edited by hand.
- **More intent preserved.** `Include`, `NestedFacets` and `[MapFrom]` state *what* the contract is, so reviewers read the intent instead of the plumbing.
- **Predictable implementations.** The same declaration always produces the same code, checked by the compiler and by Facet's Roslyn analyzers.

Facet is a general-purpose .NET library. It works the same whether a declaration is written by you, your team or an AI agent.

## :gem: What is a Facet?

Think of your domain model as a **gem with many facets**! Different views for different purposes:
- Public APIs need a facet without sensitive data
- Admin endpoints need a different facet with additional fields
- Database queries need efficient projections

Instead of manually creating each facet, **Facet** auto-generates them from a single source of truth. Generates constructors, projections, reverse mappings, patch, etc...

## :zap: At a Glance

```csharp
using Facet;

public class User
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

// A public API contract: list exactly the members you intend to expose.
[Facet(typeof(User), Include = [nameof(User.Id), nameof(User.FirstName), nameof(User.LastName), nameof(User.Email)])]
public partial record UserResponse;
```

From that one declaration, Facet generates the four properties, a constructor from `User` and a `Projection` expression:

```csharp
// In memory
var response = new UserResponse(user);

// In a LINQ / EF Core query: only Id, FirstName, LastName and Email are selected
var responses = await dbContext.Users
    .Select(UserResponse.Projection)
    .ToListAsync();
```

`PasswordHash`, `CreatedAt` and any property added to `User` later stay out of the contract until someone deliberately adds them to `Include`. See [Explicit inclusion or exclusion?](#explicit-inclusion-or-exclusion) for when to use each style.

## :rocket: Quick Start

**1. Install the package**

```
dotnet add package Facet
```

Add the optional packages you need:

| Package | Add it when you need |
|---------|----------------------|
| `Facet.Extensions` | `ToFacet`, `SelectFacet`, `ToSource` and `ApplyFacet` helpers for any LINQ provider |
| `Facet.Extensions.EFCore` | Async EF Core helpers (`ToFacetsAsync`, `FirstFacetAsync`, `UpdateFromFacet`) and the EF model manifest for `[GenerateDtos]` |
| `Facet.Mapping` | Custom mapping interfaces: `IFacetMapConfiguration`, async mappers, before/after hooks, `IFacetProjectionMapConfiguration` |
| `Facet.Mapping.Expressions` | Transforming predicates and selectors between entities and their facets |
| `Facet.Extensions.EFCore.Mapping` | Async custom mappers (with dependency injection) on EF Core queries |
| `Facet.Dashboard` | A dashboard that visualizes your facets in ASP.NET Core |

**2. Declare a facet** on a `partial` class, record or struct, as shown [above](#zap-at-a-glance).

**3. Build.** The generated code is part of your compilation. To see it as files, follow [Configure generated files output location](docs/12_GeneratedFilesOutput.md).

**4. Use it** through the generated constructor, `Projection`, or the `Facet.Extensions` helpers. The [examples](#books-examples) below cover nested objects, custom mapping, EF Core and more.

## :star: Features

### Code Generation
- Generate DTOs as classes, records, structs, or record structs
- Constructor, static factory, and LINQ projection expression, all generated
- Nested objects and collections mapped automatically
- Preserves XML documentation and data validation attributes

### Mapping & Customization
- Sync and async custom mapping configurations (static or DI-resolved instances)
- Custom reverse mapping config to map back to source
- Include/exclude properties with simple attribute arguments
- **Global Configuration** - override default attribute settings project-wide via MSBuild properties ([docs](docs/21_GlobalConfigurationDefaults.md))
- **`[MapFrom]`** - declarative property renaming with optional reverse mapping and expression support
- **`[MapWhen]`** - conditional mapping based on runtime values, works in SQL projections
- **Before/After hooks** - inject validation, defaults, or computed values around auto-mapping
- **`ConvertEnumsTo`** - convert all enums to `string` or `int` with full round-trip support
- **`CollectionTargetType`** - remap source collection types (e.g. `Collection<T>`) to `List<T>` or any target collection type globally per facet; per-property via `[MapFrom(..., AsCollection = typeof(List<>))]`
- **`GenerateCopyConstructor`** - generate a copy constructor for cloning and MVVM scenarios
- **`GenerateEquality`** - generate value-based `Equals`, `GetHashCode`, `==`, `!=` for class DTOs
- **`SetAccessor`** - force `{ get; init; }` or `{ get; set; }` on all generated properties for immutable / mutable variants

### Advanced Features
- **Multi-source mapping** — a single target class can carry multiple `[Facet]` attributes, each mapping from a different source type; produces per-source constructors, projections (`ProjectionFrom{Source}`), and reverse-mapping methods (`To{Source}()`)
- **`[Flatten]`** - collapse nested object graphs into top-level properties
- **`[Wrapper]`** - reference-based delegation for facades, ViewModels, and decorators
- **`[GenerateDtos]`** - auto-generate full CRUD DTO sets (Create, Update, Response, Query, Upsert, Patch)
- **Source signature tracking** - compile-time warning when a source entity's structure changes
- **Inheritance** - traverses base classes; suppresses duplicates when facets inherit base types
- **Expression transformation** - remap predicates and selectors from entity types to their projections

### Integration
- Full **Entity Framework Core** support — automatic navigation loading, no `.Include()` required
- Works with any LINQ provider via `Facet.Extensions`
- Async EF Core variants with cancellation token support
- Custom async mappers with dependency injection for mappings that require I/O
- Supports **.NET 8, .NET 9, .NET 10, and .NET 11**
- Zero runtime cost, no reflection, everything generated at compile time

## :shield: Why Declarative, Compile-Time Generation?

- **The compiler checks the declaration.** A misspelled member in `Include` or `Exclude` is an error (FAC004), a facet type that is not `partial` is an error (FAC003), and combining `Include` with `Exclude` is an error (FAC009). Using `nameof(...)` keeps member references rename-safe.
- **One declaration, consistent code paths.** The constructor, `FromSource`, `Projection` and (optionally) `ToSource` are generated from the same declaration, so in-memory mapping and query projection are produced from one definition instead of being maintained separately. Custom `Configuration.Map` logic runs in constructors only; use `[MapFrom]` expressions or `IFacetProjectionMapConfiguration` for values that must also appear in `Projection` (see [Custom Mapping](docs/04_CustomMapping.md#projection-mapping-ifacetprojectionmapconfiguration)).
- **Generated code is inspectable.** It is plain C#. You can [write it to disk](docs/12_GeneratedFilesOutput.md), review it and debug it.
- **Model drift becomes visible.** With an opt-in `SourceSignature`, a change to the members a facet tracks raises warning FAC022 until someone acknowledges it ([Source Signature](docs/16_SourceSignature.md)). For `[GenerateDtos]`, an EF model manifest makes a stale or missing model entry a build diagnostic (FAC105, FAC106).
- **Analyzer rules cover the configuration.** See the [Analyzer Rules](docs/13_AnalyzerRules.md) for the full list.

### Explicit inclusion or exclusion?

Facet supports two ways to select members, and they behave differently when the source model grows:

| | `Include = [...]` (explicit) | Exclude list (implicit) |
|---|---|---|
| A property added to the source later | Not exposed until it is added to `Include` | Exposed automatically, in the type and in `Projection` |
| Typical use | Public API responses, contracts consumed by other teams or services, anything near sensitive data | Internal read models, admin views, DTOs intended to mirror the entity |
| Maintenance cost | New fields must be added deliberately | New sensitive fields must be excluded deliberately |

```csharp
// Explicit: new User properties never leak into this public contract.
[Facet(typeof(User), Include = [nameof(User.Id), nameof(User.FirstName), nameof(User.LastName), nameof(User.Email)])]
public partial record UserResponse;

// Implicit: everything except PasswordHash, including properties added later.
[Facet(typeof(User), nameof(User.PasswordHash))]
public partial record UserAdminView;
```

Neither style is right for every DTO. Exclusion is less work when a DTO is meant to follow the entity, while explicit inclusion makes every exposed member a reviewed decision. When you use exclusion for a contract that matters, adding a `SourceSignature` makes Facet warn (FAC022) whenever the set of included members changes, including when a new property appears on the source.

## :robot: Facet in Agentic and Spec-Driven Development

AI coding agents have made code cheap to produce. They have not made it cheap to own: every generated line still has to be reviewed, tested and kept consistent as the domain model changes. DTOs, mapping methods and projections are exactly the kind of repetitive code where small inconsistencies creep in, whether a person or an agent writes them.

Facet changes what an agent needs to write:

| Approach | What gets written | What you review and maintain |
|---|---|---|
| Agent writes mapping code | DTO classes, constructors or mapping methods, `Select` projections, reverse mappings | All of it, for every DTO, after every model change |
| Agent writes a Facet declaration | One attribute naming the source type, the members and any nested facets | The declaration |
| Facet's source generator implements it | Constructors, `FromSource`, `Projection`, `ToSource`, generated at compile time | Nothing by hand; the output is regenerated on every build |

The agent expresses *transformation intent*. The source generator turns that intent into an implementation deterministically, so the same declaration produces the same code no matter who or what wrote it. Agent-written declarations go through the same guardrails as hand-written ones: compiler errors for invalid member names, `nameof` references, analyzer diagnostics, optional source signature tracking, and generated code you can inspect.

In spec-driven development, a specification usually lists the fields a contract exposes, the fields it must not expose, and how it is queried. A Facet declaration maps closely to that list, which makes it straightforward to review against the specification. A successful build only shows that a declaration is valid. It does not show that the contract matches the specification, so acceptance tests are still needed.

## :jigsaw: Official Agent Skill

Facet provides an official [agent skill](https://github.com/Tim-Maes/Facet/tree/master/skills/facet) that follows the open [Agent Skills specification](https://agentskills.io/specification). It teaches compatible coding agents, such as Claude Code, OpenAI Codex, GitHub Copilot and OpenCode, how to use Facet well: checking the installed version, choosing between explicit inclusion and exclusion, keeping projections database-translatable, resolving Facet diagnostics, and recognizing when a hand-written DTO is the better choice.

```
npx skills add Tim-Maes/Facet --skill facet
```

The skill is optional and separate from the NuGet packages. It guides the agent; it does not change what Facet generates. The [Agent Skills guide](https://github.com/Tim-Maes/Facet/blob/master/docs/22_AgentSkills.md) covers installation for each agent, manual installation, updating, and example prompts.

## :clipboard: Documentation

- **[Documentation & Guides](https://github.com/Tim-Maes/Facet/wiki)**
- **[Facet Dashboard](https://github.com/Tim-Maes/Facet/tree/master/src/Facet.Dashboard)**
- [What is being generated?](docs/07_WhatIsBeingGenerated.md)
- [Configure generated files output location](docs/12_GeneratedFilesOutput.md)
- [Global configuration defaults](docs/21_GlobalConfigurationDefaults.md) - Override attribute defaults project-wide
- [Analyzer rules](docs/13_AnalyzerRules.md)
- [Agent Skills guide](https://github.com/Tim-Maes/Facet/blob/master/docs/22_AgentSkills.md) - Use the official Facet skill with AI coding agents
- [Changelog](CHANGELOG.md)

## :books: Examples

 <details>
    <summary>Define Facets</summary>
   

  ```csharp
 // Example domain models:

  public class User
  {
      public int Id { get; set; }
      public string FirstName { get; set; }
      public string LastName { get; set; }
      public string Email { get; set; }
      public string PasswordHash { get; set; }
      public DateTime DateOfBirth { get; set; }
      public decimal Salary { get; set; }
      public string Department { get; set; }
      public bool IsActive { get; set; }
      public Address HomeAddress { get; set; }
      public Company Employer { get; set; }
      public List<Project> Projects { get; set; }
      public DateTime CreatedAt { get; set; }
      public string InternalNotes { get; set; }
  }

  public class Address
  {
      public string Street { get; set; }
      public string City { get; set; }
      public string State { get; set; }
      public string ZipCode { get; set; }
  }

  public class Company
  {
      public int Id { get; set; }
      public string Name { get; set; }
      public Address Headquarters { get; set; }
  }

  public class Project
  {
      public int Id { get; set; }
      public string Name { get; set; }
      public DateTime StartDate { get; set; }
  }
```

Create focused facets for different scenarios:

```csharp
  // 1. Public API - Exclude all sensitive data
  [Facet(typeof(User),
      exclude: [nameof(User.PasswordHash), nameof(User.Salary), nameof(User.InternalNotes)])]
  public partial record UserPublicDto;

  // 2. Contact Information - Include only specific properties
  [Facet(typeof(User),
      Include = [nameof(User.FirstName), nameof(User.LastName), nameof(User.Email), nameof(User.Department)])]
  public partial record UserContactDto;

  // 3. Query/Filter DTO - Make all properties nullable
  [Facet(typeof(User),
      Include = [nameof(User.FirstName), nameof(User.LastName), nameof(User.Email), nameof(User.Department), nameof(User.IsActive)],
      NullableProperties = true,
      GenerateToSource = false)]
  public partial record UserFilterDto;

  // 4. Validation-Aware DTO - Copy data annotations
  [Facet(typeof(User),
      Include = [nameof(User.FirstName), nameof(User.LastName), nameof(User.Email)],
      CopyAttributes = true)]
  public partial record UserRegistrationDto;

  // 5. Nested Objects - Single nested facet
  [Facet(typeof(Address))]
  public partial record AddressDto;

  [Facet(typeof(User),
      Include = [nameof(User.Id), nameof(User.FirstName), nameof(User.LastName), nameof(User.HomeAddress)],
      NestedFacets = [typeof(AddressDto)])]
  public partial record UserWithAddressDto;
  // Address -> AddressDto automatically
  // Type-safe nested mapping

  // 6. Complex Nested - Multiple nested facets
  [Facet(typeof(Company), NestedFacets = [typeof(AddressDto)])]
  public partial record CompanyDto;

  [Facet(typeof(User),
      exclude: [nameof(User.PasswordHash), nameof(User.Salary), nameof(User.InternalNotes)],
      NestedFacets = [typeof(AddressDto), typeof(CompanyDto)])]
  public partial record UserDetailDto;
  // Multi-level nesting supported

  // 7. Collections - Automatic collection mapping, with type override support
  [Facet(typeof(Project))]
  public partial record ProjectDto;

  [Facet(typeof(User),
      Include = [nameof(User.Id), nameof(User.FirstName), nameof(User.LastName), nameof(User.Projects)],
      NestedFacets = [typeof(ProjectDto)])]
  public partial record UserWithProjectsDto;
  // List<Project> -> List<ProjectDto> automatically!
  // All standard collections supported: List, Array, ICollection, IEnumerable, IReadOnlyList, IReadOnlyCollection
  // System.Collections.Immutable support: ImmutableList, ImmutableArray, ImmutableHashSet, etc.
  // Custom collections work automatically via interface detection

  // 7b. Collection type override - remap Collection<T> (EF Core) to List<T> in DTOs
  [Facet(typeof(User),
      NestedFacets = [typeof(ProjectDto)],
      CollectionTargetType = typeof(List<>))]
  public partial record UserListDto;
  // Collection<Project> on entity -> List<ProjectDto> in DTO
  // ToSource() restores the original Collection<T> automatically

  // 8. Everything Combined
  [Facet(typeof(User),
      exclude: [nameof(User.PasswordHash), nameof(User.Salary), nameof(User.InternalNotes)],
      NestedFacets = [typeof(AddressDto), typeof(CompanyDto), typeof(ProjectDto)],
      CopyAttributes = true)]
  public partial record UserCompleteDto;
  // Excludes sensitive fields
  // Maps nested Address and Company objects
  // Maps Projects collection (List<Project> -> List<ProjectDto>)
  // Copies validation attributes
  // Ready for production APIs
```

</details>

<details>
<summary>Basic Projection of Facets</summary>

```csharp
[Facet(typeof(User))]
public partial class UserFacet { }

// Map your source to facet
var userFacet = user.ToFacet<UserFacet>();
var userFacet = user.ToFacet<User, UserFacet>(); //Much faster

// Map back to source
var user = userFacet.ToSource<User>();
var user = userFacet.ToSource<UserFacet, User>(); //Much faster

// Patch only changed properties back to source
user.ApplyFacet(userFacet);
user.ApplyFacet<User, UserFacet>(userFacet); // Much faster

// Patch with change tracking
var result = user.ApplyFacetWithChanges<User, UserFacet>(userFacet);
bool hasChanges = result.HasChanges; // result.ChangedProperties lists the property names

// LINQ queries
var users = users.SelectFacets<UserFacet>();
var users = users.SelectFacets<User, UserFacet>(); //Much faster
```
</details>

<details>
  <summary>Custom Sync Mapping</summary>
  
```csharp
public class UserMapper : IFacetMapConfiguration<User, UserDto>
{
    public static void Map(User source, UserDto target)
    {
        target.FullName = $"{source.FirstName} {source.LastName}";
        target.Age = CalculateAge(source.DateOfBirth);
    }
}

[Facet(typeof(User), Configuration = typeof(UserMapper))]
public partial class UserDto 
{
    public string FullName { get; set; }
    public int Age { get; set; }
}
```

> `Map` runs in the generated constructors and `FromSource`, not in the `Projection` expression, because arbitrary method calls cannot be translated to SQL. Values that must also be filled by `Projection` belong in a `[MapFrom]` expression or an [`IFacetProjectionMapConfiguration`](docs/04_CustomMapping.md#projection-mapping-ifacetprojectionmapconfiguration).
</details>

<details>
  <summary>Custom Reverse Mapping with ToSourceConfiguration</summary>

When `GenerateToSource = true`, Facet generates a `ToSource()` method that maps the DTO back to the source entity. Use `ToSourceConfiguration` to hook in custom logic for properties that need special treatment on the reverse path, for example, serialising a parsed object back to a JSON column.

```csharp
// Entity with a JSON-stored column
public class UnitEntity
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string PrinterSettingsJson { get; set; }  // Stored as JSON in DB
}

// Forward mapper: Entity > DTO (parse the JSON)
public class UnitDtoForwardConfig : IFacetMapConfiguration<UnitEntity, UnitDto>
{
    public static void Map(UnitEntity source, UnitDto target)
        => target.PrinterSettings = PrinterSettings.Parse(source.PrinterSettingsJson);
}

// Reverse mapper: DTO > Entity (serialise back to JSON)
public class UnitDtoToSourceConfig : IFacetToSourceConfiguration<UnitDto, UnitEntity>
{
    public static void Map(UnitDto facet, UnitEntity target)
        => target.PrinterSettingsJson = facet.PrinterSettings?.ToJson() ?? "{}";
}

[Facet(typeof(UnitEntity),
    nameof(UnitEntity.PrinterSettingsJson),          // exclude raw JSON, DTO uses parsed object
    Configuration = typeof(UnitDtoForwardConfig),
    ToSourceConfiguration = typeof(UnitDtoToSourceConfig),
    GenerateToSource = true)]
public partial class UnitDto
{
    public PrinterSettings? PrinterSettings { get; set; }
}

// Usage
var dto = new UnitDto(entity);           // PrinterSettingsJson > PrinterSettings (parsed)
var entity = dto.ToSource();             // PrinterSettings > PrinterSettingsJson (serialised)
```

The `Map` method in `ToSourceConfiguration` is called **after** all auto-mapped properties are copied, so you only need to handle the properties that require custom logic.

> Both configs can live in the same class by implementing both interfaces.

</details>

<details>
  <summary>Property Mapping with [MapFrom]</summary>

Rename properties declaratively without custom mapping configurations:

```csharp
public class User
{
    public int Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
}

[Facet(typeof(User), GenerateToSource = true)]
public partial class UserDto
{
    // Type-safe property rename with reverse mapping
    [MapFrom(nameof(User.FirstName), Reversible = true)]
    public string Name { get; set; } = string.Empty;

    // Rename multiple properties
    [MapFrom(nameof(User.LastName), Reversible = true)]
    public string FamilyName { get; set; } = string.Empty;

    // Computed expression (not reversible)
    [MapFrom("FirstName + \" \" + LastName")]
    public string FullName { get; set; } = string.Empty;
}

// Usage
var user = new User { Id = 1, FirstName = "John", LastName = "Doe", Email = "john@example.com" };
var dto = new UserDto(user);
// dto.Name = "John" (mapped from FirstName)
// dto.FamilyName = "Doe" (mapped from LastName)
// dto.FullName = "John Doe" (computed expression)

// Reverse mapping works automatically
var entity = dto.ToSource();
// entity.FirstName = "John" (mapped from Name)
// entity.LastName = "Doe" (mapped from FamilyName)

// Projections also work
var dtos = users.SelectFacet<UserDto>().ToList();
```

#### Controlling Reversibility and Projection Inclusion

```csharp
[Facet(typeof(User), GenerateToSource = true)]
public partial class UserDto
{
    // Reversible mapping (included in ToSource) - opt-in
    [MapFrom(nameof(User.FirstName), Reversible = true)]
    public string Name { get; set; } = string.Empty;

    // Default: not reversible (one-way, source → DTO only)
    [MapFrom(nameof(User.LastName))]
    public string DisplayName { get; set; } = string.Empty;

    // Exclude from EF Core projection (for client-side computed values)
    [MapFrom("Name.ToUpper()", IncludeInProjection = false)]
    public string UpperName { get; set; } = string.Empty;
}
```

#### When to Use MapFrom vs Custom Configuration

| Use Case | MapFrom | Custom Config |
|----------|---------|---------------|
| Simple property rename | :white_check_mark: Best choice | Overkill |
| Multiple renames | :white_check_mark: Best choice | Overkill |
| Computed values (expressions) | :white_check_mark: Supported | Alternative |
| Async operations | :x: | :white_check_mark: Required |
| Complex transformations | :x: | :white_check_mark: Required |

**Note**: MapFrom and custom configurations can be combined. Auto-generated mappings (including MapFrom) are applied first, then the custom mapper is called.

</details>

<details>
  <summary>Conditional Mapping with [MapWhen]</summary>

Map properties only when specific conditions are met. Perfect for status-dependent fields, null checks, or role-based data exposure:

```csharp
public class Order
{
    public int Id { get; set; }
    public OrderStatus Status { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? TrackingNumber { get; set; }
    public bool IsActive { get; set; }
    public string? Email { get; set; }
}

[Facet(typeof(Order))]
public partial class OrderDto
{
    // Only map when status is Completed
    [MapWhen("Status == OrderStatus.Completed")]
    public DateTime? CompletedAt { get; set; }

    // Only map when not cancelled
    [MapWhen("Status != OrderStatus.Cancelled")]
    public string? TrackingNumber { get; set; }

    // Boolean condition
    [MapWhen("IsActive")]
    public string? Email { get; set; }
}

// Usage
var order = new Order
{
    Id = 1,
    Status = OrderStatus.Completed,
    CompletedAt = DateTime.Now,
    IsActive = true,
    Email = "user@example.com"
};

var dto = new OrderDto(order);
// dto.CompletedAt = DateTime.Now (condition true)
// dto.Email = "user@example.com" (IsActive is true)

var pendingOrder = new Order { Status = OrderStatus.Pending, Email = "test@example.com" };
var pendingDto = new OrderDto(pendingOrder);
// pendingDto.CompletedAt = null (condition false)
```

#### Multiple Conditions (AND Logic)

```csharp
[Facet(typeof(Order))]
public partial class SecureOrderDto
{
    // Both conditions must be true
    [MapWhen("IsActive")]
    [MapWhen("Status == OrderStatus.Completed")]
    public DateTime? CompletedAt { get; set; }
}
```

#### Supported Conditions

- **Boolean**: `[MapWhen("IsActive")]`
- **Equality**: `[MapWhen("Status == OrderStatus.Completed")]`
- **Inequality**: `[MapWhen("Status != OrderStatus.Cancelled")]`
- **Null checks**: `[MapWhen("Email != null")]`
- **Comparisons**: `[MapWhen("Age >= 18")]`
- **Negation**: `[MapWhen("!IsDeleted")]`

#### Works with EF Core Projections

```csharp
var orders = await dbContext.Orders
    .Where(o => o.IsActive)
    .SelectFacet<OrderDto>()  // Conditions included in SQL
    .ToListAsync();
```

</details>

<details>
  <summary>Before/After Mapping Hooks</summary>

Run custom logic before and/or after the automatic property mapping. Perfect for validation, setting defaults, and computing derived values:

```csharp
using Facet.Mapping;

// BeforeMap - runs BEFORE properties are copied
public class UserBeforeMapConfig : IFacetBeforeMapConfiguration<User, UserDto>
{
    public static void BeforeMap(User source, UserDto target)
    {
        // Validate input
        if (string.IsNullOrEmpty(source.Email))
            throw new ValidationException("Email is required");
        
        // Set defaults on target
        target.MappedAt = DateTime.UtcNow;
    }
}

// AfterMap - runs AFTER properties are copied
public class UserAfterMapConfig : IFacetAfterMapConfiguration<User, UserDto>
{
    public static void AfterMap(User source, UserDto target)
    {
        // Compute derived values
        target.FullName = $"{target.FirstName} {target.LastName}";
        target.Age = CalculateAge(source.DateOfBirth);
    }
}

// Apply hooks via attribute
[Facet(typeof(User), 
    BeforeMapConfiguration = typeof(UserBeforeMapConfig),
    AfterMapConfiguration = typeof(UserAfterMapConfig))]
public partial class UserDto
{
    public DateTime MappedAt { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int Age { get; set; }
}
```

#### Combined Hooks

Use `IFacetMapHooksConfiguration` for both before and after logic in one class:

```csharp
public class UserMappingHooks : IFacetMapHooksConfiguration<User, UserDto>
{
    public static void BeforeMap(User source, UserDto target)
    {
        target.MappedAt = DateTime.UtcNow;
    }
    
    public static void AfterMap(User source, UserDto target)
    {
        target.FullName = $"{target.FirstName} {target.LastName}";
    }
}

[Facet(typeof(User), 
    BeforeMapConfiguration = typeof(UserMappingHooks),
    AfterMapConfiguration = typeof(UserMappingHooks))]
public partial class UserDto { }
```

#### Async Hooks with Dependency Injection

```csharp
public class UserEnrichmentHook : IFacetAfterMapConfigurationAsyncInstance<User, UserDto>
{
    private readonly IProfileService _profileService;
    
    public UserEnrichmentHook(IProfileService profileService)
    {
        _profileService = profileService;
    }
    
    public async Task AfterMapAsync(User source, UserDto target, CancellationToken ct = default)
    {
        target.ProfileUrl = await _profileService.GetProfileUrlAsync(source.Id, ct);
    }
}
```

#### When to Use Each Hook

| Hook | When Called | Use Case |
|------|-------------|----------|
| BeforeMap | Before properties copied | Validation, defaults, timestamps |
| AfterMap | After properties copied | Computed values, transformations |
| Configuration (Map) | After mapping | Simple computed properties |

**Execution order**: BeforeMap → Property Mapping → Configuration.Map → AfterMap

</details>

<details>
  <summary>Enum Conversion with ConvertEnumsTo</summary>

Automatically convert all enum properties in the source type to `string` or `int` in the generated facet. Perfect for API DTOs, serialization, and frontend consumption:

```csharp
public enum UserStatus { Active, Inactive, Pending, Suspended }

public class User
{
    public int Id { get; set; }
    public string Name { get; set; }
    public UserStatus Status { get; set; }
    public string Email { get; set; }
}

// Convert enums to strings (for JSON APIs)
[Facet(typeof(User), ConvertEnumsTo = typeof(string), GenerateToSource = true)]
public partial class UserStringDto;

// Convert enums to integers (for compact storage)
[Facet(typeof(User), ConvertEnumsTo = typeof(int), GenerateToSource = true)]
public partial class UserIntDto;
```

#### Usage

```csharp
var user = new User { Id = 1, Name = "John", Status = UserStatus.Active, Email = "john@test.com" };

// String conversion
var stringDto = new UserStringDto(user);
stringDto.Status // "Active" (string)

// Int conversion
var intDto = new UserIntDto(user);
intDto.Status // 0 (int)

// Round-trip back to entity
var entity = stringDto.ToSource();
entity.Status // UserStatus.Active (enum)

// Works with LINQ / EF Core projections
var dtos = await dbContext.Users
    .Select(UserStringDto.Projection)
    .ToListAsync();
```

#### Nullable Enum Support

Nullable enum properties preserve nullability:

```csharp
public class Entity
{
    public UserStatus? Status { get; set; }  // Nullable enum
}

[Facet(typeof(Entity), ConvertEnumsTo = typeof(string))]
public partial class EntityDto;
// Status becomes string (null when source is null)

[Facet(typeof(Entity), ConvertEnumsTo = typeof(int))]
public partial class EntityIntDto;
// Status becomes int? (nullable)
```

#### Combining with NullableProperties

```csharp
[Facet(typeof(User), ConvertEnumsTo = typeof(string), NullableProperties = true)]
public partial class UserQueryDto;
// All properties nullable + enums converted to string
```

</details>

<details>
  <summary>Copy Constructor and Value Equality</summary>

Generate a copy constructor for cloning DTOs, and/or value-based equality members for class-based facets:

#### Copy Constructor

```csharp
[Facet(typeof(User), GenerateCopyConstructor = true)]
public partial class UserDto;

// Clone a DTO
var original = new UserDto(user);
var copy = new UserDto(original); // Copy constructor

// Modify the copy without affecting the original
copy.FirstName = "Changed";
original.FirstName; // Still "John"
```

Use cases: MVVM undo/redo, caching snapshots, editing copies while preserving originals.

#### Value Equality

```csharp
[Facet(typeof(User), GenerateEquality = true)]
public partial class UserDto;

var dto1 = new UserDto(user);
var dto2 = new UserDto(user);

dto1 == dto2;          // true — value-based comparison
dto1.Equals(dto2);     // true
dto1.GetHashCode() == dto2.GetHashCode(); // true

// Works in collections
var set = new HashSet<UserDto> { dto1 };
set.Contains(dto2);    // true
```

The generated type implements `IEquatable<T>` with `Equals(T)`, `Equals(object)`, `GetHashCode()`, `==`, and `!=`.

> **Note:** `GenerateEquality` is automatically ignored for record types, which already have built-in value equality.

#### Combining Both

```csharp
[Facet(typeof(User), GenerateCopyConstructor = true, GenerateEquality = true)]
public partial class UserDto;

var original = new UserDto(user);
var copy = new UserDto(original);
original == copy; // true — same values, different instances
```

</details>

<details>
  <summary>Set Accessor Override (SetAccessor)</summary>

Force `{ get; init; }` or `{ get; set; }` on every generated property with a single attribute parameter.

| Value | Accessor | Use case |
|---|---|---|
| `Preserve` *(default)* | Matches source | Normal DTOs |
| `Init` | `{ get; init; }` | Immutable read models |
| `Set` | `{ get; set; }` | Mutable versions of init-only types |

```csharp
public class Order
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public decimal Total { get; set; }
}

// Mutable builder
[Facet(typeof(Order))]
public partial class OrderBuilder;

// Immutable snapshot — all { get; init; }
[Facet(typeof(Order), SetAccessor = PropertySetAccessor.Init)]
public partial class ImmutableOrder;
```

```csharp
var builder = new OrderBuilder { Reference = "ORD-001", Total = 99.99m };
var order = new ImmutableOrder(builder.ToSource());
// order.Reference = "x"; // compile error — init-only
```

See [Set Accessor Override](docs/03_AttributeReference.md#set-accessor-override) for full docs.

</details>

<details>
  <summary>Inheritance Mapping</summary>

Facet fully supports inheritance hierarchies. Properties from base classes are automatically included:

```csharp
// Base domain model
public class User
{
    public int Id { get; set; }
    public string FirstName { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }  // Sensitive
}

// Derived domain model
public class Employee : User
{
    public string Department { get; set; }
    public decimal Salary { get; set; }  // Sensitive
}

// Facet for Employee - includes User properties automatically
[Facet(typeof(Employee), "Password", "Salary")]
public partial class EmployeeDto;

// Generated properties:
// From User: Id, FirstName, Email
// From Employee: Department
// Excluded: Password, Salary
```

#### Facets with Base Classes

Your facet types can also inherit from base classes. Facet won't duplicate inherited properties:

```csharp
// Shared base facet
public abstract class BaseFacet
{
    public int Id { get; set; }
    public bool IsActive { get; set; }
}

// Facet inherits from base - Id and IsActive come from base
[Facet(typeof(Product), "InternalCode")]
public partial class ProductDto : BaseFacet
{
    // Generated: Name, Description, Price
    // Inherited from BaseFacet: Id, IsActive (NOT duplicated)
}
```

#### Generic Base Classes

```csharp
public class BaseEntity<TKey>
{
    public TKey Id { get; set; }
}

public class Category : BaseEntity<uint>
{
    public string Name { get; set; }
}

// Exclude Id from generic base
[Facet(typeof(Category), "Id")]
public partial class UpdateCategoryDto;
// Result: Name only (Id excluded)
```

</details>

<details>
  <summary>Async Mapping for I/O Operations</summary>
  
```csharp
public class UserAsyncMapper : IFacetMapConfigurationAsync<User, UserDto>
{
    public static async Task MapAsync(User source, UserDto target, CancellationToken cancellationToken = default)
    {
        // Async database lookup
        target.ProfilePicture = await GetProfilePictureAsync(source.Id, cancellationToken);
        
        // Async API call
        target.ReputationScore = await CalculateReputationAsync(source.Email, cancellationToken);
    }
}

// Usage
var userDto = await user.ToFacetAsync<User, UserDto, UserAsyncMapper>();
var userDtos = await users.ToFacetsParallelAsync<User, UserDto, UserAsyncMapper>();
```
</details>

<details>
  <summary>Async Mapping with Dependency Injection</summary>
  
```csharp
public class UserAsyncMapperWithDI : IFacetMapConfigurationAsyncInstance<User, UserDto>
{
    private readonly IProfilePictureService _profileService;
    private readonly IReputationService _reputationService;

    public UserAsyncMapperWithDI(IProfilePictureService profileService, IReputationService reputationService)
    {
        _profileService = profileService;
        _reputationService = reputationService;
    }

    public async Task MapAsync(User source, UserDto target, CancellationToken cancellationToken = default)
    {
        // Use injected services
        target.ProfilePicture = await _profileService.GetProfilePictureAsync(source.Id, cancellationToken);
        target.ReputationScore = await _reputationService.CalculateReputationAsync(source.Email, cancellationToken);
    }
}

// Usage with DI
var mapper = new UserAsyncMapperWithDI(profileService, reputationService);
var userDto = await user.ToFacetAsync(mapper);
var userDtos = await users.ToFacetsParallelAsync(mapper);
```
</details>

<details>
  <summary>EF Core Integration</summary>

  #### Forward Mapping (Entity -> Facet)
```csharp
// Async projection directly in EF Core queries
var userDtos = await dbContext.Users
    .Where(u => u.IsActive)
    .ToFacetsAsync<UserDto>();

// LINQ projection for complex queries
var results = await dbContext.Products
    .Where(p => p.IsAvailable)
    .SelectFacet<ProductDto>()
    .OrderBy(dto => dto.Name)
    .ToListAsync();
```

#### Automatic Navigation Property Loading (No .Include() Required!)
```csharp
// Define nested facets
[Facet(typeof(Address))]
public partial record AddressDto;

[Facet(typeof(Company), NestedFacets = [typeof(AddressDto)])]
public partial record CompanyDto;

// Navigation properties are automatically loaded - no .Include() needed!
var companies = await dbContext.Companies
    .Where(c => c.IsActive)
    .SelectFacet<CompanyDto>()
    .ToListAsync();

// The HeadquartersAddress navigation property is automatically included!
// EF Core analyzes the projection expression and generates the necessary JOINs

// This also works with collections:
[Facet(typeof(OrderItem))]
public partial record OrderItemDto;

[Facet(typeof(Order), NestedFacets = [typeof(OrderItemDto), typeof(AddressDto)])]
public partial record OrderDto;

var orders = await dbContext.Orders
    .SelectFacet<OrderDto>()  // Automatically includes Items collection and ShippingAddress!
    .ToListAsync();
```

#### Reverse Mapping (Facet -> Entity)
```csharp
[Facet(typeof(User))]
public partial class UpdateUserDto { }

[HttpPut("{id}")]
public async Task<IActionResult> UpdateUser(int id, UpdateUserDto dto)
{
    var user = await context.Users.FindAsync(id);
    if (user == null) return NotFound();

    // Only updates properties that mutated
    user.UpdateFromFacet(dto, context);

    await context.SaveChangesAsync();
    return NoContent();
}

// With change tracking for auditing
var result = user.UpdateFromFacetWithChanges(dto, context);
if (result.HasChanges)
{
    logger.LogInformation("User {UserId} updated. Changed: {Properties}",
        user.Id, string.Join(", ", result.ChangedProperties));
}
```

#### Advanced: Custom Mappers with EF Core (Facet.Extensions.EFCore.Mapping)

For complex mappings that cannot be expressed as SQL projections (e.g., external service calls, complex type conversions), use the advanced mapping package:

```csharp
// Install: dotnet add package Facet.Extensions.EFCore.Mapping
using Facet.Extensions.EFCore.Mapping;

// Example: Converting separate X, Y properties into a Vector2 type
[Facet(typeof(User), exclude: [nameof(User.X), nameof(User.Y)])]
public partial class UserDto
{
    public Vector2 Position { get; set; }
}

// Static mapper
public class UserMapper : IFacetMapConfigurationAsync<User, UserDto>
{
    public static async Task MapAsync(User source, UserDto target, CancellationToken cancellationToken = default)
    {
        target.Position = new Vector2(source.X, source.Y);
    }
}

// Usage with EF Core queries
var users = await dbContext.Users
    .Where(u => u.IsActive)
    .ToFacetsAsync<User, UserDto, UserMapper>();

// Or with dependency injection
public class UserMapper : IFacetMapConfigurationAsyncInstance<User, UserDto>
{
    private readonly ILocationService _locationService;

    public UserMapper(ILocationService locationService)
    {
        _locationService = locationService;
    }

    public async Task MapAsync(User source, UserDto target, CancellationToken cancellationToken = default)
    {
        target.Position = new Vector2(source.X, source.Y);
        target.Location = await _locationService.GetLocationAsync(source.LocationId);
    }
}

// Usage with DI
var users = await dbContext.Users
    .Where(u => u.IsActive)
    .ToFacetsAsync<User, UserDto>(userMapper);
```

**Note**: Custom mapper methods materialize the query first (execute SQL), then apply your custom logic. All matching properties are auto-mapped first.

</details>

<details>
  <summary>Automatic CRUD DTO Generation with [GenerateDtos]</summary>
  
Generate standard Create, Update, Response, Query, Upsert, and Patch DTOs automatically:

```csharp
// Generate all standard CRUD DTOs
[GenerateDtos(Types = DtoTypes.All, OutputType = OutputType.Record)]
public class User
{
    public int Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Auto-generates:
// - CreateUserRequest (excludes Id)
// - UpdateUserRequest (includes Id)  
// - UserResponse (includes all)
// - UserQuery (all properties nullable)
// - UpsertUserRequest (includes Id, for create/update operations)
// - UserPatch (Optional<T> properties, for partial updates)
```

`[GenerateDtos]` also supports enum conversion via `ConvertEnumsTo`, just like `[Facet]`:

```csharp
[GenerateDtos(Types = DtoTypes.Response, ConvertEnumsTo = typeof(string))]
public class Order
{
    public OrderStatus Status { get; set; }
}

// Generated: public string Status { get; set; }
```

#### Entities with Smart Exclusions

```csharp
[GenerateDtos(
    Types = DtoTypes.Create | DtoTypes.Update | DtoTypes.Response,
    OutputType = OutputType.Record,
    ExcludeAuditFields = true,
    ExcludeProperties = [nameof(Product.Password)])]
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Password { get; set; } // Excluded
    public DateTime CreatedAt { get; set; } // Auto-excluded (audit)
    public string CreatedBy { get; set; } // Auto-excluded (audit)
}

// ExcludeAuditFields = true excludes CreatedAt, UpdatedAt, CreatedDate, UpdatedDate,
// CreatedBy, UpdatedBy, CreatedById and UpdatedById.
// (Replaces the obsolete [GenerateAuditableDtos] attribute.)
```

#### Multiple Configurations for Fine-Grained Control
```csharp
// Different exclusions for different DTO types
[GenerateDtos(Types = DtoTypes.Response, ExcludeProperties = [nameof(Schedule.Password), nameof(Schedule.InternalNotes)])]
[GenerateDtos(Types = DtoTypes.Upsert, ExcludeProperties = [nameof(Schedule.Password)])]
public class Schedule
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Password { get; set; } // Excluded from both
    public string InternalNotes { get; set; } // Only excluded from Response
}

// Generates:
// - ScheduleResponse (excludes Password, InternalNotes) 
// - UpsertScheduleRequest (excludes Password, includes InternalNotes)
```
</details>

<details>
  <summary>Flatten nested objects with [Flatten]</summary>

Flatten nested object hierarchies into top-level properties automatically - perfect for API responses, reports, and denormalized views:

```csharp
// Domain models with nested structure
public class Person
{
    public int Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public Address Address { get; set; }
    public ContactInfo ContactInfo { get; set; }
}

public class Address
{
    public string Street { get; set; }
    public string City { get; set; }
    public string ZipCode { get; set; }
    public Country Country { get; set; }
}

public class Country
{
    public string Name { get; set; }
    public string Code { get; set; }
}

public class ContactInfo
{
    public string Email { get; set; }
    public string Phone { get; set; }
}

// Automatically flatten all nested properties
[Flatten(typeof(Person))]
public partial class PersonFlatDto
{
    // Auto-generates:
    // public int Id { get; set; }
    // public string FirstName { get; set; }
    // public string LastName { get; set; }
    // public string AddressStreet { get; set; }
    // public string AddressCity { get; set; }
    // public string AddressZipCode { get; set; }
    // public string AddressCountryName { get; set; }
    // public string AddressCountryCode { get; set; }
    // public string ContactInfoEmail { get; set; }
    // public string ContactInfoPhone { get; set; }
}

// Usage with constructor
var person = new Person
{
    FirstName = "John",
    Address = new Address
    {
        Street = "123 Main St",
        City = "Springfield",
        Country = new Country { Name = "USA", Code = "US" }
    },
    ContactInfo = new ContactInfo { Email = "john@example.com" }
};

var dto = new PersonFlatDto(person);
// dto.AddressStreet = "123 Main St"
// dto.AddressCountryName = "USA"

// Usage with Entity Framework projection
var flatDtos = await dbContext.People
    .Where(p => p.IsActive)
    .Select(PersonFlatDto.Projection)
    .ToListAsync();
```

#### Controlling Depth and Exclusions

```csharp
// Limit flattening depth
[Flatten(typeof(Person), MaxDepth = 2)]
public partial class PersonFlatDepth2Dto
{
    // Includes Address.Street and Address.City
    // Does NOT include Address.Country.* (beyond depth 2)
}

// Exclude specific paths
[Flatten(typeof(Person), nameof(Person.ContactInfo))]
public partial class PersonFlatWithoutContactDto
{
    // All properties except ContactInfo.*
}

[Flatten(typeof(Person), $"{nameof(Person.Address)}.{nameof(Address.Country)}")]
public partial class PersonFlatWithoutCountryDto
{
    // Includes Address.Street, Address.City
    // Excludes Address.Country.*
}
```

#### Naming Strategies

```csharp
// Prefix strategy (default): AddressStreet, AddressCity
[Flatten(typeof(Person), NamingStrategy = FlattenNamingStrategy.Prefix)]
public partial class PersonFlatPrefixDto { }

// Leaf-only strategy: Street, City (may cause collisions)
[Flatten(typeof(Person), NamingStrategy = FlattenNamingStrategy.LeafOnly)]
public partial class PersonFlatLeafDto { }
```

</details>

<details>
  <summary>Reference-based Wrappers with [Wrapper]</summary>

Generate wrapper classes that **delegate** to a source object instead of copying values. Unlike `[Facet]` which creates independent copies, wrappers maintain a reference to the source, so changes propagate:

```csharp
// Domain model
public class User
{
    public int Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }  // Sensitive!
    public decimal Salary { get; set; }   // Sensitive!
}

// Hide sensitive properties with a facade
[Wrapper(typeof(User), nameof(User.Password), nameof(User.Salary))]
public partial class PublicUserWrapper { }

// Usage - changes propagate to source!
var user = new User { Id = 1, FirstName = "John", Password = "secret" };
var wrapper = new PublicUserWrapper(user);

wrapper.FirstName = "Jane";
Console.WriteLine(user.FirstName);  // "Jane" - source is modified!

// Sensitive properties not accessible
// wrapper.Password;  // Compile error
// wrapper.Salary;    // Compile error
```

#### Read-Only Wrappers (Immutable Facades)

```csharp
// Prevent modifications with ReadOnly mode
[Wrapper(typeof(Product), ReadOnly = true)]
public partial class ReadOnlyProductView { }

var product = new Product { Name = "Laptop", Price = 1299.99m };
var view = new ReadOnlyProductView(product);

// Can read
Console.WriteLine(view.Name);

// Cannot write (compile error CS0200)
// view.Name = "Desktop";  // Property is read-only

// Still reflects source changes
product.Name = "Desktop";
Console.WriteLine(view.Name);  // "Desktop"
```

#### Use Cases

- **Facade Pattern**: Hide sensitive/internal properties from API consumers
- **ViewModel Pattern**: Expose domain model subset to UI with live binding
- **Decorator Pattern**: Add behavior without modifying domain models
- **Memory Efficiency**: Avoid duplicating large object graphs
- **Read-only Views**: Immutable facades

#### Wrapper vs Facet

| Aspect | Facet (Value Copy) | Wrapper (Reference) |
|--------|-------------------|---------------------|
| **Data Storage** | Independent copy | Reference to source |
| **Memory** | Duplicates data | No duplication |
| **Changes** | Independent | Synchronized to source |
| **Use Case** | DTOs, EF projections | Facades, ViewModels |

</details>

<details>
  <summary>Source Signature Tracking for Breaking Change Detection</summary>

Track changes to your source entities and get compile-time warnings when the structure changes. This helps prevent unintended API breaking changes when your EF Core models are modified.

#### Basic Usage

```csharp
// Without tracking (default behavior)
[Facet(typeof(User))]
public partial class UserDto;

// With change detection - add a SourceSignature
[Facet(typeof(User), SourceSignature = "a1b2c3d4")]
public partial class UserDto;
```

#### How It Works

1. The signature is an 8-character hash based on property names and types
2. When the source entity changes (properties added/removed/renamed), the hash changes
3. A compile-time warning (FAC022) alerts you to review and acknowledge the change

#### Example Warning

When someone adds a new property to the `User` entity:

```
warning FAC022: Source entity 'User' structure has changed.
Update SourceSignature to 'e5f6g7h8' to acknowledge this change.
```

#### IDE Code Fix

In Visual Studio or Rider, click the lightbulb to automatically update the signature:

**"Update SourceSignature to 'e5f6g7h8'"**

#### Benefits

| Benefit | Description |
|---------|-------------|
| **Prevents data exposure** | New sensitive fields don't silently appear in API responses |
| **Catches breaking changes** | Removed fields are detected before runtime errors |
| **Explicit acknowledgment** | Forces review of changes before they reach production |
| **Opt-in** | Only active when you set a SourceSignature |

#### Workflow

1. During development, use Facet without signatures for flexibility
2. Before release, add `SourceSignature` to lock the API contract
3. When source entities change, the warning reminds you to review
4. Update the signature to acknowledge intentional changes

</details>

## :earth_americas: The Facet Ecosystem

Facet is modular and consists of several NuGet packages:

- **[Facet](https://github.com/Tim-Maes/Facet/blob/master/README.md)**: The core source generator. Generates DTOs, projections, and mapping code.
- **[Facet.Extensions](https://github.com/Tim-Maes/Facet/blob/master/src/Facet.Extensions/README.md)**: Provider-agnostic extension methods for mapping, projecting and patch updates (works with any LINQ provider, no EF Core dependency).
- **[Facet.Mapping](https://github.com/Tim-Maes/Facet/tree/master/src/Facet.Mapping)**: Advanced static mapping configuration support with async capabilities and dependency injection for complex mapping scenarios.
- **[Facet.Mapping.Expressions](https://github.com/Tim-Maes/Facet/blob/master/src/Facet.Mapping.Expressions/README.md)**: Expression tree transformation utilities for transforming predicates, selectors, and business logic between source entities and their Facet projections.
- **[Facet.Extensions.EFCore](https://github.com/Tim-Maes/Facet/tree/master/src/Facet.Extensions.EFCore)**: Async extension methods for Entity Framework Core (requires EF Core 6+).
- **[Facet.Extensions.EFCore.Mapping](https://github.com/Tim-Maes/Facet/tree/master/src/Facet.Extensions.EFCore.Mapping)**: Advanced custom async mapper support for EF Core queries. Enables complex mappings that cannot be expressed as SQL projections 

## Facet Dashboard

Use `Facet.Dashboard` to visualize your Facets!

<img width="1595" height="1311" alt="image" src="https://github.com/user-attachments/assets/af99d28d-d83b-4807-b7c4-8dad192dc9c4" />


## Comparison

| Feature | Facet | AutoMapper | Mapperly | Mapster |
|---------|-------|------------|----------|---------|
| **Generation Time** | Compile | Runtime | Compile | Runtime |
| **EF Core Projections** | :white_check_mark: Auto | :x: Manual | :warning: Manual | :warning: Manual |
| **Navigation Loading** | :white_check_mark: Auto | :x: Manual | :x: Manual | :x: Manual |
| **Flatten/Wrapper/CRUD** | :white_check_mark: Built-in | :x: | :x: | :warning: Limited |
| **Expression Transform** | :white_check_mark: | :x: | :x: | :x: |
| **Breaking Detection** | :white_check_mark: | :x: | :x: | :x: |
| **Conditional Mapping** | :white_check_mark: MapWhen | :warning: Custom | :warning: Custom | :warning: Custom |
| **Before/After Hooks** | :white_check_mark: Built-in | :white_check_mark: | :warning: Manual | :warning: Custom |

**Facet is the only tool that combines compile-time generation with deep EF Core integration.**

## Performance Benchmarks

Note that these are perfomed by using the `<TSource, TDestination>` mapping method overloads wherever possible, as they are significantly faster than the `<TDestination>` versions.

Collection mapping benchmark:

<img width="1649" height="557" alt="image" src="https://github.com/user-attachments/assets/bdb149ca-4ce0-4276-887e-09c206b9323d" />

Nested mappings:

<img width="1298" height="212" alt="image" src="https://github.com/user-attachments/assets/9fd66b64-fe6e-49c0-a0e0-831bcaf1645e" />

## :handshake: Community

- [Contributing Guide](CONTRIBUTING.md)
- [Code of Conduct](CODE_OF_CONDUCT.md)
- [Governance](GOVERNANCE.md)
- [Security Policy](SECURITY.md)
- [Support Guide](SUPPORT.md)
- [Discord](https://discord.gg/yGDBhGuNMB)

## Contributors

Facet wouldn't be the same without these awesome contributors. Thank you!

<a href="https://github.com/Tim-Maes/Facet/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=Tim-Maes/Facet" />
</a>

## 💖 Backers & supporters

<a href="https://github.com/pokeparadox">
  <img src="https://images.weserv.nl/?url=github.com/pokeparadox.png&w=64&h=64&mask=circle" width="64" height="64" />
</a>
