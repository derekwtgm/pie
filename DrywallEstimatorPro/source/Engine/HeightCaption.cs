namespace Drywall;

// Which height labels on the plan are drawn bold: anything whose top is over 10 ft from the floor.
public static class HeightCaption
{
    public const decimal High = 10;
    // A gable face stands on its eave (CeilingLevel). A ceiling carries its level on its first point only.
    public static bool Bold(Trace t, int i) => t.Ceiling ? i == 0 && t.CeilingLevel > High : (t.CeilingLevel ?? 0) + t.At(i) > High;
    public static string Wall(Trace t, int i) => $"{t.At(i):0.##} ft" + (t.CeilingLevel is decimal floor ? $" above {floor:0.##} ft" : "");
}
