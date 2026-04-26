namespace CodeLab.PipelinePattern.Api.Rule;

/// <summary>
/// Pipeline rule that validates the requested loan amount against policy limits.
/// Runs fourth (Order = 40), after income and DTI are confirmed.
/// </summary>
public class LoanAmountRule : IEligibilityContext
{
    /// <inheritdoc/>
    public int Order => 40;

    /// <inheritdoc/>
    public void Evaluate(EligibilityContext context)
    {
        // Below €1,000: administratively not viable — processing costs outweigh the loan value.
        if (context.LoanApplication.RequestedAmount < 1_000)
        {
            context.Reject("Requested amount below minimum (1.000 €)");
            return;
        }

        // Above €100,000: exceeds the standard automated approval ceiling.
        // Not an automatic rejection — larger loans may still be approved but warrant human review.
        if (context.LoanApplication.RequestedAmount > 100_000)
        {
            context.Warn("Requested amount exceeds standard approval limit");
        }
    }
}
