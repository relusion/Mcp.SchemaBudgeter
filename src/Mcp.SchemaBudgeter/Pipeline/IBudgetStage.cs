using System.Text.Json.Nodes;

namespace Mcp.SchemaBudgeter.Pipeline;

/// <summary>
/// Interface for a budget pipeline stage.
/// </summary>
internal interface IBudgetStage
{
    /// <summary>
    /// Gets the name of this stage for reporting purposes.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets a value indicating whether this stage should always run
    /// (even if budget is already achieved).
    /// </summary>
    bool AlwaysRun { get; }

    /// <summary>
    /// Executes this stage on the given context.
    /// </summary>
    /// <param name="context">The current pipeline context.</param>
    /// <returns>The result of executing this stage.</returns>
    StageResult Execute(StageContext context);
}
