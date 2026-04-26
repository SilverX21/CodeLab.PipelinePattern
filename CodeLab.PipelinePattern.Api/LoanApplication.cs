namespace CodeLab.PipelinePattern.Api;

/// <summary>
/// Represents a loan application submitted for eligibility evaluation.
/// This is the input to the pipeline — rules read from it but must not modify it.
/// </summary>
public class LoanApplication
{
    /// <summary>The applicant's date of birth. Used to calculate age in <c>AgeRule</c>.</summary>
    public DateTime DateOfBirth { get; set; }

    /// <summary>The applicant's full name.</summary>
    public string ApplicationName { get; set; }

    /// <summary>ISO 3166-1 alpha-2 country code for the applicant's country of residence (e.g. "PT", "US").</summary>
    public string CountryCode { get; set; }

    /// <summary>Unique identifier for this application.</summary>
    public int Id { get; set; }

    /// <summary>Not used by the eligibility pipeline. Present for caller convenience; the pipeline always returns decisions via <see cref="LoanDecision"/>.</summary>
    public LoanStatus Status { get; set; }

    /// <summary>Not used by the eligibility pipeline. Present for caller convenience; the pipeline always returns decisions via <see cref="LoanDecision"/>.</summary>
    public List<string> Reasons { get; set; }

    /// <summary>The applicant's gross annual income in euros. Used by <c>MinimumIncomeRule</c>, <c>DebtToIncomeRule</c>, and <c>EmploymentRule</c>.</summary>
    public decimal AnnualIncome { get; set; }

    /// <summary>The loan amount requested by the applicant in euros. Used by <c>LoanAmountRule</c> and <c>DebtToIncomeRule</c>.</summary>
    public decimal RequestedAmount { get; set; }

    /// <summary>The applicant's existing monthly debt obligations in euros (e.g. rent, other loans). Used by <c>DebtToIncomeRule</c>.</summary>
    public decimal ExistingMonthlyDebt { get; set; }

    /// <summary>The requested loan repayment term in months. Used by <c>DebtToIncomeRule</c> to estimate monthly payment.</summary>
    public int TermMonths { get; set; }

    /// <summary>Number of years the applicant has been employed in their current role. Used by <c>EmploymentRule</c>.</summary>
    public int YearsEmployed { get; set; }

    /// <summary>The applicant's current employment status. Used by <c>EmploymentRule</c>.</summary>
    public EmploymentStatus EmploymentStatus { get; set; }
}

/// <summary>
/// The outcome of running a <see cref="LoanApplication"/> through the <c>EligibilityPipeline</c>.
/// Returned by <c>EligibilityPipeline.Run</c>.
/// </summary>
public sealed class LoanDecision
{
    /// <summary>The ID of the <see cref="LoanApplication"/> this decision corresponds to.</summary>
    public int ApplicationId { get; set; }

    /// <summary>The final eligibility status determined by the pipeline. See <see cref="LoanStatus"/> for all possible values.</summary>
    public LoanStatus Status { get; set; }

    /// <summary>
    /// The reasons behind this decision.
    /// On rejection: contains the single rejection reason.
    /// On approval: contains any warnings accumulated during the pipeline run.
    /// </summary>
    public List<string> Reasons { get; set; }

    /// <summary>
    /// The approved loan amount. Equals <see cref="LoanApplication.RequestedAmount"/> when approved.
    /// Zero when rejected.
    /// </summary>
    public decimal ApprovedAmount { get; set; }
}

/// <summary>Possible outcomes for a loan application after pipeline evaluation.</summary>
public enum LoanStatus
{
    /// <summary>All rules passed with no warnings.</summary>
    Approved,

    /// <summary>A rule issued a hard rejection. See <see cref="LoanDecision.Reasons"/> for the cause.</summary>
    Rejected,

    /// <summary>No rejections, but 1–2 warnings were raised. Additional conditions may apply.</summary>
    ApprovedWithConditions,

    /// <summary>No rejections, but 3 or more warnings require a human reviewer to assess.</summary>
    ManualReview
}

/// <summary>The applicant's current employment situation.</summary>
public enum EmploymentStatus
{
    /// <summary>Not currently employed.</summary>
    Unemployed,

    /// <summary>Employed by an organisation.</summary>
    Employed,

    /// <summary>Running their own business or working as a freelancer.</summary>
    SelfEmployed,
}
