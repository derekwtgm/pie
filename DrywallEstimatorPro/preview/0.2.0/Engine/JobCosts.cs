namespace Drywall;

public record Supply(string Name, decimal Coverage, decimal? UnitCost)
{
    public decimal Quantity(decimal finishArea) => decimal.Ceiling(finishArea / Coverage);
}
public record Expense(string Name, decimal Amount);
public record JobCosts(decimal? HangingRate = null, decimal Other = 0, int Crews = 1,
    decimal? HangingWeekly = null, int WaitDays = 0)
{
    public Expense[] Expenses { get; init; }=[];
    public Supply[] Supplies { get; init; } = [];
    public decimal? Additional(decimal finishArea, decimal boardArea)
    {
        Rules.Rate(HangingRate, "Hanging rate");
        Rules.Rate(Other, "Additional costs");
        Rules.Require(Crews is >= 1 and <= 100 && WaitDays is >= 0 and <= 365 &&
            HangingWeekly is null or > 0 and <= 10000000, "Check crew count, hanging production and wait days.");
        decimal? cost = Other + Estimate.Money((HangingRate ?? 0) * boardArea);
        foreach(var item in Expenses)
        {
            Rules.Require(!string.IsNullOrWhiteSpace(item.Name),"Name the expense.");
            Rules.Rate(item.Amount,item.Name);
            cost+=Estimate.Money(item.Amount);
        }
        foreach (var item in Supplies)
        {
            Rules.Require(item.Coverage is >= .01m and <= 10000000, "Enter positive coverage per package.");
            Rules.Rate(item.UnitCost, item.Name);
            cost += item.UnitCost is decimal price ? Estimate.Money(price * item.Quantity(finishArea)) : null;
        }
        return cost;
    }
    public bool Included => Expenses.Length>0 || HangingRate.HasValue || Supplies.Length > 0 || Other > 0;
}
