using System.Text.Json.Nodes;

namespace Mcp.SchemaBudgeter.Pipeline;

/// <summary>
/// Contains the result of executing a pipeline stage.
/// </summary>
internal sealed class StageResult
{
    /// <summary>
    /// Gets the transformed schema (or the unchanged schema if the stage did not apply).
    /// </summary>
    public required JsonNode Schema { get; init; }

    /// <summary>
    /// Gets the UTF-8 byte representation of the output schema.
    /// </summary>
    public required ReadOnlyMemory<byte> OutputUtf8 { get; init; }

    /// <summary>
    /// Gets the size of the output (in the configured metric).
    /// </summary>
    public required int OutputSize { get; init; }

    /// <summary>
    /// Gets a value indicating whether this stage made changes to the schema.
    /// </summary>
    public required bool Applied { get; init; }
}
