namespace Drywall;

public record Board(string Name, decimal Width, decimal Length, decimal? Price)
{
    public void Validate()
    {
        Rules.Require(!string.IsNullOrWhiteSpace(Name) && Name.Length <= 48 && !Name.Any(char.IsControl),
            "Enter a board name up to 48 characters.");
        Rules.Require(Width is >= 1 and <= 20 && Length is >= 1 and <= 50, "Check board dimensions in feet.");
        Rules.Rate(Price, "Sheet price");
    }
}
public record OrderLine(Board Product, decimal Area, decimal Sheets)
{
    public decimal? Cost => Product.Price is decimal price ? Estimate.Money(price * Sheets) : null;
    public decimal Purchased => Product.Width * Product.Length * Sheets;
}
public sealed class Takeoff
{
    readonly Dictionary<Board, decimal> totals = new();
    public void Add(Trace trace, decimal faceArea, Terms terms, Board[] catalogue)
    {
        var standard = new Board("Project default", terms.Width, terms.Length, terms.SheetCost);
        void AddFace(int[] layers)
        {
            Rules.Require(layers.Length is >= 1 and <= 6, "Choose one to six layers per face.");
            foreach (int id in layers)
            {
                Rules.Require(id >= 0 && id <= catalogue.Length, "Missing catalogue board.");
                var product = id == 0 ? standard : catalogue[id - 1];
                totals[product] = totals.GetValueOrDefault(product) + faceArea;
            }
        }
        AddFace(trace.FaceA);
        if (!trace.Ceiling && trace.Sides == 2) AddFace(trace.FaceB);
    }
    public OrderLine[] Lines(decimal waste) => totals.Select(pair =>
        new OrderLine(pair.Key, pair.Value, decimal.Ceiling(pair.Value * (1 + waste / 100) /
            (pair.Key.Width * pair.Key.Length)))).ToArray();
}

// Reopened estimates compare by ordered product quantities, including prices.
public sealed class OrderLines(OrderLine[] lines) : System.Collections.ObjectModel.ReadOnlyCollection<OrderLine>(lines), IEquatable<OrderLines>
{
    public bool Equals(OrderLines? other) => other is not null && this.SequenceEqual(other);
    public override bool Equals(object? obj) => obj is OrderLines other && Equals(other);
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var line in this) hash.Add(line);
        return hash.ToHashCode();
    }
}
