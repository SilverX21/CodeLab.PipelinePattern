namespace CodeLab.PipelinePattern.Api;

/// <summary>
/// Orchestrates the loan eligibility evaluation pipeline.
/// Receives all registered <see cref="IEligibilityContext"/> rules via dependency injection,
/// sorts them by <see cref="IEligibilityContext.Order"/>, and runs each in sequence against
/// a shared <see cref="EligibilityContext"/>.
/// </summary>
public sealed class EligibilityPipeline
{
    // Rules are sorted once at construction time, not on every Run call.
    // This is safe because EligibilityPipeline is registered as transient —
    // a new instance (and sort) is created per request.
    private readonly IEnumerable<IEligibilityContext> _rules;

    /// <summary>
    /// Initialises the pipeline with the full set of eligibility rules.
    /// Rules are sorted ascending by <see cref="IEligibilityContext.Order"/> so that
    /// lower-order rules (e.g. age check at 10) always run before higher-order ones.
    /// </summary>
    /// <param name="rules">
    /// All <see cref="IEligibilityContext"/> implementations registered in the DI container.
    /// The container injects these as a collection automatically.
    /// </param>
    public EligibilityPipeline(IEnumerable<IEligibilityContext> rules)
    {
        _rules = rules.OrderBy(x => x.Order);
    }

    /// <summary>
    /// Runs the loan application through every eligibility rule in order and returns a decision.
    /// </summary>
    /// <remarks>
    /// Execution model:
    /// <list type="number">
    ///   <item>A fresh <see cref="EligibilityContext"/> is created for this run.</item>
    ///   <item>Each rule's <see cref="IEligibilityContext.Evaluate"/> is called in <see cref="IEligibilityContext.Order"/> sequence.</item>
    ///   <item>After each rule, <see cref="EligibilityContext.IsRejected"/> is checked.
    ///         If <c>true</c>, the loop short-circuits and a rejected decision is returned immediately.</item>
    ///   <item>If no rule rejects, the final status is derived from warning count:
    ///         0 warnings → Approved, 1–2 warnings → ApprovedWithConditions, 3+ → ManualReview.</item>
    /// </list>
    /// </remarks>
    /// <param name="loanApplication">The application to evaluate.</param>
    /// <returns>A <see cref="LoanDecision"/> with the outcome and any reasons/warnings.</returns>
    public LoanDecision Run(LoanApplication loanApplication)
    {
        var context = new EligibilityContext
        {
            LoanApplication = loanApplication
        };

        foreach (var eligibilityRule in _rules)
        {
            eligibilityRule.Evaluate(context);

            // Short-circuit: if any rule rejects the application, stop processing immediately.
            // Subsequent rules are skipped — their logic is irrelevant once a hard rejection is issued.
            if (context.IsRejected)
            {
                return new LoanDecision
                {
                    ApplicationId = loanApplication.Id,
                    Status = LoanStatus.Rejected,
                    Reasons = [context.RejectionReason ?? "N/A"]
                };
            }
        }

        // Derive the final approval status from the number of warnings accumulated across all rules.
        // 0 warnings  → clean approval
        // 1–2 warnings → approved, but conditions apply (e.g. higher interest, extra documentation)
        // 3+ warnings  → too many flags; route to a human reviewer
        var status = context.Warnings.Count switch
        {
            0 => LoanStatus.Approved,
            <= 2 => LoanStatus.ApprovedWithConditions,
            _ => LoanStatus.ManualReview
        };

        return new LoanDecision
        {
            ApplicationId = loanApplication.Id,
            Status = status,
            Reasons = context.Warnings,
            ApprovedAmount = loanApplication.RequestedAmount
        };
    }
}
