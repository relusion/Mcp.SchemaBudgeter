using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mcp.SchemaBudgeter.Mcp;

/// <summary>
/// Provides methods for budgeting MCP tool arrays.
/// </summary>
/// <remarks>
/// MCP tools have their schemas in either "inputSchema" or "input_schema" properties.
/// This class processes arrays of tool definitions and budgets each tool's schema.
/// </remarks>
public static class McpToolSchemaBudgeter
{
    /// <summary>
    /// Budgets all tools in the given MCP tool array.
    /// </summary>
    /// <param name="toolsJson">The MCP tool array as a JSON string.</param>
    /// <param name="options">Options for budgeting, or null to use defaults.</param>
    /// <returns>A result containing the budgeted tool array and per-tool reports.</returns>
    public static McpToolsBudgetResult Budget(string toolsJson, McpToolsBudgetOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(toolsJson);

        var utf8Bytes = Encoding.UTF8.GetBytes(toolsJson);
        return Budget(utf8Bytes, options);
    }

    /// <summary>
    /// Budgets all tools in the given MCP tool array.
    /// </summary>
    /// <param name="toolsUtf8">The MCP tool array as UTF-8 encoded bytes.</param>
    /// <param name="options">Options for budgeting, or null to use defaults.</param>
    /// <returns>A result containing the budgeted tool array and per-tool reports.</returns>
    public static McpToolsBudgetResult Budget(ReadOnlyMemory<byte> toolsUtf8, McpToolsBudgetOptions? options = null)
    {
        options ??= new McpToolsBudgetOptions();

        JsonArray? toolsArray;
        try
        {
            toolsArray = JsonNode.Parse(toolsUtf8.Span) as JsonArray;
        }
        catch
        {
            // Return empty result with error
            return new McpToolsBudgetResult(
                outputUtf8Json: toolsUtf8,
                toolResults: Array.Empty<McpToolBudgetResult>(),
                totalInputSize: toolsUtf8.Length,
                totalOutputSize: toolsUtf8.Length);
        }

        if (toolsArray is null)
        {
            return new McpToolsBudgetResult(
                outputUtf8Json: toolsUtf8,
                toolResults: Array.Empty<McpToolBudgetResult>(),
                totalInputSize: toolsUtf8.Length,
                totalOutputSize: toolsUtf8.Length);
        }

        return BudgetToolArray(toolsArray, options);
    }

    private static McpToolsBudgetResult BudgetToolArray(JsonArray toolsArray, McpToolsBudgetOptions options)
    {
        var results = new List<McpToolBudgetResult>();
        var outputArray = new JsonArray();
        var totalInputSize = 0;
        var totalOutputSize = 0;

        foreach (var tool in toolsArray)
        {
            if (tool is not JsonObject toolObj)
            {
                // Non-object elements are passed through unchanged
                outputArray.Add(tool?.DeepClone());
                continue;
            }

            var toolName = GetToolName(toolObj);
            var (inputSchemaKey, inputSchema) = GetInputSchema(toolObj);

            if (inputSchema is null || inputSchemaKey is null)
            {
                // Tool without input schema is passed through unchanged
                outputArray.Add(toolObj.DeepClone());
                continue;
            }

            // Get budget for this tool
            var budget = options.PerToolBudgets.TryGetValue(toolName, out var perToolBudget)
                ? perToolBudget
                : options.DefaultOptions.MaxBudget;

            // Create options with the appropriate budget
            var toolOptions = new SchemaBudgetOptions
            {
                MaxBudget = budget,
                Metric = options.DefaultOptions.Metric,
                ViolationMode = options.DefaultOptions.ViolationMode,
                Profile = options.DefaultOptions.Profile,
                CanonicalizeKeyOrder = options.DefaultOptions.CanonicalizeKeyOrder,
                MinifyJson = options.DefaultOptions.MinifyJson,
                PreserveValidationSemantics = options.DefaultOptions.PreserveValidationSemantics,
                MaxInputUtf8Bytes = options.DefaultOptions.MaxInputUtf8Bytes,
                IncludeFingerprints = options.DefaultOptions.IncludeFingerprints,
                Description = options.DefaultOptions.Description,
                Annotations = options.DefaultOptions.Annotations,
                Structural = options.DefaultOptions.Structural,
                Fingerprint = options.DefaultOptions.Fingerprint,
                TokenEstimator = options.DefaultOptions.TokenEstimator
            };

            // Budget the input schema
            var result = SchemaBudgeter.Budget(inputSchema, toolOptions);
            results.Add(new McpToolBudgetResult(toolName, result));

            totalInputSize += result.InputSize;
            totalOutputSize += result.OutputSize;

            // Create the output tool object with budgeted schema
            var outputTool = new JsonObject();
            foreach (var prop in toolObj)
            {
                if (prop.Key == inputSchemaKey)
                {
                    // Replace with budgeted schema
                    var budgetedSchema = JsonNode.Parse(result.OutputUtf8Json.Span);
                    outputTool[prop.Key] = budgetedSchema;
                }
                else
                {
                    outputTool[prop.Key] = prop.Value?.DeepClone();
                }
            }

            outputArray.Add(outputTool);
        }

        // Serialize the output array
        var outputBytes = SerializeArray(outputArray);

        return new McpToolsBudgetResult(
            outputUtf8Json: outputBytes,
            toolResults: results,
            totalInputSize: totalInputSize,
            totalOutputSize: totalOutputSize);
    }

    private static string GetToolName(JsonObject toolObj)
    {
        if (toolObj.TryGetPropertyValue("name", out var nameNode) && nameNode is JsonValue nameValue)
        {
            if (nameValue.TryGetValue<string>(out var name))
            {
                return name;
            }
        }

        return "unknown";
    }

    private static (string? key, JsonNode? schema) GetInputSchema(JsonObject toolObj)
    {
        // Try "inputSchema" first (MCP standard)
        if (toolObj.TryGetPropertyValue("inputSchema", out var schema1) && schema1 is not null)
        {
            return ("inputSchema", schema1);
        }

        // Try "input_schema" (alternative naming)
        if (toolObj.TryGetPropertyValue("input_schema", out var schema2) && schema2 is not null)
        {
            return ("input_schema", schema2);
        }

        return (null, null);
    }

    private static byte[] SerializeArray(JsonArray array)
    {
        using var stream = new MemoryStream();
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions
        {
            Indented = false
        });

        array.WriteTo(writer);
        writer.Flush();

        return stream.ToArray();
    }
}
