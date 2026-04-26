namespace CodeLab.PipelinePattern.Api.Rule;

/// <summary>
/// Pipeline rule that validates the applicant's employment status and stability.
/// Runs last among current rules (Order = 50), as employment context refines
/// the income picture already established by earlier rules.
/// </summary>
public class EmploymentRule : IEligibilityContext
{
    /// <inheritdoc/>
    public int Order => 50;

    /// <inheritdoc/>
    public void Evaluate(EligibilityContext context)
    {
        // Unemployed applicants with income below €30,000 have no stable repayment source.
        // Note: unemployed applicants with income ≥ €30,000 (e.g. investment income) are permitted.
        if (context.LoanApplication.EmploymentStatus == EmploymentStatus.Unemployed
            && context.LoanApplication.AnnualIncome < 30_000)
        {
            context.Reject("Unemployed with insufficient income");
            return;
        }

        // Self-employed applicants with less than 2 years of trading history are higher risk
        // (income may not be stable yet) — flag for review without hard rejection.
        if (context.LoanApplication.EmploymentStatus == EmploymentStatus.SelfEmployed
            && context.LoanApplication.YearsEmployed < 2)
        {
            context.Warn("Self-employed for less than 2 years");
        }
    }
}
