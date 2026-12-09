using Facet.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Facet.Tests.UnitTests.Core.Facet;

public class RecordUserDeclaredEntity
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string Email { get; set; } = string.Empty;
}

[Facet(typeof(RecordUserDeclaredEntity), Include = [nameof(RecordUserDeclaredEntity.Id)], GenerateToSource = true)]
public partial record RecordWithMapFrom
{
    [MapFrom("FirstName + \" \" + LastName")]
    public string DisplayName { get; init; } = string.Empty;

    [MapFrom(nameof(RecordUserDeclaredEntity.FirstName), Reversible = true)]
    public string GivenName { get; init; } = string.Empty;
}

[Facet(typeof(RecordUserDeclaredEntity), Include = [nameof(RecordUserDeclaredEntity.Id), nameof(RecordUserDeclaredEntity.Email)])]
public partial record RecordWithMapWhen
{
    [MapWhen("IsActive")]
    public string? Email { get; init; }
}

[Facet(typeof(RecordUserDeclaredEntity), Include = [nameof(RecordUserDeclaredEntity.Id)], MaxDepth = 0, PreserveReferences = false)]
public partial record RecordWithMapFromNoDepthTracking
{
    [MapFrom("FirstName + \" \" + LastName")]
    public string DisplayName { get; init; } = string.Empty;
}

[Facet(typeof(RecordUserDeclaredEntity), Include = [nameof(RecordUserDeclaredEntity.Id)], GenerateParameterlessConstructor = false)]
public partial record RecordWithMapFromWithoutParameterless
{
    [MapFrom("FirstName + \" \" + LastName")]
    public string DisplayName { get; init; } = string.Empty;

    [MapFrom(nameof(RecordUserDeclaredEntity.LastName), IncludeInProjection = false)]
    public string FamilyName { get; init; } = string.Empty;
}

/// <summary>
/// A <c>partial record</c> facet is generated as a positional record. Properties the user declares in the
/// record body (<c>[MapFrom]</c> / <c>[MapWhen]</c>) must not also become positional parameters: the body
/// declaration hides the parameter (CS8907) and the generated constructor would leave the property unset.
/// </summary>
public class RecordUserDeclaredMemberTests
{
    private static readonly RecordUserDeclaredEntity Entity = new()
    {
        Id = 7,
        FirstName = "Ada",
        LastName = "Lovelace",
        IsActive = true,
        Email = "ada@example.com",
    };

    [Fact]
    public void Constructor_PopulatesMapFromProperties()
    {
        var dto = new RecordWithMapFrom(Entity);

        dto.Id.Should().Be(7);
        dto.DisplayName.Should().Be("Ada Lovelace");
        dto.GivenName.Should().Be("Ada");
    }

    [Fact]
    public void Projection_PopulatesMapFromProperties()
    {
        var dto = new[] { Entity }.AsQueryable().Select(RecordWithMapFrom.Projection).Single();

        dto.Id.Should().Be(7);
        dto.DisplayName.Should().Be("Ada Lovelace");
        dto.GivenName.Should().Be("Ada");
    }

    [Fact]
    public void ToFacet_PopulatesMapFromProperties()
    {
        var dto = Entity.ToFacet<RecordUserDeclaredEntity, RecordWithMapFrom>();

        dto.DisplayName.Should().Be("Ada Lovelace");
    }

    [Fact]
    public void ToSource_MapsReversibleMapFromBack()
    {
        var entity = new RecordWithMapFrom(Entity).ToSource();

        entity.Id.Should().Be(7);
        entity.FirstName.Should().Be("Ada");
    }

    [Fact]
    public void Constructor_AppliesMapWhenCondition()
    {
        new RecordWithMapWhen(Entity).Email.Should().Be("ada@example.com");

        var inactive = new RecordUserDeclaredEntity { Id = 1, IsActive = false, Email = "x@example.com" };
        new RecordWithMapWhen(inactive).Email.Should().BeNullOrEmpty("the condition is false, so the source value is not mapped");
    }

    [Fact]
    public void Constructor_WithoutDepthTracking_PopulatesMapFromProperties()
    {
        new RecordWithMapFromNoDepthTracking(Entity).DisplayName.Should().Be("Ada Lovelace");
    }

    [Fact]
    public void PositionalProjection_WithoutParameterlessConstructor_UsesInitializerForUserDeclaredMembers()
    {
        var dto = new[] { Entity }.AsQueryable().Select(RecordWithMapFromWithoutParameterless.Projection).Single();

        dto.Id.Should().Be(7);
        dto.DisplayName.Should().Be("Ada Lovelace");
        dto.FamilyName.Should().BeEmpty("IncludeInProjection = false keeps the member out of the projection");

        new RecordWithMapFromWithoutParameterless(Entity).FamilyName.Should().Be("Lovelace");
    }

    [Fact]
    public void Generator_DoesNotEmitPositionalParametersForUserDeclaredMembers()
    {
        var (generated, diagnostics) = Run("""
            namespace RecordUserDeclared;

            public class Person
            {
                public int Id { get; set; }
                public string FirstName { get; set; } = "";
                public string LastName { get; set; } = "";
                public bool IsActive { get; set; }
            }

            [global::Facet.Facet(typeof(Person), Include = [nameof(Person.Id), nameof(Person.FirstName)])]
            public partial record PersonDto
            {
                [global::Facet.MapFrom("FirstName + \" \" + LastName")]
                public string DisplayName { get; init; } = string.Empty;

                [global::Facet.MapWhen("IsActive")]
                public string? FirstName { get; init; }
            }

            [global::Facet.Facet(typeof(Person), Include = [nameof(Person.Id)], GenerateParameterlessConstructor = false)]
            public partial record PersonPositionalDto
            {
                [global::Facet.MapFrom("FirstName + \" \" + LastName")]
                public string DisplayName { get; init; } = string.Empty;
            }
            """);

        diagnostics.Should().NotContain(d => d.Contains("CS8907"));
        diagnostics.Should().NotContain(d => d.Contains("error"));
        generated.Should().Contain("partial record PersonDto(int Id);");
        generated.Should().Contain("partial record PersonPositionalDto(int Id);");
    }

    [Fact]
    public void Generator_RecordWithOnlyUserDeclaredMembers_Compiles()
    {
        var (generated, diagnostics) = Run("""
            namespace RecordUserDeclared;

            public class Person
            {
                public int Id { get; set; }
                public string FirstName { get; set; } = "";
                public string LastName { get; set; } = "";
            }

            [global::Facet.Facet(typeof(Person), Include = [])]
            public partial record PersonNameDto
            {
                [global::Facet.MapFrom("FirstName + \" \" + LastName")]
                public string DisplayName { get; init; } = string.Empty;
            }
            """);

        diagnostics.Should().NotContain(d => d.Contains("error") || d.Contains("CS8907"));
        generated.Should().Contain("partial record PersonNameDto();");
    }

    private static (string Generated, IReadOnlyList<string> Diagnostics) Run(string source)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
            .Select(assembly => assembly.Location)
            .Append(typeof(FacetAttribute).Assembly.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(location => (MetadataReference)MetadataReference.CreateFromFile(location))
            .ToList();

        var compilation = CSharpCompilation.Create(
            "RecordUserDeclaredMembers",
            [CSharpSyntaxTree.ParseText(source, parseOptions)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new FacetGenerator().AsSourceGenerator()],
            parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);

        var generated = string.Join("\n", output.SyntaxTrees.Skip(1).Select(tree => tree.ToString()));
        var diagnostics = driver.GetRunResult().Diagnostics
            .Concat(output.GetDiagnostics())
            .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
            .Select(diagnostic => diagnostic.ToString())
            .ToList();

        return (generated, diagnostics);
    }
}
