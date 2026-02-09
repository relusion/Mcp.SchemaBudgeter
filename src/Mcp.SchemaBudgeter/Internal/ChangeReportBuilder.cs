using Mcp.SchemaBudgeter.Reporting;

namespace Mcp.SchemaBudgeter.Internal;

/// <summary>
/// Builder for incrementally constructing a schema budget report.
/// </summary>
internal sealed class ChangeReportBuilder
{
    private readonly List<SchemaBudgetStage> _stages = new();
    private readonly List<SchemaChange> _changes = new();
    private readonly List<string> _warnings = new();
    private string? _earlyExitStage;

    /// <summary>
    /// Adds a stage execution record.
    /// </summary>
    public void AddStage(string name, int inputSize, int outputSize, bool applied)
    {
        _stages.Add(new SchemaBudgetStage
        {
            Name = name,
            InputSize = inputSize,
            OutputSize = outputSize,
            Applied = applied
        });
    }

    /// <summary>
    /// Records a key removal.
    /// </summary>
    public void AddKeyRemoval(string jsonPointer, string key)
    {
        _changes.Add(new KeyRemovedChange
        {
            JsonPointer = jsonPointer,
            Key = key
        });
    }

    /// <summary>
    /// Records a string truncation.
    /// </summary>
    public void AddStringTruncation(
        string jsonPointer,
        int originalLength,
        int newLength,
        DescriptionStrategy strategy)
    {
        _changes.Add(new StringTruncatedChange
        {
            JsonPointer = jsonPointer,
            OriginalLength = originalLength,
            NewLength = newLength,
            Strategy = strategy
        });
    }

    /// <summary>
    /// Records a composition flattening.
    /// </summary>
    public void AddCompositionFlattened(string jsonPointer, string @operator)
    {
        _changes.Add(new CompositionFlattenedChange
        {
            JsonPointer = jsonPointer,
            Operator = @operator
        });
    }

    /// <summary>
    /// Adds a warning message.
    /// </summary>
    public void AddWarning(string warning)
    {
        _warnings.Add(warning);
    }

    /// <summary>
    /// Marks that the pipeline exited early at the specified stage.
    /// </summary>
    public void MarkEarlyExit(string stageName)
    {
        _earlyExitStage = stageName;
    }

    /// <summary>
    /// Builds the final report.
    /// </summary>
    public SchemaBudgetReport Build()
    {
        return new SchemaBudgetReport(
            _stages.ToArray(),
            _changes.ToArray(),
            _warnings.ToArray())
        {
            EarlyExitStage = _earlyExitStage
        };
    }
}
