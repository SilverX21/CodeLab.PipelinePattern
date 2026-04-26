using CodeLab.PipelinePattern.Api;
using CodeLab.PipelinePattern.Api.Rule;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();

// Register each rule as IEligibilityContext.
// The DI container collects all registrations for IEligibilityContext into a single
// IEnumerable<IEligibilityContext>, which EligibilityPipeline receives in its constructor.
// To add a new rule to the pipeline, register it here — no other changes needed.
builder.Services.AddTransient<IEligibilityContext, AgeRule>();
builder.Services.AddTransient<IEligibilityContext, MinimumIncomeRule>();
builder.Services.AddTransient<IEligibilityContext, DebtToIncomeRule>();
builder.Services.AddTransient<IEligibilityContext, LoanAmountRule>();
builder.Services.AddTransient<IEligibilityContext, EmploymentRule>();

// Register the pipeline itself. Transient lifetime ensures a fresh, correctly ordered
// rule set is constructed for each request.
builder.Services.AddTransient<EligibilityPipeline>();

var app = builder.Build();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

// Endpoint: evaluate a set of loan applications through the eligibility pipeline.
// The pipeline is injected by the DI container and evaluates each application in turn.
app.MapGet("applications", async (EligibilityPipeline pipeline, CancellationToken cancellationToken) =>
{
    var applications = new List<LoanApplication>
    {
        new()
        {
            Id = 1,
            ApplicationName = "John Cena",
            DateOfBirth = new DateTime(1990, 4, 20),
            AnnualIncome = 3_400_000,
            ExistingMonthlyDebt = 1_000,
            RequestedAmount = 26_000,
            TermMonths = 60,
            EmploymentStatus = EmploymentStatus.Employed,
            YearsEmployed = 10,
            CountryCode = "US"
        }
    };

    var decisions = new List<LoanDecision>();

    foreach (var application in applications)
    {
        var decision = pipeline.Run(application);
        decisions.Add(decision);
    }

    return Results.Ok(decisions);
});

app.Run();
