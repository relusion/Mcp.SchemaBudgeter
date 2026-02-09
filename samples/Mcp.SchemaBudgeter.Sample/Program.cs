using Mcp.SchemaBudgeter;
using Mcp.SchemaBudgeter.Mcp;

Console.WriteLine("=== Mcp.SchemaBudgeter Sample Application ===\n");

// Sample schema used throughout the demos
var sampleSchema = """
{
    "$schema": "https://json-schema.org/draft/2020-12/schema",
    "$id": "https://example.com/user",
    "type": "object",
    "title": "User Profile",
    "description": "A comprehensive user profile schema. It includes personal information, contact details, and preferences. Use this schema for user registration and profile management.",
    "$comment": "Internal: Version 2.1 - Added preferences",
    "properties": {
        "id": {
            "type": "string",
            "format": "uuid",
            "description": "Unique identifier for the user. Generated automatically on creation."
        },
        "name": {
            "type": "string",
            "minLength": 1,
            "maxLength": 100,
            "title": "Full Name",
            "description": "The user's full legal name. Must not be empty."
        },
        "email": {
            "type": "string",
            "format": "email",
            "title": "Email Address",
            "description": "Primary email address for the user. Must be unique in the system."
        },
        "age": {
            "type": "integer",
            "minimum": 0,
            "maximum": 150,
            "title": "Age",
            "description": "User's age in years. Must be a non-negative integer."
        },
        "preferences": {
            "type": "object",
            "title": "User Preferences",
            "description": "User's application preferences and settings.",
            "properties": {
                "theme": {
                    "anyOf": [
                        {"type": "string", "enum": ["light", "dark", "system"]}
                    ],
                    "description": "Preferred UI theme."
                },
                "notifications": {
                    "type": "boolean",
                    "default": true,
                    "description": "Whether to receive email notifications."
                }
            }
        }
    },
    "required": ["id", "name", "email"],
    "examples": [
        {"id": "123e4567-e89b-12d3-a456-426614174000", "name": "John Doe", "email": "john@example.com"}
    ],
    "x-api-version": "2.1"
}
""";

// Demo 1: Basic Usage with Default Options
Demo1_BasicUsage(sampleSchema);

// Demo 2: Compare Different Profiles
Demo2_CompareProfiles(sampleSchema);

// Demo 3: Custom Budget Configuration
Demo3_CustomConfiguration(sampleSchema);

// Demo 4: Schema Fingerprinting
Demo4_Fingerprinting(sampleSchema);

// Demo 5: MCP Tool Array Budgeting
Demo5_McpToolBudgeting();

// Demo 6: Error Handling
Demo6_ErrorHandling();

// Demo 7: Change Reporting
Demo7_ChangeReporting(sampleSchema);

Console.WriteLine("\n=== All demos completed! ===");

// ============================================================================
// Demo Methods
// ============================================================================

static void Demo1_BasicUsage(string schema)
{
    PrintHeader("Demo 1: Basic Usage");

    var result = SchemaBudgeter.Budget(schema);

    Console.WriteLine($"Status:      {result.Status}");
    Console.WriteLine($"Input size:  {result.InputSize} bytes");
    Console.WriteLine($"Output size: {result.OutputSize} bytes");
    Console.WriteLine($"Reduction:   {(1 - (double)result.OutputSize / result.InputSize) * 100:F1}%");
    Console.WriteLine($"Fits budget: {result.FitsBudget}");
    Console.WriteLine();
    Console.WriteLine("Output (first 200 chars):");
    Console.WriteLine(result.OutputJson[..Math.Min(200, result.OutputJson.Length)] + "...");
}

static void Demo2_CompareProfiles(string schema)
{
    PrintHeader("Demo 2: Compare Profiles");

    var profiles = new[]
    {
        SchemaBudgetProfile.Safe,
        SchemaBudgetProfile.Balanced,
        SchemaBudgetProfile.Aggressive
    };

    Console.WriteLine($"{"Profile",-12} {"Input",-8} {"Output",-8} {"Reduction",-10} {"Changes"}");
    Console.WriteLine(new string('-', 55));

    foreach (var profile in profiles)
    {
        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0, // Force all stages to run
            Profile = profile
        });

        var reduction = (1 - (double)result.OutputSize / result.InputSize) * 100;
        Console.WriteLine($"{profile,-12} {result.InputSize,-8} {result.OutputSize,-8} {reduction:F1}%      {result.Report.Changes.Count}");
    }
}

static void Demo3_CustomConfiguration(string schema)
{
    PrintHeader("Demo 3: Custom Configuration");

    // Try to fit within 500 bytes
    var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
    {
        MaxBudget = 500,
        Metric = BudgetMetric.Utf8Bytes,
        Profile = SchemaBudgetProfile.Aggressive,
        ViolationMode = BudgetViolationMode.ReturnBestEffort,
        Description = new DescriptionBudgetOptions
        {
            Strategy = DescriptionStrategy.FirstSentence,
            MaxChars = 50,
            KeepRootDescription = false
        }
    });

    Console.WriteLine($"Target budget: 500 bytes");
    Console.WriteLine($"Achieved:      {result.OutputSize} bytes");
    Console.WriteLine($"Status:        {result.Status}");
    Console.WriteLine();
    Console.WriteLine("Budgeted schema:");
    Console.WriteLine(result.OutputJson);
}

static void Demo4_Fingerprinting(string schema)
{
    PrintHeader("Demo 4: Schema Fingerprinting");

    var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
    {
        MaxBudget = 10000,
        Profile = SchemaBudgetProfile.Safe,
        IncludeFingerprints = true,
        Fingerprint = new FingerprintOptions
        {
            IgnoreAnnotations = true,
            IncludeRequiredSet = true
        }
    });

    Console.WriteLine($"Fingerprint before: {result.FingerprintBefore}");
    Console.WriteLine($"Fingerprint after:  {result.FingerprintAfter}");
    Console.WriteLine($"Fingerprints match: {result.FingerprintBefore == result.FingerprintAfter}");
    Console.WriteLine();
    Console.WriteLine("Note: Fingerprints capture schema structure. Use them to detect");
    Console.WriteLine("structural changes between budgeting runs or schema versions.");
}

static void Demo5_McpToolBudgeting()
{
    PrintHeader("Demo 5: MCP Tool Array Budgeting");

    var toolsJson = """
    [
        {
            "name": "search_documents",
            "description": "Search through documents",
            "inputSchema": {
                "type": "object",
                "title": "Search Parameters",
                "description": "Parameters for document search. Supports full-text search with filters.",
                "properties": {
                    "query": {"type": "string", "description": "The search query string"},
                    "limit": {"type": "integer", "minimum": 1, "maximum": 100, "default": 10}
                },
                "required": ["query"]
            }
        },
        {
            "name": "get_user",
            "description": "Get user by ID",
            "inputSchema": {
                "type": "object",
                "title": "Get User Request",
                "description": "Request parameters for fetching a user profile.",
                "properties": {
                    "userId": {"type": "string", "format": "uuid", "description": "The unique user identifier"}
                },
                "required": ["userId"]
            }
        }
    ]
    """;

    var result = McpToolSchemaBudgeter.Budget(toolsJson, new McpToolsBudgetOptions
    {
        DefaultOptions = new SchemaBudgetOptions
        {
            MaxBudget = 200,
            Profile = SchemaBudgetProfile.Balanced
        },
        PerToolBudgets = new Dictionary<string, int>
        {
            ["search_documents"] = 300 // Give search a larger budget
        }
    });

    Console.WriteLine($"Total input size:  {result.TotalInputSize} bytes");
    Console.WriteLine($"Total output size: {result.TotalOutputSize} bytes");
    Console.WriteLine($"All tools success: {result.Success}");
    Console.WriteLine();

    Console.WriteLine("Per-tool results:");
    foreach (var toolResult in result.ToolResults)
    {
        Console.WriteLine($"  {toolResult.Name}: {toolResult.Result.InputSize} -> {toolResult.Result.OutputSize} bytes ({toolResult.Result.Status})");
    }
}

static void Demo6_ErrorHandling()
{
    PrintHeader("Demo 6: Error Handling");

    // Demo 6a: Invalid JSON
    Console.WriteLine("6a. Invalid JSON:");
    var invalidResult = SchemaBudgeter.Budget("{ not valid json }");
    Console.WriteLine($"    Status: {invalidResult.Status}");
    Console.WriteLine($"    Error:  {invalidResult.ErrorMessage}");
    Console.WriteLine();

    // Demo 6b: Input too large
    Console.WriteLine("6b. Input exceeds max size:");
    var largeInput = new string('x', 100);
    var sizeResult = SchemaBudgeter.Budget(largeInput, new SchemaBudgetOptions
    {
        MaxInputUtf8Bytes = 50 // Very small limit for demo
    });
    Console.WriteLine($"    Status: {sizeResult.Status}");
    Console.WriteLine($"    Error:  {sizeResult.ErrorMessage}");
    Console.WriteLine();

    // Demo 6c: Throw on violation
    Console.WriteLine("6c. Throw mode (catching exception):");
    try
    {
        SchemaBudgeter.Budget("{\"type\": \"string\"}", new SchemaBudgetOptions
        {
            MaxBudget = 5, // Impossible to achieve
            ViolationMode = BudgetViolationMode.Throw
        });
    }
    catch (SchemaBudgetException ex)
    {
        Console.WriteLine($"    Caught SchemaBudgetException:");
        Console.WriteLine($"    Status:        {ex.Status}");
        Console.WriteLine($"    Achieved size: {ex.AchievedSize}");
        Console.WriteLine($"    Target budget: {ex.TargetBudget}");
    }
}

static void Demo7_ChangeReporting(string schema)
{
    PrintHeader("Demo 7: Change Reporting");

    var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
    {
        MaxBudget = 0, // Force all stages
        Profile = SchemaBudgetProfile.Aggressive
    });

    Console.WriteLine($"Total changes: {result.Report.Changes.Count}");
    Console.WriteLine($"Stages run:    {result.Report.Stages.Count}");
    Console.WriteLine();

    Console.WriteLine("Sample changes (first 10):");
    foreach (var change in result.Report.Changes.Take(10))
    {
        Console.WriteLine($"  [{change.ChangeType}] {change.JsonPointer}");
    }

    if (result.Report.Changes.Count > 10)
    {
        Console.WriteLine($"  ... and {result.Report.Changes.Count - 10} more");
    }
}

static void PrintHeader(string title)
{
    Console.WriteLine();
    Console.WriteLine(new string('=', 60));
    Console.WriteLine(title);
    Console.WriteLine(new string('=', 60));
    Console.WriteLine();
}
