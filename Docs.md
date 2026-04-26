# Pipeline Pattern — Loan Eligibility System

## Overview

The **Pipeline Pattern** structures a process as a sequence of independent, ordered steps — called *stages* or *rules* — each operating on a shared context object. Each stage reads from and writes to that context, then passes it along to the next stage.

This approach replaces tangled chains of `if/else` blocks with a clean, extensible sequence where every rule has one job. Adding, removing, or reordering rules requires no changes to the orchestrator.

In this project, the pipeline evaluates a `LoanApplication` through a series of eligibility rules and produces a `LoanDecision` (Approved, Rejected, ApprovedWithConditions, or ManualReview).

---

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        Program.cs (DI)                      │
│  Registers: AgeRule, MinimumIncomeRule, DebtToIncomeRule,   │
│             LoanAmountRule, EmploymentRule, EligibilityPipeline │
└───────────────────────────┬─────────────────────────────────┘
                            │ DI resolves EligibilityPipeline,
                            │ injecting IEnumerable<IEligibilityContext>
                            ▼
                  ┌─────────────────────┐
                  │  EligibilityPipeline │  ← orchestrator
                  │  (sorted by Order)  │
                  └──────────┬──────────┘
                             │
              ┌──────────────▼──────────────┐
              │        EligibilityContext    │  ← shared state
              │  LoanApplication            │
              │  Warnings: List<string>     │
              │  IsRejected: bool           │
              │  RejectionReason: string?   │
              └─────────────────────────────┘
                             │
         ┌───────────────────┼────────────────────┐
         ▼                   ▼                    ▼
  ┌────────────┐    ┌─────────────────┐   ┌──────────────┐
  │  AgeRule   │    │ MinimumIncome   │   │    ...       │
  │  Order=10  │    │ Rule Order=20   │   │              │
  └────────────┘    └─────────────────┘   └──────────────┘
         │
         │ (short-circuit if IsRejected)
         ▼
  ┌──────────────────┐
  │   LoanDecision   │
  │  Approved /      │
  │  Rejected /      │
  │  ApprovedWith    │
  │  Conditions /    │
  │  ManualReview    │
  └──────────────────┘
```

---

## Component Reference

### `IEligibilityContext`

The contract every rule must implement. Two members:

| Member | Purpose |
|---|---|
| `int Order` | Determines execution position in the pipeline. Lower = runs first. |
| `void Evaluate(EligibilityContext context)` | Runs the rule's logic against the shared context. |

---

### `EligibilityContext`

The shared mutable state that flows through the pipeline. Rules read the application data and write decisions back via this object.

| Member | Purpose |
|---|---|
| `LoanApplication LoanApplication` | The input data for the current application being evaluated. |
| `List<string> Warnings` | Soft flags added by rules. Accumulate across all rules. |
| `bool IsRejected` | Set to `true` when a rule calls `Reject(...)`. Signals the pipeline to stop. |
| `string? RejectionReason` | The reason for rejection, set alongside `IsRejected`. |
| `void Reject(string reason)` | Marks the application as rejected and records the reason. |
| `void Warn(string reason)` | Adds a warning without rejecting. The pipeline continues. |

---

### `EligibilityPipeline`

The orchestrator. Receives all registered `IEligibilityContext` rules via dependency injection, sorts them by `Order`, and runs each in sequence.

On rejection: immediately returns a `LoanDecision` with `Status = Rejected`.
On completion: derives final status from warning count:

| Warnings | Status |
|---|---|
| 0 | `Approved` |
| 1–2 | `ApprovedWithConditions` |
| 3+ | `ManualReview` |

---

### Rules

| Rule | Order | Rejects When | Warns When |
|---|---|---|---|
| `AgeRule` | 10 | Applicant is under 18 | Applicant is over 65 |
| `MinimumIncomeRule` | 20 | Annual income < €20,000 | — |
| `DebtToIncomeRule` | 30 | DTI ratio > 50% | DTI ratio > 36% |
| `LoanAmountRule` | 40 | Requested amount < €1,000 | Requested amount > €100,000 |
| `EmploymentRule` | 50 | Unemployed with income < €30,000 | Self-employed for < 2 years |

> **Note on `LoanApplication.Status` and `LoanApplication.Reasons`:** These properties exist on the input model but are **not used or set by the pipeline**. The pipeline output is always a separate `LoanDecision` object. Treat `LoanApplication` as a pure input — the Anti-Patterns section explains why rules must not write back to it.

---

## Execution Flow

1. **DI Registration** (`Program.cs`): All rule classes are registered as `IEligibilityContext` with a transient lifetime. `EligibilityPipeline` is also registered as transient.

2. **Pipeline Construction**: When `EligibilityPipeline` is resolved, the DI container injects `IEnumerable<IEligibilityContext>` — all registered rules. The constructor sorts them by `Order` ascending.

3. **Context Initialisation**: `Run(LoanApplication)` creates a fresh `EligibilityContext` wrapping the application.

4. **Rule Evaluation Loop**: Each rule's `Evaluate(context)` is called in order. After every call, `IsRejected` is checked. If `true`, the loop breaks immediately (short-circuit).

5. **Decision**: If rejected, returns `LoanDecision { Status = Rejected, Reasons = [RejectionReason] }`. Otherwise, derives the final status from `context.Warnings.Count` and returns accordingly.

---

## Best Practices

- **One rule, one responsibility.** Each rule checks exactly one condition. If you find yourself writing `and` or `or` in a rule's description, split it.

- **Order your rules intentionally.** Put the cheapest, most likely-to-reject rules first (e.g. age, minimum income) to short-circuit early and avoid unnecessary computation.

- **Prefer warnings over rejections when uncertain.** A warning routes the application to human review; a rejection ends the process permanently. Reserve `Reject` for clear, hard disqualifiers.

- **Register all rules through DI.** The pipeline discovers rules via `IEnumerable<IEligibilityContext>` — if a rule isn't registered, it won't run. Never instantiate rules manually inside the pipeline.

- **Keep `EligibilityContext` focused.** Only add state to the context if multiple rules need to read or write it. Per-rule scratch space belongs in the rule itself.

- **Use `Order` gaps intentionally.** Spacing orders (10, 20, 30…) instead of (1, 2, 3…) leaves room to insert new rules between existing ones without renumbering.

---

## Anti-Patterns

- **Mutating `LoanApplication` inside a rule.** The application is input data — treat it as read-only. Rules that modify it create hidden dependencies between stages and make the pipeline unpredictable.

- **Rules with side effects.** A rule that sends an email, writes to a database, or calls an external API couples the pipeline to infrastructure and makes it impossible to run in isolation. Keep rules pure.

- **Ignoring `IsRejected` in a custom orchestrator.** If you extend or replace `EligibilityPipeline`, always check `context.IsRejected` after each `Evaluate` call. Skipping this check means subsequent rules run on an already-rejected application.

- **Bloating `EligibilityContext`.** Stuffing intermediate calculations or per-rule flags into the context makes it a "god object." If only one rule needs a value, keep it local to that rule.

- **Hardcoding rule order in the pipeline.** The pipeline should not know which rule runs first — that's what `Order` is for. Never sort by type name, index, or registration order.

---

## Extending the Pipeline

To add a new eligibility rule, follow these three steps:

**1. Implement `IEligibilityContext`**

> **Note:** The example below uses a hypothetical `CreditScore` property on `LoanApplication` to illustrate the pattern. In practice, add any new fields your rule needs to `LoanApplication` first.

```csharp
// Rule/CreditScoreRule.cs
namespace CodeLab.PipelinePattern.Api.Rule;

public class CreditScoreRule : IEligibilityContext
{
    // Runs after EmploymentRule (Order=50)
    public int Order => 60;

    public void Evaluate(EligibilityContext context)
    {
        if (context.LoanApplication.CreditScore < 500)
        {
            context.Reject("Credit score below minimum threshold (500)");
            return;
        }

        if (context.LoanApplication.CreditScore < 650)
        {
            context.Warn("Credit score below recommended threshold (650)");
        }
    }
}
```

**2. Register it in DI** (`Program.cs`)

```csharp
builder.Services.AddTransient<IEligibilityContext, CreditScoreRule>();
```

That's it. The pipeline picks it up automatically at the correct position.

**3. Verify the `Order`**

Check the [Rules table](#rules) above and pick an `Order` value that places your rule in the right position relative to existing rules. Leave gaps between values.

---

## Notes on Incomplete Components

### `LoanEligibilityService`

`LoanEligibilityService` exists as a stub class in the project but is not yet implemented. It is the intended integration point between the HTTP layer and the pipeline — future work will move the pipeline invocation logic from the endpoint in `Program.cs` into this service.
