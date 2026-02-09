using Mcp.SchemaBudgeter.Reporting;

namespace Mcp.SchemaBudgeter;

/// <summary>
/// Exception thrown when schema budgeting fails and <see cref="BudgetViolationMode.Throw"/> is configured.
/// </summary>
public sealed class SchemaBudgetException : Exception
{
    /// <summary>
    /// Gets the status that caused the exception.
    /// </summary>
    public BudgetStatus Status { get; }

    /// <summary>
    /// Gets the report of changes made before the failure.
    /// </summary>
    public SchemaBudgetReport Report { get; }

    /// <summary>
    /// Gets the size achieved after all compaction attempts.
    /// </summary>
    public int AchievedSize { get; }

    /// <summary>
    /// Gets the target budget that could not be achieved.
    /// </summary>
    public int TargetBudget { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SchemaBudgetException"/> class.
    /// </summary>
    internal SchemaBudgetException(
        BudgetStatus status,
        SchemaBudgetReport report,
        int achievedSize,
        int targetBudget,
        string message)
        : base(message)
    {
        Status = status;
        Report = report;
        AchievedSize = achievedSize;
        TargetBudget = targetBudget;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SchemaBudgetException"/> class with an inner exception.
    /// </summary>
    internal SchemaBudgetException(
        BudgetStatus status,
        SchemaBudgetReport report,
        string message,
        Exception innerException)
        : base(message, innerException)
    {
        Status = status;
        Report = report;
        AchievedSize = 0;
        TargetBudget = 0;
    }
}
