# Mcp.SchemaBudgeter

A .NET library that deterministically shrinks JSON Schemas to fit a configurable budget (bytes/chars/tokens) without breaking schema shape.

## Features

- **Deterministic output**: Same input always produces identical byte-for-byte output
- **Configurable budget metrics**: UTF-8 bytes, UTF-16 characters, or estimated tokens
- **Multiple compression profiles**: Safe, Balanced, and Aggressive
- **Preserves validation semantics**: Structural keywords are never removed
- **Zero external dependencies**: Uses only BCL types
- **High performance**: UTF-8 as primary output, lazy string conversion
- **MCP tool support**: Process arrays of MCP tool definitions with per-tool budgets
- **Schema fingerprinting**: SHA-256 fingerprints for change detection

## Installation

```bash
dotnet add package Mcp.SchemaBudgeter
```

## Quick Start

```csharp
using Mcp.SchemaBudgeter;

var schema = """
{
    "type": "object",
    "title": "User Profile",
    "description": "A comprehensive user profile schema with detailed field descriptions.",
    "properties": {
        "name": {"type": "string", "description": "The user's full name"},
        "email": {"type": "string", "format": "email"}
    },
    "required": ["name", "email"]
}
""";

// Budget to 500 bytes using the Balanced profile
var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
{
    MaxBudget = 500,
    Profile = SchemaBudgetProfile.Balanced
});

if (result.FitsBudget)
{
    Console.WriteLine($"Success! Reduced from {result.InputSize} to {result.OutputSize} bytes");
    Console.WriteLine(result.OutputJson);
}
```

## Profiles

### Safe Profile
Removes only annotation keywords that don't affect validation:
- `title`, `$comment`, `examples`, `x-*` (custom extensions)

### Balanced Profile (Default)
Everything in Safe, plus:
- Truncates descriptions to first sentence
- Normalizes whitespace

### Aggressive Profile
Everything in Balanced, plus:
- Removes all descriptions
- Flattens single-element `anyOf`/`oneOf`/`allOf` compositions
- Removes deep content beyond configurable depth

## Configuration

```csharp
var options = new SchemaBudgetOptions
{
    // Budget settings
    MaxBudget = 1000,
    Metric = BudgetMetric.Utf8Bytes, // or Utf16Chars, EstimatedTokens
    ViolationMode = BudgetViolationMode.ReturnBestEffort,

    // Profile
    Profile = SchemaBudgetProfile.Balanced,

    // Description handling
    Description = new DescriptionBudgetOptions
    {
        Strategy = DescriptionStrategy.FirstSentence,
        MaxChars = 100,
        KeepRootDescription = true
    },

    // Fingerprinting
    IncludeFingerprints = true
};
```

## MCP Tool Budgeting

Process arrays of MCP tool definitions:

```csharp
using Mcp.SchemaBudgeter.Mcp;

var toolsJson = """
[
    {
        "name": "search",
        "inputSchema": {"type": "object", "properties": {...}}
    },
    {
        "name": "calculate",
        "inputSchema": {"type": "object", "properties": {...}}
    }
]
""";

var result = McpToolSchemaBudgeter.Budget(toolsJson, new McpToolsBudgetOptions
{
    DefaultOptions = new SchemaBudgetOptions { MaxBudget = 500 },
    PerToolBudgets = new Dictionary<string, int>
    {
        ["search"] = 1000  // Give search tool a larger budget
    }
});
```

## Violation Modes

| Mode | Behavior |
|------|----------|
| `ReturnBestEffort` | Returns smallest achievable result, even if over budget |
| `Throw` | Throws `SchemaBudgetException` if budget cannot be met |
| `ReturnOriginal` | Returns original schema if budget cannot be met |

## Change Reporting

```csharp
var result = SchemaBudgeter.Budget(schema, options);

foreach (var change in result.Report.Changes)
{
    Console.WriteLine($"{change.Path}: {change.Type}");
}
```

## Thread Safety

All methods in `SchemaBudgeter` and `McpToolSchemaBudgeter` are thread-safe and can be called concurrently.

## Requirements

- .NET 8.0 or later

## License

MIT
