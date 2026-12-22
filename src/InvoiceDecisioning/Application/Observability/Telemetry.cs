using System.Diagnostics.Metrics;

namespace InvoiceDecisioning.Application;

/// <summary>
/// What we count while the agent works. Watch the numbers live with the free "dotnet-counters" tool:
/// see docs/05-guardrails-and-monitoring.md.
/// </summary>
public static class Telemetry
{
    private static readonly Meter Meter = new("InvoiceDecisioning");

    public static readonly Counter<long> Decisions = Meter.CreateCounter<long>("invoice.decisions", description: "Decisions by outcome and approver");
    public static readonly Counter<long> Findings = Meter.CreateCounter<long>("invoice.findings", description: "Rules that fired, by rule id");
    public static readonly Histogram<double> ExtractionConfidence = Meter.CreateHistogram<double>("invoice.extraction.confidence", description: "Weakest-field reading confidence per document");
    public static readonly Histogram<double> DecisionDuration = Meter.CreateHistogram<double>("invoice.decision.duration", unit: "ms", description: "Time to decide one document");
    public static readonly Counter<double> AutoApprovedValue = Meter.CreateCounter<double>("invoice.auto_approved.value", unit: "GBP", description: "Gross value approved with no person involved");
    public static readonly Counter<long> ErpFailures = Meter.CreateCounter<long>("invoice.erp.failures", description: "ERP posting attempts that failed");
    public static readonly Counter<long> ModelFailures = Meter.CreateCounter<long>("invoice.model.failures", description: "Model replies that could not be read");
    public static readonly Counter<long> Overrides = Meter.CreateCounter<long>("invoice.feedback.overrides", description: "Human overrides, by kind");
}
