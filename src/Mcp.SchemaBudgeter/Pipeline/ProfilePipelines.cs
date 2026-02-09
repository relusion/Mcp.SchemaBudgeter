using Mcp.SchemaBudgeter.Stages;

namespace Mcp.SchemaBudgeter.Pipeline;

/// <summary>
/// Factory for creating pipelines configured for specific budget profiles.
/// </summary>
internal static class ProfilePipelines
{
    /// <summary>
    /// Creates a pipeline for the specified profile.
    /// </summary>
    /// <param name="profile">The budget profile.</param>
    /// <returns>A configured pipeline.</returns>
    public static BudgetPipeline Create(SchemaBudgetProfile profile)
    {
        return profile switch
        {
            SchemaBudgetProfile.Safe => CreateSafe(),
            SchemaBudgetProfile.Balanced => CreateBalanced(),
            SchemaBudgetProfile.Aggressive => CreateAggressive(),
            _ => throw new ArgumentOutOfRangeException(nameof(profile), profile, "Unknown profile")
        };
    }

    /// <summary>
    /// Creates a Safe profile pipeline.
    /// </summary>
    /// <remarks>
    /// Safe profile stages:
    /// 1. ParseStage (always run)
    /// 2. CanonicalizeStage (always run)
    /// 3. RemoveAnnotationsStage (safe only - title, comments, examples, x-*)
    /// </remarks>
    private static BudgetPipeline CreateSafe()
    {
        return new BudgetPipeline(new IBudgetStage[]
        {
            new ParseStage(),
            new CanonicalizeStage(),
            new RemoveAnnotationsStage(safeOnly: true)
        });
    }

    /// <summary>
    /// Creates a Balanced profile pipeline.
    /// </summary>
    /// <remarks>
    /// Balanced profile stages:
    /// 1. ParseStage (always run)
    /// 2. CanonicalizeStage (always run)
    /// 3. RemoveAnnotationsStage (standard)
    /// 4. TrimDescriptionsStage (FirstSentence)
    /// </remarks>
    private static BudgetPipeline CreateBalanced()
    {
        return new BudgetPipeline(new IBudgetStage[]
        {
            new ParseStage(),
            new CanonicalizeStage(),
            new RemoveAnnotationsStage(safeOnly: false),
            new TrimDescriptionsStage(DescriptionStrategy.FirstSentence)
        });
    }

    /// <summary>
    /// Creates an Aggressive profile pipeline.
    /// </summary>
    /// <remarks>
    /// Aggressive profile stages:
    /// 1. ParseStage (always run)
    /// 2. CanonicalizeStage (always run)
    /// 3. RemoveAnnotationsStage (standard)
    /// 4. FlattenCompositionsStage
    /// 5. TrimDescriptionsStage (Remove)
    /// 6. RemoveDeepContentStage (depth > 2)
    /// </remarks>
    private static BudgetPipeline CreateAggressive()
    {
        return new BudgetPipeline(new IBudgetStage[]
        {
            new ParseStage(),
            new CanonicalizeStage(),
            new RemoveAnnotationsStage(safeOnly: false),
            new FlattenCompositionsStage(),
            new TrimDescriptionsStage(DescriptionStrategy.Remove),
            new RemoveDeepContentStage(maxDepth: 2)
        });
    }
}
