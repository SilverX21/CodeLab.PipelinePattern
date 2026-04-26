namespace CodeLab.PipelinePattern.Api.Rule;

/// <summary>
/// Pipeline rule that validates the applicant's debt-to-income (DTI) ratio.
/// DTI = (existing monthly debt + proposed monthly payment) / monthly income.
/// Runs third (Order = 30), after basic income is confirmed, as it requires income to be non-zero.
/// </summary>
public class DebtToIncomeRule : IEligibilityContext
{
    /// <inheritdoc/>
    public int Order => 30;

    /// <inheritdoc/>
    public void Evaluate(EligibilityContext context)
    {
        // Derive monthly income and estimated monthly payment from annual/total figures.
        decimal monthlyIncome = context.LoanApplication.AnnualIncome / 12;
        decimal proposedPayment = context.LoanApplication.RequestedAmount / context.LoanApplication.TermMonths;

        // DTI ratio = fraction of monthly income already committed to debt (existing + new loan).
        decimal dtiRatio = (context.LoanApplication.ExistingMonthlyDebt + proposedPayment) / monthlyIncome;

        // Above 50%: the applicant cannot reliably service the loan — hard rejection.
        if (dtiRatio > 0.50m)
        {
            context.Reject($"Debt-to-income ratio ({dtiRatio:P0}) exceeds maximum (50%)");
            return;
        }

        // Above 36%: elevated but not disqualifying — flag for review or conditional approval.
        if (dtiRatio > 0.36m)
            context.Warn($"Elevated debt-to-income ratio ({dtiRatio:P0})");
    }
}
