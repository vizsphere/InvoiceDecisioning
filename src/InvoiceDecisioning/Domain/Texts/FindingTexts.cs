namespace InvoiceDecisioning.Domain;

/// <summary>
/// WHY an invoice was stopped: the texts that reviewers and auditors read.
///
/// The wording is in data/texts/finding-texts.json, so it can change without changing the code. This
/// class gives each text a name and formats its values. Load must be called once, at startup.
/// </summary>
public static class FindingTexts
{
    private static readonly List<TextTemplate> All = [];

    /// <summary>Loads the wording. If anything is wrong, it lists every problem and loads nothing.</summary>
    public static void Load(IReadOnlyDictionary<string, string> texts)
    {
        var problems = FindProblems(texts);
        if (problems.Count > 0)
            throw new InvalidDataException($"finding-texts.json has {problems.Count} problem(s):\n  - {string.Join("\n  - ", problems)}");

        foreach (var template in All) template.Load(texts);
    }

    public static IReadOnlyList<string> FindProblems(IReadOnlyDictionary<string, string> texts)
    {
        var unknownNames = texts.Keys.Except(All.Select(template => template.Name)).Select(name => $"\"{name}\" is not a known text");
        return [.. All.SelectMany(template => template.FindProblems(texts)), .. unknownNames];
    }

    private static TextTemplate Define(string name, params string[] placeholders)
    {
        var template = new TextTemplate(name, placeholders);
        All.Add(template);
        return template;
    }

    // Each rule below has a name, which matches docs/02-approval-rules.md, and one or more texts.

    // ── R00: payment system ──
    public const string PostingRule = "ERP posting";

    private static readonly TextTemplate PostingFailedText = Define("postingFailed", "attempts");
    public static string PostingFailed(int attempts) => PostingFailedText.Fill($"{attempts}");

    // ── R01: required fields ──
    public const string RequiredFieldsRule = "Required fields present";

    private static readonly TextTemplate MissingFieldsText = Define("missingFields", "fields");
    public static string MissingFields(IEnumerable<string> fields) => MissingFieldsText.Fill(string.Join(", ", fields));

    // ── R02: reading confidence ──
    public const string ReadingConfidenceRule = "Extraction confidence";

    private static readonly TextTemplate LowConfidenceText = Define("lowConfidence", "confidence", "minimum", "fields");
    public static string LowConfidence(double confidence, double minimum, IEnumerable<string> weakFields) =>
        LowConfidenceText.Fill($"{confidence:0.00}", $"{minimum:0.00}", string.Join(", ", weakFields));

    // ── R03: suspicious text ──
    public const string SuspiciousTextRule = "No instruction-like text";

    private static readonly TextTemplate SuspiciousTextText = Define("suspiciousText", "phrases");
    public static string SuspiciousText(IEnumerable<string> phrases) =>
        SuspiciousTextText.Fill(string.Join(", ", phrases.Select(phrase => $"\"{phrase}\"")));

    // ── R04: vendor status ──
    public const string VendorStatusRule = "Vendor known and active";

    private static readonly TextTemplate VendorUnknownText = Define("vendorUnknown", "supplier");
    public static string VendorUnknown(string? supplier) => VendorUnknownText.Fill(supplier);

    private static readonly TextTemplate VendorBlockedText = Define("vendorBlocked", "vendor", "note");
    public static string VendorBlocked(Vendor vendor) => VendorBlockedText.Fill(vendor.Name, vendor.Note);

    private static readonly TextTemplate VendorOnHoldText = Define("vendorOnHold", "vendor", "note");
    public static string VendorOnHold(Vendor vendor) => VendorOnHoldText.Fill(vendor.Name, vendor.Note);

    // ── R05: vendor name ──
    public const string VendorConfirmedRule = "Vendor name confirmed";

    private static readonly TextTemplate VendorLooksAlikeText = Define("vendorLooksAlike", "supplier", "vendor");
    public static string VendorLooksAlike(string? supplier, string? vendor) => VendorLooksAlikeText.Fill(supplier, vendor);

    private static readonly TextTemplate VendorJudgedByModelText = Define("vendorJudgedByModel", "supplier", "vendor", "confidence");
    public static string VendorJudgedByModel(string? supplier, string? vendor, double confidence) =>
        VendorJudgedByModelText.Fill(supplier, vendor, $"{confidence:0.00}");

    // ── R06: duplicates ──
    public const string DuplicateRule = "Not a duplicate";

    private static readonly TextTemplate PossibleDuplicateText = Define("possibleDuplicate", "reason");
    public static string PossibleDuplicate(string? reason) => PossibleDuplicateText.Fill(reason);

    private static readonly TextTemplate AlreadyPaidText = Define("alreadyPaid", "invoice");
    private static readonly TextTemplate AlreadyPaidWithDateText = Define("alreadyPaidWithDate", "invoice", "date");
    public static string AlreadyPaid(PaidInvoice paid) => paid.Date.Length > 0
        ? AlreadyPaidWithDateText.Fill(paid.InvoiceNumber, paid.Date)
        : AlreadyPaidText.Fill(paid.InvoiceNumber);

    private static readonly TextTemplate SameAsPaidText = Define("sameAsPaid", "invoice");
    public static string SameAsPaid(PaidInvoice paid) => SameAsPaidText.Fill(paid.InvoiceNumber);

    // ── R07: blocked category ──
    public const string BlockedCategoryRule = "Category allowed";

    private static readonly TextTemplate CategoryBlockedText = Define("categoryBlocked", "category");
    public static string CategoryBlocked(string category) => CategoryBlockedText.Fill(category);

    // ── R08: currency ──
    public const string CurrencyRule = "Base currency";

    private static readonly TextTemplate ForeignCurrencyText = Define("foreignCurrency", "currency");
    public static string ForeignCurrency(string currency) => ForeignCurrencyText.Fill(currency);

    // ── R09: purchase order ──
    public const string PurchaseOrderRule = "Purchase order match";

    private static readonly TextTemplate OrderRequiredText = Define("orderRequired", "limit");
    public static string OrderRequired(decimal limit) => OrderRequiredText.Fill(Money.Format(limit));

    private static readonly TextTemplate OrderNotFoundText = Define("orderNotFound", "order");
    public static string OrderNotFound(string order) => OrderNotFoundText.Fill(order);

    private static readonly TextTemplate OrderNotOpenText = Define("orderNotOpen", "order", "status");
    public static string OrderNotOpen(PurchaseOrder order) => OrderNotOpenText.Fill(order.Number, order.Status.ToLowerInvariant());

    private static readonly TextTemplate OrderOfAnotherVendorText = Define("orderOfAnotherVendor", "order", "vendor");
    public static string OrderOfAnotherVendor(PurchaseOrder order) => OrderOfAnotherVendorText.Fill(order.Number, order.VendorId);

    private static readonly TextTemplate OrderExceededText = Define("orderExceeded", "amount", "remaining", "order", "tolerance");
    public static string OrderExceeded(decimal net, PurchaseOrder order, decimal tolerance) =>
        OrderExceededText.Fill(Money.Format(net), Money.Format(order.Remaining), order.Number, Money.Format(tolerance));

    // ── R10: VAT ──
    public const string VatRule = "VAT arithmetic";

    private static readonly TextTemplate WrongVatText = Define("wrongVat", "vat", "rate", "amount", "expected");
    public static string WrongVat(decimal vat, decimal rate, decimal net, decimal expected) =>
        WrongVatText.Fill(Money.Format(vat), $"{rate:P0}", Money.Format(net), Money.Format(expected));

    // ── R11: category limit ──
    public const string CategoryLimitRule = "Category limit";

    private static readonly TextTemplate OverCategoryLimitText = Define("overCategoryLimit", "amount", "category", "limit");
    public static string OverCategoryLimit(decimal net, string category, decimal limit) =>
        OverCategoryLimitText.Fill(Money.Format(net), category, Money.Format(limit));

    // ── R12: budget ──
    public const string BudgetRule = "Cost-centre budget";

    private static readonly TextTemplate NoCostCentreText = Define("noCostCentre");
    public static string NoCostCentre => NoCostCentreText.Fill();

    private static readonly TextTemplate UnknownCostCentreText = Define("unknownCostCentre", "costCentre");
    public static string UnknownCostCentre(string costCentre) => UnknownCostCentreText.Fill(costCentre);

    private static readonly TextTemplate OverBudgetText = Define("overBudget", "amount", "remaining", "budget");
    public static string OverBudget(decimal net, Budget budget) =>
        OverBudgetText.Fill(Money.Format(net), Money.Format(budget.Remaining), budget.Name);

    // ── R13: approval authority ──
    public const string ApprovalAuthorityRule = "Approval authority";

    private static readonly TextTemplate AboveLimitText = Define("aboveLimit", "total", "limit", "approver");
    private static readonly TextTemplate AboveLimitTwoApproversText = Define("aboveLimitTwoApprovers", "total", "limit", "approver");
    public static string AboveAutomaticLimit(decimal total, decimal limit, ApprovalBand band)
    {
        var template = band.SecondApprover ? AboveLimitTwoApproversText : AboveLimitText;
        return template.Fill(Money.Format(total), Money.Format(limit), band.Role.ToString());
    }

    // ── Why a value that was read isn't trusted ──
    private static readonly TextTemplate FieldMissingText = Define("fieldMissing", "field");
    public static string FieldMissing(string field) => FieldMissingText.Fill(field);

    private static readonly TextTemplate TextNotOnPageText = Define("textNotOnPage", "field", "value");
    public static string NotOnPage(string field, string value) => TextNotOnPageText.Fill(field, value);

    private static readonly TextTemplate AmountNotOnPageText = Define("amountNotOnPage", "field", "value");
    public static string NotOnPage(string field, decimal value) => AmountNotOnPageText.Fill(field, $"{value:N2}");

    private static readonly TextTemplate TextReadingsDisagreeText = Define("textReadingsDisagree", "field", "first", "second");
    public static string ReadingsDisagree(string field, string first, string second) => TextReadingsDisagreeText.Fill(field, first, second);

    private static readonly TextTemplate AmountReadingsDisagreeText = Define("amountReadingsDisagree", "field", "first", "second");
    public static string ReadingsDisagree(string field, decimal first, decimal second) =>
        AmountReadingsDisagreeText.Fill(field, $"{first:N2}", $"{second:N2}");

    private static readonly TextTemplate InvalidDateText = Define("invalidDate", "date");
    public static string InvalidDate(string date) => InvalidDateText.Fill(date);

    private static readonly TextTemplate LinesDoNotAddUpText = Define("linesDoNotAddUp", "lines", "subtotal");
    public static string LinesDoNotAddUp(decimal lines, decimal subtotal) => LinesDoNotAddUpText.Fill($"{lines:N2}", $"{subtotal:N2}");

    private static readonly TextTemplate TotalDoesNotAddUpText = Define("totalDoesNotAddUp", "subtotal", "tax", "sum", "total");
    public static string TotalDoesNotAddUp(decimal subtotal, decimal tax, decimal total) =>
        TotalDoesNotAddUpText.Fill($"{subtotal:N2}", $"{tax:N2}", $"{subtotal + tax:N2}", $"{total:N2}");
}
