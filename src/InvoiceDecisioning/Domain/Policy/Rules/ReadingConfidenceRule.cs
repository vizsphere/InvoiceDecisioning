namespace InvoiceDecisioning.Domain;

public sealed class ReadingConfidenceRule() : ApprovalRule("R02", FindingTexts.ReadingConfidenceRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        var confidence = invoice.Confidence;
        var floor = policy.ExtractionConfidenceFloor;
        if (confidence.Overall >= floor) yield break;

        yield return SendToPerson(FindingTexts.LowConfidence(confidence.Overall, floor, confidence.FieldsBelow(floor)));
    }
}
