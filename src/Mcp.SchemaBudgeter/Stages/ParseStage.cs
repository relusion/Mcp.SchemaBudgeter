using System.Text.Json;
using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Pipeline;

namespace Mcp.SchemaBudgeter.Stages;

/// <summary>
/// Initial pipeline stage that validates and parses the JSON input.
/// </summary>
internal sealed class ParseStage : IBudgetStage
{
    public string Name => "Parse";
    public bool AlwaysRun => true;

    public StageResult Execute(StageContext context)
    {
        // Input is already parsed at this point (by the main API)
        // This stage primarily validates the structure and ensures we have a valid JsonNode
        // The parsing happens in the main SchemaBudgeter.Budget method

        // Return unchanged - the schema is already valid JSON at this point
        return new StageResult
        {
            Schema = context.Schema,
            OutputUtf8 = context.SchemaUtf8,
            OutputSize = context.SchemaUtf8.Length,
            Applied = true
        };
    }

    /// <summary>
    /// Parses UTF-8 JSON bytes into a JsonNode.
    /// </summary>
    /// <returns>The parsed JsonNode, or null if parsing failed.</returns>
    public static ParseResult Parse(ReadOnlyMemory<byte> utf8Json)
    {
        try
        {
            var node = JsonNode.Parse(
                utf8Json.Span,
                nodeOptions: new JsonNodeOptions
                {
                    PropertyNameCaseInsensitive = false
                },
                documentOptions: new JsonDocumentOptions
                {
                    AllowTrailingCommas = false,
                    CommentHandling = JsonCommentHandling.Disallow,
                    MaxDepth = 64
                });

            // Note: JsonNode.Parse("null") returns null, which is valid
            return ParseResult.Success(node);
        }
        catch (JsonException ex)
        {
            return ParseResult.Failed($"Invalid JSON: {ex.Message}");
        }
    }
}

/// <summary>
/// Result of parsing JSON.
/// </summary>
internal readonly struct ParseResult
{
    public bool IsSuccess { get; }
    public JsonNode? Node { get; }
    public string? ErrorMessage { get; }

    private ParseResult(bool isSuccess, JsonNode? node, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Node = node;
        ErrorMessage = errorMessage;
    }

    public static ParseResult Success(JsonNode? node) => new(true, node, null);
    public static ParseResult Failed(string errorMessage) => new(false, null, errorMessage);
}
