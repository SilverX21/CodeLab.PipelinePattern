namespace CodeLab.PipelinePattern.Api;

/// <summary>
/// Defines a single eligibility rule in the loan evaluation pipeline.
/// Each implementation represents one discrete check (e.g. age, income, debt ratio).
/// Rules are discovered and injected by the DI container as <see cref="IEnumerable{T}"/>,
/// then sorted by <see cref="Order"/> before execution.
/// </summary>
public interface IEligibilityContext
{
    /// <summary>
    /// Determines the position of this rule in the pipeline execution sequence.
    /// Rules with lower values run first. Use spaced values (10, 20, 30…) to allow
    /// inserting new rules between existing ones without renumbering.
    /// </summary>
    int Order { get; }

    /// <summary>
    /// Runs this rule's eligibility logic against the shared pipeline context.
    /// Implementations should call <see cref="EligibilityContext.Reject"/> for hard
    /// disqualifiers or <see cref="EligibilityContext.Warn"/> for soft flags.
    /// Do not mutate <see cref="EligibilityContext.LoanApplication"/> — treat it as read-only.
    /// </summary>
    /// <param name="context">
    /// The shared mutable state for the current pipeline run.
    /// Contains the loan application data and accumulates decisions across rules.
    /// </param>
    void Evaluate(EligibilityContext context);
}
