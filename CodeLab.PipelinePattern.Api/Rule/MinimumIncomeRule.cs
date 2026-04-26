namespace CodeLab.PipelinePattern.Api.Rule;

/// <summary>
/// Pipeline rule that enforces a minimum annual income threshold.
/// Runs second (Order = 20) — income is a fundamental qualifier checked early
/// before more complex ratio calculations in later rules.
/// </summary>
public class MinimumIncomeRule : IEligibilityContext
{
    /// <inheritdoc/>
    public int Order => 20;

    /// <inheritdoc/>
    public void Evaluate(EligibilityContext context)
    {
        // Hard floor: applicants below €20,000 annual income cannot service any loan.
        if (context.LoanApplication.AnnualIncome < 20_000)
        {
            context.Reject("Annual income below minimum threshold (20,000 €)");
        }
    }
}
