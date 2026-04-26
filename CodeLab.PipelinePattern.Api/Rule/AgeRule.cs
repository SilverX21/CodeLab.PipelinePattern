namespace CodeLab.PipelinePattern.Api.Rule;

/// <summary>
/// Pipeline rule that validates the applicant's age.
/// Runs first (Order = 10) as age is a fundamental eligibility gate —
/// rejecting under-18 applicants early avoids unnecessary downstream checks.
/// </summary>
public class AgeRule : IEligibilityContext
{
    /// <inheritdoc/>
    public int Order => 10;

    /// <inheritdoc/>
    public void Evaluate(EligibilityContext context)
    {
        // Calculate age by subtracting birth year from current year.
        // The second line corrects for cases where the birthday hasn't occurred yet this year:
        // if today is before the birthday in the current year, the person hasn't turned that age yet.
        int age = DateTime.Today.Year - context.LoanApplication.DateOfBirth.Year;
        if (context.LoanApplication.DateOfBirth > DateTime.Today.AddYears(-age))
            age--;

        if (age < 18)
        {
            context.Reject("Applicant must be at least 18 years old");
            return;
        }

        // Over-65 is a soft flag, not a hard rejection — the application still proceeds,
        // but the elevated risk is noted for human review or conditional approval.
        if (age > 65)
        {
            context.Warn("Applicant age exceeds standard policy limit");
        }
    }
}
