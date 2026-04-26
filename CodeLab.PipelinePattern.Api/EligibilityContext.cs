namespace CodeLab.PipelinePattern.Api;

/// <summary>
/// The shared mutable state that flows through the eligibility pipeline.
/// Created once per <see cref="EligibilityPipeline.Run"/> call and passed to every rule in sequence.
/// Rules read application data from <see cref="LoanApplication"/> and write decisions
/// back via <see cref="Reject"/> and <see cref="Warn"/>.
/// </summary>
public sealed class EligibilityContext
{
    /// <summary>
    /// The loan application being evaluated in this pipeline run.
    /// Treat as read-only — rules must not modify this object.
    /// </summary>
    public required LoanApplication LoanApplication { get; init; }

    /// <summary>
    /// Soft flags accumulated across all rules during the pipeline run.
    /// A non-empty list results in <see cref="LoanStatus.ApprovedWithConditions"/> or
    /// <see cref="LoanStatus.ManualReview"/> depending on count.
    /// </summary>
    public List<string> Warnings { get; set; } = [];

    /// <summary>
    /// Indicates whether any rule has rejected this application.
    /// When <c>true</c>, the pipeline stops processing further rules immediately.
    /// Set via <see cref="Reject"/>; never set directly.
    /// </summary>
    public bool IsRejected { get; set; }

    /// <summary>
    /// The human-readable reason for rejection.
    /// Only meaningful when <see cref="IsRejected"/> is <c>true</c>.
    /// Set via <see cref="Reject"/>; never set directly.
    /// </summary>
    public string? RejectionReason { get; set; }

    /// <summary>
    /// Marks the application as rejected with the given reason and stops further evaluation.
    /// The pipeline checks <see cref="IsRejected"/> after each rule and short-circuits on <c>true</c>.
    /// </summary>
    /// <param name="reason">A clear, user-facing explanation of why the application was rejected.</param>
    public void Reject(string reason)
    {
        IsRejected = true;
        RejectionReason = reason;
    }

    /// <summary>
    /// Adds a soft warning without rejecting the application.
    /// The pipeline continues running subsequent rules after a warning.
    /// Warning count determines the final approval status — see <see cref="EligibilityPipeline.Run"/>.
    /// </summary>
    /// <param name="reason">A description of the condition that triggered the warning.</param>
    public void Warn(string reason) => Warnings.Add(reason);
}
