using System.Text.Json.Nodes;
using Mcp.SchemaBudgeter.Internal;

namespace Mcp.SchemaBudgeter.Pipeline;

/// <summary>
/// Immutable context threaded through the pipeline stages.
/// </summary>
internal sealed class StageContext
{
    /// <summary>
    /// Gets the current schema being processed.
    /// </summary>
    public JsonNode Schema { get; }

    /// <summary>
    /// Gets the UTF-8 byte representation of the current schema.
    /// </summary>
    public ReadOnlyMemory<byte> SchemaUtf8 { get; }

    /// <summary>
    /// Gets the budget options for this operation.
    /// </summary>
    public SchemaBudgetOptions Options { get; }

    /// <summary>
    /// Gets the original input UTF-8 bytes.
    /// </summary>
    public ReadOnlyMemory<byte> OriginalInputUtf8 { get; }

    /// <summary>
    /// Gets the change report builder for recording changes.
    /// </summary>
    public ChangeReportBuilder Report { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="StageContext"/> class.
    /// </summary>
    public StageContext(
        JsonNode schema,
        ReadOnlyMemory<byte> schemaUtf8,
        SchemaBudgetOptions options,
        ReadOnlyMemory<byte> originalInputUtf8,
        ChangeReportBuilder report)
    {
        Schema = schema;
        SchemaUtf8 = schemaUtf8;
        Options = options;
        OriginalInputUtf8 = originalInputUtf8;
        Report = report;
    }

    /// <summary>
    /// Creates a new context with the schema replaced.
    /// </summary>
    public StageContext WithSchema(JsonNode schema, ReadOnlyMemory<byte> schemaUtf8)
    {
        return new StageContext(schema, schemaUtf8, Options, OriginalInputUtf8, Report);
    }
}
