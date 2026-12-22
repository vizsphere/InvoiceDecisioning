using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>Step 5: the rules decide. No AI is used here.</summary>
public sealed class PolicyStep(RuleBook rules, IProgress<string> progress) : InvoiceStep("policy")
{
    protected override Task RunAsync(Invoice invoice, CancellationToken ct)
    {
        progress.Report(StepTexts.ApplyingRules);

        var outcome = rules.Review(invoice);
        invoice.Decide(outcome);

        var ruleIds = outcome.Findings.Select(finding => finding.RuleId).Distinct();
        invoice.AddTrace(invoice.IsApproved ? StepTexts.AllRulesPass : StepTexts.RulesFired(ruleIds, outcome.Decision));
        return Task.CompletedTask;
    }
}
