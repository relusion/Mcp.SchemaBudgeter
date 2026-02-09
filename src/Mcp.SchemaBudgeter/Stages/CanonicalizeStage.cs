using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Pipeline;
using Mcp.SchemaBudgeter.Serialization;

namespace Mcp.SchemaBudgeter.Stages;

/// <summary>
/// Pipeline stage that canonicalizes the schema (sorts keys, minifies).
/// </summary>
internal sealed class CanonicalizeStage : IBudgetStage
{
    public string Name => "Canonicalize";
    public bool AlwaysRun => true;

    public StageResult Execute(StageContext context)
    {
        // Use CanonicalJsonWriter to produce deterministic output
        var writer = new CanonicalJsonWriter();
        var outputBytes = writer.Write(context.Schema);

        // Parse back to JsonNode for subsequent stages
        var canonicalSchema = JsonNode.Parse(outputBytes)!;

        return new StageResult
        {
            Schema = canonicalSchema,
            OutputUtf8 = outputBytes,
            OutputSize = outputBytes.Length,
            Applied = true
        };
    }
}
