namespace InvoiceDecisioning.Domain;

/// <summary>What one cost centre may spend this month.</summary>
public sealed class Budget(string costCentre, string name, decimal monthlyBudget, decimal spentThisMonth)
{
    public string CostCentre { get; } = costCentre;
    public string Name { get; } = name;
    public decimal MonthlyBudget { get; } = monthlyBudget;
    public decimal SpentThisMonth { get; private set; } = spentThisMonth;

    public decimal Remaining => MonthlyBudget - SpentThisMonth;

    public void Spend(decimal net) => SpentThisMonth += net;
}
