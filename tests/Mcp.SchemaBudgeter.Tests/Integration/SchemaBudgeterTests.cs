using System.Text;
using System.Text.Json.Nodes;

namespace Mcp.SchemaBudgeter.Tests.Integration;

public class SchemaBudgeterTests
{
    [Fact]
    public void Budget_String_ReturnsSuccess_WhenWithinBudget()
    {
        var schema = """{"type": "string"}""";

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 1000
        });

        Assert.Equal(BudgetStatus.Success, result.Status);
        Assert.True(result.FitsBudget);
        Assert.True(result.OutputSize <= 1000);
    }

    [Fact]
    public void Budget_Bytes_ReturnsSuccess_WhenWithinBudget()
    {
        var schema = """{"type": "string"}""";
        var utf8 = Encoding.UTF8.GetBytes(schema);

        var result = SchemaBudgeter.Budget(utf8, new SchemaBudgetOptions
        {
            MaxBudget = 1000
        });

        Assert.Equal(BudgetStatus.Success, result.Status);
        Assert.True(result.FitsBudget);
    }

    [Fact]
    public void Budget_JsonNode_ReturnsSuccess_WhenWithinBudget()
    {
        var schema = JsonNode.Parse("""{"type": "string"}""")!;

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 1000
        });

        Assert.Equal(BudgetStatus.Success, result.Status);
        Assert.True(result.FitsBudget);
    }

    [Fact]
    public void Budget_ReturnsOverBudget_WhenBestEffortExceedsBudget()
    {
        var schema = """{"type": "string"}""";

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 5, // Too small
            ViolationMode = BudgetViolationMode.ReturnBestEffort
        });

        Assert.Equal(BudgetStatus.OverBudget, result.Status);
        Assert.False(result.FitsBudget);
    }

    [Fact]
    public void Budget_ThrowsException_WhenViolationModeIsThrow()
    {
        var schema = """{"type": "string"}""";

        var ex = Assert.Throws<SchemaBudgetException>(() =>
            SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
            {
                MaxBudget = 5,
                ViolationMode = BudgetViolationMode.Throw
            }));

        Assert.Equal(BudgetStatus.OverBudget, ex.Status);
        Assert.True(ex.AchievedSize > 5);
        Assert.Equal(5, ex.TargetBudget);
    }

    [Fact]
    public void Budget_ReturnsOriginal_WhenViolationModeIsReturnOriginal()
    {
        var schema = """{"type": "string", "title": "Test"}""";

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 5,
            ViolationMode = BudgetViolationMode.ReturnOriginal,
            Profile = SchemaBudgetProfile.Safe
        });

        Assert.Equal(BudgetStatus.OverBudget, result.Status);
        // Output should contain original content (though potentially canonicalized)
        Assert.True(result.OutputJson.Contains("type"));
    }

    [Fact]
    public void Budget_ReturnsInvalidJson_ForMalformedInput()
    {
        var schema = "{ not valid json }";

        var result = SchemaBudgeter.Budget(schema);

        Assert.Equal(BudgetStatus.InvalidJson, result.Status);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void Budget_ReturnsError_WhenInputExceedsMaxSize()
    {
        var largeSchema = new string('x', 2 * 1024 * 1024); // 2MB

        var result = SchemaBudgeter.Budget(largeSchema, new SchemaBudgetOptions
        {
            MaxInputUtf8Bytes = 1 * 1024 * 1024 // 1MB limit
        });

        Assert.Equal(BudgetStatus.Error, result.Status);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("exceeds", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Budget_AppliesSafeProfile_RemovesAnnotationsOnly()
    {
        var schema = """
        {
            "type": "object",
            "title": "Should be removed",
            "description": "Should be kept",
            "properties": {
                "name": {"type": "string"}
            }
        }
        """;

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 10000,
            Profile = SchemaBudgetProfile.Safe
        });

        Assert.Equal(BudgetStatus.Success, result.Status);
        Assert.DoesNotContain("title", result.OutputJson);
        Assert.Contains("description", result.OutputJson);
    }

    [Fact]
    public void Budget_AppliesBalancedProfile_TrimsDescriptions()
    {
        var schema = """
        {
            "type": "object",
            "description": "First sentence. Second sentence here.",
            "properties": {
                "name": {"type": "string"}
            }
        }
        """;

        // Set MaxBudget = 0 to prevent early exit, ensuring all stages run
        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Balanced,
            Description = new DescriptionBudgetOptions
            {
                KeepRootDescription = false
            }
        });

        // Status will be OverBudget since budget = 0, but transformations should be applied
        Assert.Equal(BudgetStatus.OverBudget, result.Status);
        Assert.Contains("First sentence.", result.OutputJson);
        Assert.DoesNotContain("Second sentence", result.OutputJson);
    }

    [Fact]
    public void Budget_AppliesAggressiveProfile_FlattensCompositions()
    {
        var schema = """
        {
            "anyOf": [
                {"type": "string"}
            ]
        }
        """;

        // Set MaxBudget = 0 to prevent early exit, ensuring all stages run
        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 0,
            Profile = SchemaBudgetProfile.Aggressive
        });

        // Status will be OverBudget since budget = 0, but transformations should be applied
        Assert.Equal(BudgetStatus.OverBudget, result.Status);
        Assert.DoesNotContain("anyOf", result.OutputJson);
        Assert.Contains("\"type\"", result.OutputJson);
    }

    [Fact]
    public void Budget_ReportsChanges_InReport()
    {
        var schema = """
        {
            "type": "string",
            "title": "Will be removed"
        }
        """;

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 10000,
            Profile = SchemaBudgetProfile.Safe
        });

        Assert.True(result.Report.Changes.Count > 0);
    }

    [Fact]
    public void Budget_OutputIsDeterministic()
    {
        var schema = """
        {
            "z": "last",
            "a": "first",
            "m": "middle"
        }
        """;

        var result1 = SchemaBudgeter.Budget(schema);
        var result2 = SchemaBudgeter.Budget(schema);

        Assert.Equal(result1.OutputJson, result2.OutputJson);
        Assert.True(result1.OutputUtf8Json.Span.SequenceEqual(result2.OutputUtf8Json.Span));
    }

    [Fact]
    public void Budget_PreservesStructuralKeywords()
    {
        var schema = """
        {
            "type": "object",
            "properties": {
                "name": {"type": "string", "minLength": 1}
            },
            "required": ["name"],
            "title": "Remove this"
        }
        """;

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 10000,
            Profile = SchemaBudgetProfile.Aggressive
        });

        var output = result.OutputJson;
        Assert.Contains("\"type\"", output);
        Assert.Contains("\"properties\"", output);
        Assert.Contains("\"required\"", output);
        Assert.Contains("\"minLength\"", output);
    }

    [Fact]
    public void Budget_UsesCustomTokenEstimator()
    {
        var schema = """{"type": "string"}""";
        var customEstimator = new MockTokenEstimator(100);

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 50, // Less than estimator returns
            Metric = BudgetMetric.EstimatedTokens,
            TokenEstimator = customEstimator,
            ViolationMode = BudgetViolationMode.ReturnBestEffort
        });

        // Size should be 100 (from custom estimator)
        Assert.Equal(100, result.OutputSize);
    }

    [Fact]
    public void Budget_LazyOutputJson_ComputesOnDemand()
    {
        var schema = """{"type": "string"}""";

        var result = SchemaBudgeter.Budget(schema);

        // OutputUtf8Json should be populated immediately
        Assert.True(result.OutputUtf8Json.Length > 0);

        // OutputJson should be lazily computed from OutputUtf8Json
        var json = result.OutputJson;
        Assert.NotNull(json);
        Assert.Equal(result.OutputUtf8Json.Length, Encoding.UTF8.GetBytes(json).Length);
    }

    [Fact]
    public void Budget_NullSchema_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            SchemaBudgeter.Budget((string)null!));

        Assert.Throws<ArgumentNullException>(() =>
            SchemaBudgeter.Budget((JsonNode)null!));
    }

    [Fact]
    public void Budget_DefaultOptions_UsesBalancedProfile()
    {
        var schema = """{"type": "string"}""";

        var result = SchemaBudgeter.Budget(schema);

        // Default profile is Balanced
        Assert.Equal(BudgetStatus.Success, result.Status);
    }

    [Fact]
    public void Budget_ReturnsError_WhenCustomKeyFilterThrows()
    {
        var schema = """{"type": "string", "customKey": "value"}""";

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 10000,
            Annotations = new AnnotationRemovalOptions
            {
                CustomKeyFilter = key => throw new InvalidOperationException("CustomKeyFilter error")
            }
        });

        Assert.Equal(BudgetStatus.Error, result.Status);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void Budget_ComputesFingerprints_WhenEnabled()
    {
        var schema = """{"type": "string"}""";

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 10000,
            IncludeFingerprints = true
        });

        Assert.NotNull(result.FingerprintBefore);
        Assert.NotNull(result.FingerprintAfter);
        Assert.Equal(44, result.FingerprintBefore.Length); // SHA-256 Base64
        Assert.Equal(44, result.FingerprintAfter.Length);
    }

    [Fact]
    public void Budget_DoesNotComputeFingerprints_WhenDisabled()
    {
        var schema = """{"type": "string"}""";

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 10000,
            IncludeFingerprints = false
        });

        Assert.Null(result.FingerprintBefore);
        Assert.Null(result.FingerprintAfter);
    }

    [Fact]
    public void Budget_FingerprintsMatch_WhenNoStructuralChanges()
    {
        var schema = """{"type": "string"}""";

        var result = SchemaBudgeter.Budget(schema, new SchemaBudgetOptions
        {
            MaxBudget = 10000,
            Profile = SchemaBudgetProfile.Safe,
            IncludeFingerprints = true
        });

        // Safe profile removes annotations but structure unchanged
        Assert.Equal(result.FingerprintBefore, result.FingerprintAfter);
    }

    private sealed class MockTokenEstimator : ITokenEstimator
    {
        private readonly int _returnValue;

        public MockTokenEstimator(int returnValue) => _returnValue = returnValue;

        public int EstimateTokens(ReadOnlySpan<byte> utf8Json) => _returnValue;
    }
}
