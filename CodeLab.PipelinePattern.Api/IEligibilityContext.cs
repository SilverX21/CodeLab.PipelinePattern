namespace CodeLab.PipelinePattern.Api;

public interface IEligibilityContext
{
    int Order { get; }
    void Evaluate(EligibilityContext context);
}