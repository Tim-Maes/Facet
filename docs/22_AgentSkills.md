# Using Facet with AI Coding Agents: the Official Agent Skill

Facet provides an official **agent skill** that helps AI coding agents use Facet correctly in your projects. This guide explains what the skill is, how to install it for different agents, and how to use it.

Using the skill is entirely optional. Facet works the same with or without it.

## What is an agent skill?

An agent skill is a folder of instructions (a `SKILL.md` file plus optional reference files) that a coding agent loads when a task matches the skill's description. The format is defined by the open [Agent Skills specification](https://agentskills.io/specification) and is supported by several coding agents.

Skills use *progressive disclosure*: the agent first sees only the skill's name and description, loads the main `SKILL.md` when a task is relevant, and opens individual reference files only when it needs them.

## What the Facet skill provides

The skill lives in the repository at [`skills/facet`](https://github.com/Tim-Maes/Facet/tree/master/skills/facet):

```
skills/facet/
├── SKILL.md                     # decision rules, workflow, validation checklist
└── references/
    ├── getting-started.md       # detecting Facet and its version, packages, project-wide defaults
    ├── dto-generation.md        # [Facet], nested facets, records vs classes, [GenerateDtos], [Flatten], [Wrapper]
    ├── mapping.md               # [MapFrom], [MapWhen], custom configurations, hooks, reverse mapping
    ├── projections.md           # Projection, query translation, IFacetProjectionMapConfiguration
    ├── efcore.md                # Facet.Extensions.EFCore, EF model manifest
    ├── diagnostics.md           # every FAC diagnostic with its correct fix
    └── best-practices.md        # contract design trade-offs and a review checklist
```

It teaches an agent to:

- check whether Facet is installed, which version and packages are used, and whether project-wide `Facet_*` defaults apply;
- decide whether Facet fits a requested transformation, and say so when a hand-written DTO is the better choice;
- write the smallest declaration that meets a requirement, preferring explicit `Include` for public and security-sensitive contracts;
- keep values that queries need inside the `Projection` (`[MapFrom]`, `IFacetProjectionMapConfiguration`) rather than in imperative `Map` code;
- resolve Facet diagnostics at their cause instead of suppressing them, and never edit generated code;
- validate the generated contract against the requirement, not just against a successful build.

## The skill and the NuGet package are separate

| | Facet NuGet packages | Facet agent skill |
|---|---|---|
| What it is | The source generator, analyzers and runtime helpers | Markdown instructions for a coding agent |
| Where it goes | Your project's package references | Your agent's skills folder (per project or per user) |
| Affects your build | Yes: generates code at compile time | No: it only guides the agent |
| Required | Yes, to use Facet | No |

The skill does not make Facet "AI-powered". The generated code is produced by the same deterministic source generator whether a declaration was written by a person or an agent. The skill only helps the agent write good declarations.

## Installation

The skill is a plain folder, so every method below ends with a copy of `skills/facet` in a location your agent reads. Project-level installation (committed to your repository) shares the skill with your team and with cloud agents; user-level installation makes it available in all of your projects on one machine.

> The skill is written for Facet 6.8.0 and tells agents to check the installed version before using a feature. If your project uses an older Facet version, the agent is instructed to use only the features that version provides.

### Option 1: the `skills` CLI (several agents)

The [`skills`](https://github.com/vercel-labs/skills) command-line tool installs skills from a GitHub repository for many agents, and requires Node.js. It discovers skills in the repository's `skills/` folder.

```
npx skills add Tim-Maes/Facet --skill facet
```

The tool detects installed agents and asks which to install for. Useful options:

| Option | Effect |
|---|---|
| `-a, --agent <id>` | Install for a specific agent, for example `claude-code`, `codex`, `github-copilot`, `opencode`; repeat it for several agents |
| `-g, --global` | Install for your user instead of the current project |
| `-y, --yes` | Skip prompts |
| `-l, --list` | List the skills in the repository without installing |
| `--copy` | Copy the files instead of creating symbolic links |

Examples:

```
npx skills add Tim-Maes/Facet --skill facet --agent claude-code
npx skills add Tim-Maes/Facet --skill facet --global
```

Manage installed skills:

```
npx skills list
npx skills update facet
npx skills remove facet
```

A project install places the skill in `.agents/skills/facet/` (read by Codex, GitHub Copilot and OpenCode) and, for Claude Code, links it into `.claude/skills/facet/`. The tool records installed skills in `skills-lock.json`; commit it together with the skill folders so your team gets the same version. The paths the tool uses per agent are listed in its [agents documentation](https://github.com/vercel-labs/skills/blob/main/docs/agents.md).

### Option 2: GitHub CLI (`gh skill`, preview)

GitHub CLI includes a `gh skill` command (in preview at the time of writing) that installs skills following the Agent Skills layout:

```
gh skill install Tim-Maes/Facet facet
```

See the [`gh skill install` manual](https://cli.github.com/manual/gh_skill_install) for the `--agent` and `--scope` options. Because the command is in preview, check its current behavior before relying on it in scripts.

### Option 3: manual installation (any compatible agent)

Copy the `skills/facet` folder, including `references/`, into your agent's skills folder. The folder must be named `facet` to match the skill's `name`.

```powershell
git clone --depth 1 https://github.com/Tim-Maes/Facet.git facet-repo
Copy-Item -Recurse facet-repo/skills/facet .claude/skills/facet   # choose the target folder from the table below
Remove-Item -Recurse -Force facet-repo
```

```bash
git clone --depth 1 https://github.com/Tim-Maes/Facet.git facet-repo
mkdir -p .claude/skills && cp -R facet-repo/skills/facet .claude/skills/facet   # choose the target folder from the table below
rm -rf facet-repo
```

To pin a version, check out a release tag instead of the default branch. To update, replace the folder with a newer copy; to remove the skill, delete the folder.

### Where each agent looks for skills

| Agent | Project level | User level | Check that it loaded |
|---|---|---|---|
| [Claude Code](https://code.claude.com/docs/en/skills) | `.claude/skills/facet/` | `~/.claude/skills/facet/` | Run `/skills`, or ask "What skills are available?". You can invoke it directly with `/facet`. |
| [OpenAI Codex](https://developers.openai.com/codex/skills) | `.agents/skills/facet/` | `~/.agents/skills/facet/` | Run `/skills`, or mention it with `$facet`. |
| [GitHub Copilot](https://docs.github.com/en/copilot/concepts/agents/about-agent-skills) (Copilot CLI, cloud agent, VS Code agent mode) | `.github/skills/facet/`, `.agents/skills/facet/` or `.claude/skills/facet/` | `~/.copilot/skills/facet/` or `~/.agents/skills/facet/` | Copilot CLI: `/skills list`. VS Code: type `/` in chat. |
| [OpenCode](https://opencode.ai/docs/skills) | `.opencode/skills/facet/`, `.agents/skills/facet/` or `.claude/skills/facet/` | `~/.config/opencode/skills/facet/`, `~/.agents/skills/facet/` or `~/.claude/skills/facet/` | Ask the agent which skills it has. |

`.agents/skills/` is read by Codex, GitHub Copilot and OpenCode; `.claude/skills/` is read by Claude Code, GitHub Copilot and OpenCode. Agents generally pick up new or changed skills automatically; if one does not appear, start a new session. Other tools that implement the Agent Skills specification can use the same folder; consult their documentation for the location.

Support for skills, the folder each agent reads and its commands are defined by each tool and change over time. If a location in this table does not work with your agent's version, follow that agent's own documentation.

## Example prompts

The skill activates when a task involves DTOs, mappings or projections in a project that uses Facet. You can also name it explicitly.

- *Create a read-only API contract for the `Customer` entity using Facet. Include only the properties specified in the requirements.*
- *Update the existing `Order` DTOs and projections to accommodate the new domain model while preserving the public API contract.*
- *Implement an EF Core projection using Facet where appropriate, ensuring the query remains database-translatable.*
- *Review the existing Facet declarations for unintended property exposure, unnecessary custom mappings and unresolved compiler diagnostics.*

For the first prompt, expect an `Include`-based declaration and a check of the generated members. For the second, expect the agent to identify the consumers of each DTO before changing it and to report contract changes. For the third, expect `Select(Dto.Projection)` or `SelectFacet`, with computed values expressed as `[MapFrom]` expressions or `IFacetProjectionMapConfiguration`, and a look at the generated SQL. For the fourth, expect a list of findings rather than silent changes.

## Example: from requirement to verified contract

This example shows how Facet fits into spec-driven development, without depending on a particular spec-driven development framework.

```
Business requirement
        ↓
Software specification
        ↓
AI coding agent + Facet skill
        ↓
Declarative Facet definition
        ↓
Deterministic compile-time generation
        ↓
Compiler diagnostics and acceptance tests
```

### 1. Business requirement

> Customer service needs a customer list that shows each customer's name, email address and loyalty tier. Credit limits and internal notes must never leave the back office.

### 2. Specification

```markdown
## CustomerSummaryResponse (GET /api/customers)

Source: Customer entity

| Field       | Type   | Source                            |
|-------------|--------|-----------------------------------|
| Id          | int    | Customer.Id                       |
| DisplayName | string | FirstName + " " + LastName        |
| Email       | string | Customer.Email                    |
| Tier        | string | Customer.Tier (enum name)         |

- Must NOT expose: CreditLimit, InternalNotes, IsDeleted, or any field added to Customer later
  unless this specification is updated.
- Must be produced by a single database query that selects only the listed data.
- Soft-deleted customers are excluded.
```

The entity:

```csharp
public enum LoyaltyTier { Standard, Silver, Gold }

public class Customer
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public LoyaltyTier Tier { get; set; }
    public decimal CreditLimit { get; set; }
    public string? InternalNotes { get; set; }
    public bool IsDeleted { get; set; }
}
```

### 3. Prompt to the agent

> Implement `CustomerSummaryResponse` from `specs/customer-summary.md` using Facet. Use the query in `CustomerEndpoints.List`. Show me the generated members and the SQL, and add a test that fails if a field outside the specification appears.

### 4. Facet declaration

```csharp
using Facet;

[Facet(typeof(Customer),
    Include = [nameof(Customer.Id), nameof(Customer.Email), nameof(Customer.Tier)],
    ConvertEnumsTo = typeof(string))]
public partial class CustomerSummaryResponse
{
    [MapFrom("FirstName + \" \" + LastName")]
    public string DisplayName { get; set; } = string.Empty;
}
```

Each line maps to the specification: `Include` lists the exposed fields (so later additions to `Customer` stay out), `ConvertEnumsTo` turns `Tier` into its name, and `[MapFrom]` computes `DisplayName` in an expression that also works inside queries. A `class` is used so the example works on every Facet version: in Facet 6.8.0 and earlier, a `[MapFrom]` property declared in a `partial record` facet is not set by the generated constructor.

The query:

```csharp
var customers = await db.Customers
    .Where(c => !c.IsDeleted)
    .Select(CustomerSummaryResponse.Projection)
    .ToListAsync(ct);
```

### 5. Expected generated behavior

- `CustomerSummaryResponse` has exactly `Id` (`int`), `Email` (`string`), `Tier` (`string`) and `DisplayName` (`string`).
- `new CustomerSummaryResponse(customer)` and `CustomerSummaryResponse.Projection` produce the same values.
- With the SQLite provider, the query translates to a single statement similar to:

```sql
SELECT "c"."Id", "c"."Email",
       CASE "c"."Tier" WHEN 0 THEN 'Standard' WHEN 1 THEN 'Silver' WHEN 2 THEN 'Gold'
            ELSE CAST("c"."Tier" AS TEXT) END AS "Tier",
       "c"."FirstName" || ' ' || "c"."LastName" AS "DisplayName"
FROM "Customers" AS "c"
WHERE NOT ("c"."IsDeleted")
```

`CreditLimit` and `InternalNotes` are not read from the database at all.

### 6. Validation criteria

The build is the first gate: a misspelled member in `Include` is error FAC004, and a non-`partial` facet is error FAC003. Acceptance tests then check what the build cannot:

```csharp
[Fact]
public void Contract_exposes_only_specified_fields()
{
    var names = typeof(CustomerSummaryResponse)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Select(p => p.Name)
        .Order();

    Assert.Equal(new[] { "DisplayName", "Email", "Id", "Tier" }, names);
}

[Fact]
public void Maps_display_name_and_tier()
{
    var dto = new CustomerSummaryResponse(new Customer
    {
        Id = 1, FirstName = "Ada", LastName = "Lovelace", Email = "ada@example.com", Tier = LoyaltyTier.Gold
    });

    Assert.Equal("Ada Lovelace", dto.DisplayName);
    Assert.Equal("Gold", dto.Tier);
}
```

Add a query-level test with your real database provider (or SQLite) when translation matters; the EF Core in-memory provider does not translate queries to SQL.

## See also

- [Agent Skills specification](https://agentskills.io/specification)
- [Analyzer Rules](13_AnalyzerRules.md)
- [Custom Mapping](04_CustomMapping.md)
- [Source Signature Change Tracking](16_SourceSignature.md)
- [Facet README](https://github.com/Tim-Maes/Facet/blob/master/README.md)
