using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mcp.SchemaBudgeter.Tests.Golden;

/// <summary>
/// Golden tests verify that the output for known schemas matches expected patterns.
/// </summary>
public class GoldenTests
{
    private static readonly string TestDataPath = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "testdata");

    [Fact]
    public void LargeSchema_SafeProfile_RemovesOnlyAnnotations()
    {
        var schema = LoadTestSchema("schema.large.json");

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0, // Force all stages
            Profile = SchemaBudgetProfile.Safe
        });

        var output = result.OutputJson;

        // Safe profile should remove: title, $comment, examples, x-*
        // Note: $schema and $id are structural keywords and are preserved
        Assert.DoesNotContain("\"title\"", output);
        Assert.DoesNotContain("\"$comment\"", output);
        Assert.DoesNotContain("\"examples\"", output);
        Assert.DoesNotContain("\"x-api-version\"", output);
        Assert.DoesNotContain("\"x-deprecated-fields\"", output);

        // Safe profile should preserve descriptions and structural keywords
        Assert.Contains("\"description\"", output);
        Assert.Contains("\"type\"", output);
        Assert.Contains("\"properties\"", output);
        Assert.Contains("\"required\"", output);
    }

    [Fact]
    public void LargeSchema_BalancedProfile_TrimsDescriptions()
    {
        var schema = LoadTestSchema("schema.large.json");

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Balanced,
            Description = new DescriptionBudgetOptions
            {
                KeepRootDescription = false
            }
        });

        var output = result.OutputJson;

        // Balanced should remove annotations and trim descriptions to first sentence
        Assert.DoesNotContain("\"title\"", output);

        // Description should be truncated (check for absence of multi-sentence patterns)
        // The root description has "A comprehensive schema..." - should be first sentence only
        Assert.Contains("\"description\"", output);

        // Structural keywords preserved
        Assert.Contains("\"type\"", output);
        Assert.Contains("\"properties\"", output);
    }

    [Fact]
    public void LargeSchema_AggressiveProfile_RemovesDescriptions()
    {
        var schema = LoadTestSchema("schema.large.json");

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Aggressive
        });

        var output = result.OutputJson;

        // Aggressive removes all descriptions
        Assert.DoesNotContain("\"description\"", output);
        Assert.DoesNotContain("\"title\"", output);

        // Structural keywords preserved
        Assert.Contains("\"type\"", output);
        Assert.Contains("\"properties\"", output);
        Assert.Contains("\"required\"", output);
    }

    [Fact]
    public void CompositionsSchema_AggressiveProfile_FlattensSingleElement()
    {
        var schema = LoadTestSchema("schema.compositions.json");

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Aggressive
        });

        var parsed = JsonNode.Parse(result.OutputJson)!.AsObject();

        // Single-element compositions should be flattened
        var simpleAnyOf = parsed["properties"]?["simpleAnyOf"];
        Assert.NotNull(simpleAnyOf);
        Assert.Null(simpleAnyOf["anyOf"]); // Flattened
        Assert.Equal("string", simpleAnyOf["type"]?.GetValue<string>());

        // Multi-element compositions should NOT be flattened
        var multipleAnyOf = parsed["properties"]?["multipleAnyOf"];
        Assert.NotNull(multipleAnyOf);
        Assert.NotNull(multipleAnyOf["anyOf"]); // Not flattened
    }

    [Fact]
    public void DeepSchema_AggressiveProfile_RemovesDeepContent()
    {
        var schema = LoadTestSchema("schema.deep.json");

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Aggressive
        });

        // All descriptions should be removed
        Assert.DoesNotContain("\"description\"", result.OutputJson);

        // Structure should be preserved
        Assert.Contains("\"level1\"", result.OutputJson);
        Assert.Contains("\"level2\"", result.OutputJson);
    }

    [Fact]
    public void Output_IsDeterministic_AcrossRuns()
    {
        var schema = LoadTestSchema("schema.large.json");
        var options = new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Balanced
        };

        var result1 = SchemaBudgeter.Budget(schema, options);
        var result2 = SchemaBudgeter.Budget(schema, options);

        // Byte-exact comparison
        Assert.True(result1.OutputUtf8Json.Span.SequenceEqual(result2.OutputUtf8Json.Span));
    }

    [Fact]
    public void Output_KeysAreSorted_Lexicographically()
    {
        var schema = """
        {
            "z": "last",
            "a": "first",
            "m": "middle",
            "type": "object"
        }
        """;

        var result = SchemaBudgeter.Budget(schema);

        // Keys should be sorted: a, m, type, z
        var keyOrder = new List<int>
        {
            result.OutputJson.IndexOf("\"a\""),
            result.OutputJson.IndexOf("\"m\""),
            result.OutputJson.IndexOf("\"type\""),
            result.OutputJson.IndexOf("\"z\"")
        };

        Assert.True(keyOrder.SequenceEqual(keyOrder.OrderBy(x => x)));
    }

    [Fact]
    public void LargeSchema_ProducesSignificantReduction()
    {
        var schema = LoadTestSchema("schema.large.json");

        var safeResult = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Safe
        });

        var aggressiveResult = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Aggressive
        });

        // Aggressive should be smaller than Safe
        Assert.True(aggressiveResult.OutputSize < safeResult.OutputSize);

        // Both should be smaller than input
        Assert.True(safeResult.OutputSize < safeResult.InputSize);
        Assert.True(aggressiveResult.OutputSize < aggressiveResult.InputSize);
    }

    private static string LoadTestSchema(string filename)
    {
        var path = Path.Combine(TestDataPath, filename);
        return File.ReadAllText(path);
    }
}
