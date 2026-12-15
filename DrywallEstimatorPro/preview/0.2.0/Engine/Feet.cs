using System.Globalization;
using System.Text.RegularExpressions;

namespace Drywall;

public static class Feet
{
    public static decimal Parse(string input)
    {
        string text = input.Trim().Replace('′', (char)39).Replace('’', (char)39).Replace('″', '"').Replace('”', '"');
        if (decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)) return value;
        var match = Regex.Match(text, """^(?:(?<feet>[0-9]+)'\s*)?(?:-?\s*(?:(?<whole>[0-9]+(?:\.[0-9]+)?)\s*)?(?:(?<num>[0-9]+)/(?<den>[0-9]+))?")?$""",
            RegexOptions.NonBacktracking);
        bool Has(string name) => match.Groups[name].Success;
        decimal Part(string name) => Has(name) ? decimal.Parse(match.Groups[name].Value, CultureInfo.InvariantCulture) : 0;
        Rules.Require(match.Success && (Has("feet") || Has("whole") || Has("num")) &&
            (!text.EndsWith('"') || Has("whole") || Has("num")) && (Has("feet") || !text.StartsWith('-')),
            "Use decimal feet, 8' 6\" or 6' 2 1/2\".");
        decimal inches = Part("whole");
        if (Has("num"))
        {
            Rules.Require(Part("den") > Part("num") && (!Has("whole") ||
                (!match.Groups["whole"].Value.Contains('.') && match.Groups["num"].Index > match.Groups["whole"].Index + match.Groups["whole"].Length)),
                "Check the inch fraction. Separate whole inches with a space.");
            inches += Part("num") / Part("den");
        }
        Rules.Require(!Has("feet") || inches < 12, "Use fewer than 12 inches after feet.");
        return Part("feet") + inches / 12;
    }
}
