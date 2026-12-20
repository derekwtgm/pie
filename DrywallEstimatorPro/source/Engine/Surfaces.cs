namespace Drywall;

// Finish surfaces reported separately on estimates. Every measured square foot
// falls in exactly one kind, so the kinds always add up to the installed total.
public static class SurfaceKind
{
    public const string Walls="Walls", Gable="Gable-end walls", BulkheadSide="Bulkhead sides and vertical transitions",
        Flat="Flat ceilings", Sloped="Sloped ceilings", Vaulted="Vaulted ceilings", Cathedral="Cathedral ceilings",
        Bulkhead="Bulkhead undersides", Soffit="Soffits", Specialty="Other specialty surfaces";
    public static readonly string[] WallKinds=[Walls,Gable,BulkheadSide,Specialty];
    public static readonly string[] CeilingKinds=[Flat,Sloped,Vaulted,Cathedral,Bulkhead,Soffit,Specialty];
    public static readonly string[] Order=[Walls,Gable,BulkheadSide,Flat,Sloped,Vaulted,Cathedral,Bulkhead,Soffit,Specialty];

    // The contractor's choice wins. Otherwise the kind follows from how the surface
    // was drawn: a ceiling with a rise is sloped (vaulted when made by the vault tool);
    // gable and bulkhead-side tools record their origin in the height source.
    public static string Of(Trace t)
    {
        if (t.Surface is string chosen) return chosen;
        var source=t.HeightSource??"";
        if (t.Ceiling)
            return t.RisePer12>0 ? source.StartsWith("Manual vault",StringComparison.Ordinal)?Vaulted:Sloped : Flat;
        if (source.StartsWith("Manual gable",StringComparison.Ordinal)) return Gable;
        if (source.StartsWith("Manual bulkhead side",StringComparison.Ordinal)) return BulkheadSide;
        return Walls;
    }
    public static string Label(string kind) => kind == Walls ? "Walls after opening deductions" : kind;
    public static void Validate(Trace t) =>
        Rules.Require(t.Surface is null || (t.Ceiling?CeilingKinds:WallKinds).Contains(t.Surface),
            t.Ceiling?"Choose a ceiling surface type.":"Choose a wall surface type.");
}
public record SurfaceArea(string Kind, decimal Area);
public sealed class SurfaceSplit(SurfaceArea[] items) : System.Collections.ObjectModel.ReadOnlyCollection<SurfaceArea>(items), IEquatable<SurfaceSplit>
{
    public bool Equals(SurfaceSplit? other) => other is not null && this.SequenceEqual(other);
    public override bool Equals(object? obj) => obj is SurfaceSplit other && Equals(other);
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var item in this) hash.Add(item);
        return hash.ToHashCode();
    }
    public int Length => Count;
}
