using System.Globalization;
using System.Text.RegularExpressions;
namespace Drywall;

// Ceiling and bulkhead notes as people write them on drawings, beyond the "label and value" lines of Vertical:
//   a finish with its height on one line (GB - BH @ 3000, ACT @ 96", E = 108"),
//   a ceiling or bulkhead named with other words around it (EXISTING CEILING AT 2845 (SITE CONFIRM)),
//   a list of ceiling types (C1 = SUSPENDED ACOUSTIC TILE) and a room schedule with a ceiling height column.
// The samples and abbreviations of a legend are told from notes about rooms.
public static class CeilingNotes
{
    // HeightNote.Finish: a ceiling height with nothing beside it that says what the ceiling is made of.
    public const string NotKnown = "finish not known";
    // A ceiling this low is as often a bulkhead or the lowered strip over kitchen cabinets as the ceiling of a whole room. Canadian building
    // codes ask for about 2.1 m of headroom in the living areas of a dwelling, which drawings round to 7'-0" (2134 mm). Basements as low
    // and lower exist, so the height is still offered. It only never starts ticked.
    public const decimal LowForRoom = 7;
    // Metric drawings letter it 2134, 2135, 2140 or rounded to 2150, which is a hair more.
    public static bool Low(HeightNote n) => n.Surface == "Ceiling" && n.HasValue && n.Feet < LowForRoom + .06m;
    // Far more than any line needs: a busy computer can hold up a thread for a quarter of a second.
    static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    static Regex Words(string pattern) => new(@"\b(?:" + pattern + @")(?:\b|$)", RegexOptions.CultureInvariant, Limit);

    // The names of a bulkhead, and what a ceiling is made of. Text is compared after Vertical.Normal.
    const string BulkheadNames = @"BULK ?HEADS?|B'?HDS?|BLKHD|B/H|BH|SOFFITS?|DROP(?:PED)? (?:CEILINGS?|CLGS?)|DROPPED";
    static readonly Regex Bulkhead = Words(BulkheadNames), Named = Words(@"CEILINGS?|CLGS?|" + BulkheadNames);
    static readonly Regex Tile = Words(@"(?:ACT|ATC|ACP|ACS|APC|AT)-?\d{1,2}[A-Z]?|ACT|ATC|ACP|ACS|APC|T-? ?BAR|LAY-IN|ACOUSTIC(?:AL)?(?: (?:CEILING )?(?:TILES?|PANELS?))?|SUSP(?:ENDED)? (?:CEILINGS?|CLGS?)");
    static readonly Regex Board = Words(@"(?:GB|GWB)-?\d{1,2}[A-Z]?|GBP?|GWB|GYP(?:SUM)?(?: ?(?:BD|BOARD|WALLBOARD))?|DRYWALL|GYPROC|PLASTER|DW");
    // ALL GYP BD CEILINGS 9'-0" U.N.O. on a ceiling plan: it says nothing about a room there that has tiles or no ceiling.
    public static bool AboutBoard(HeightNote n) => n.General && n.Surface == "Ceiling" && Board.IsMatch(Vertical.Normal(n.Line));
    // Ceilings a drywall contractor does not board: named as such, never proposed as if they were drywall.
    static readonly (Regex Pattern, string Name)[] Others =
        [(Words(@"CONC(?:RETE)?|SLAB"), "concrete, not drywall"), (Words(@"WOOD|WD|CEDAR|PLY(?:WOOD)?"), "wood, not drywall"), (Words(@"METAL|MTL|STEEL|ALUM(?:INUM)?"), "metal, not drywall")];
    // The other material a text names, or null: GWB ON CONCRETE is drywall.
    public static string? Other(string text) => Board.IsMatch(text) ? null : Others.FirstOrDefault(o => o.Pattern.IsMatch(text)).Name;
    // The same for the words before a ceiling label, where only those next to it belong to the ceiling (LOBBY WOOD, not WOOD SHOP).
    public static string? Other(string words, bool beside) => Board.IsMatch(words) ? null : Other(string.Join(" ", words.Split(' ').Reverse().TakeWhile(w => Rest(w).Length == 0)));

    // Words that say nothing about what is measured or how high it is.
    static readonly HashSet<string> Plain = [.. ("EXISTING EXIST EXG EX XSTG XST'G NEW PROPOSED PAINTED PTD PNT PAINT EPOXY ACCENT P EP ALL TYP TYPICAL UNO UON U N O UNLESS NOTED OTHERWISE NORMAL " +
        "U/S UNDERSIDE B/O BO BOTTOM OF OFF LINE EDGE DASHED FINISHED FIN FINISH FINISHES FLOOR SECURE RATED FIRE FIRE-RATED RATING FRR ASSEMBLY SYSTEM THE A AN AND & OR ON MATCH AFF FF ABOVE HIGH HEIGHT HEIGHTS HT HGT ARE SHALL LEVEL ELEV ELEVATION EL IS TO AT @ = : - . \u2022 E " +
        "CLEAR CLR APPROX APPROXIMATELY APPROXIMATE NOMINAL NOM SITE FIELD CONFIRM CONFIRMED VERIFY VERIFIED VIF BE TILE TILES PANEL PANELS GRID CONTINUOUS PROVIDE INSTALL SUSPENDED SUSP").Split(' ')];
    // A limit, a condition, a distance from the ceiling, a wall or a size: the number is not the ceiling's height.
    static readonly Regex Refused = Words(@"MIN|MINIMUM|MAX|MAXIMUM|LEAST|OVER|UNDER|LESS|MORE|GREATER|THAN|EXCEED(?:S|ING)?|NOT|NO|SEE|REFER|IF|WHERE|WHEN|VAR(?:Y|IES|IABLE)|FROM|BELOW|BETWEEN|BTWN|SLOP(?:E|ES|ED|ING)|VAULT(?:ED|S)?|CATHEDRAL|REMOVED?|DEMO(?:LISH)?|RAISE|EXTEND|" +
        @"WALLS?|PARTITIONS?|STUDS?|FRAMING|FURRING|CHANNELS?|INSULATION|HATCH|ACCESS|OPENING|CLEARANCE|WIDE|WIDTH|LONG|LENGTH|DEEP|DEPTH|THICK|THK|DIA|SF|SQ|OC|O/C|SPAC(?:ED|ING)|X|AREA|STAIRS?|HEADROOM|(?:OR|DUCT|PLENUM) ABOVE|ABOVE (?:THE )?(?:NEW |EXISTING |SUSPENDED )?(?:CEILING|CLG|BULKHEAD|SOFFIT)|" +
        "MAIN|UPPER|LOWER|BASEMENT|GROUND|FIRST|SECOND|THIRD|FOURTH|MEZZANINE");
    // Fire ratings and board thicknesses carry numbers of their own. The fraction of 9'-1 1/2" is not one of them.
    static readonly Regex Ignored = new(@"\b\d(?:\.\d)?[ -]?(?:HOURS?|HRS?)\b|\b\d{1,2}(?:\.\d)?\s?MM\b|(?<!['\d]\s{0,2}-?\s{0,2}(?:\d{1,3}\s)?)\b(?:\d\s)?\d{1,2}/\d{1,2}\s?""|\bTYPE\s""?X""?", RegexOptions.CultureInvariant, Limit);
    const string Fraction = @"(?:\s+(?<n>\d{1,2})/(?<d>\d{1,2}))?";
    static readonly Regex Value = new(@"(?<![\w.'""/-])(?:(?<ft>\d{1,3})'\s*-?\s*(?<in>\d{1,2})" + Fraction + @"\s?""|(?<dec>\d{1,3}\.\d{1,2})'|(?<only>\d{1,2})'(?!\s*-?\s*\d)|(?<inch>\d{2,3})" + Fraction +
        @"\s?""|(?<m>\d\.\d{1,3})\s?M\b|(?<mm>\d{3}\s\d{3}|\d,\d{3}|\d{4,6})(?:\s?(?<unit>MM)\b)?(?!\d|['""/]|[.,]\d))", RegexOptions.CultureInvariant, Limit);
    static readonly Regex Tolerance = new(@"\+\s*/\s*-|\u00B1|\+-", RegexOptions.CultureInvariant, Limit);
    // 10'+ CEILINGS: ten feet or more, not a height.
    static readonly Regex OrMore = new(@"^\s?\+(?!\s*/?\s*-)", RegexOptions.CultureInvariant, Limit);
    static readonly Regex Lead = new(@"(?:@|=|\bAT)\s*(?:E|EL(?:EV(?:ATION)?)?)?\s*[=@:]?\s*$|\bE\s*[=@:]\s*$", RegexOptions.CultureInvariant, Limit);
    static readonly Regex Elevation = Words(@"EL(?:EV(?:ATION)?)?"), Underside = Words(@"U/S|UNDERSIDE|B/?O|BOTTOM OF|LEVEL|CLEAR|EL(?:EV(?:ATION)?)?"), Everywhere = Words("ALL|TYP|TYPICAL|UNO|UON|UNLESS|U N O"), Rough = Words("APPROX(?:IMATE(?:LY)?)?");
    static readonly Regex RoomName = new(@"^(?=.*[A-Z]{2}|[A-Z]\d)[A-Z][A-Z0-9'&/#-]*(?: [A-Z0-9'&/#-]+){0,2}$", RegexOptions.CultureInvariant, Limit);

    static decimal? Feet(Match m, out string? unit)
    {
        unit = null;
        decimal N(string group) => decimal.Parse(m.Groups[group].Value.Replace(" ", "").Replace(",", ""), CultureInfo.InvariantCulture);
        decimal part = m.Groups["d"].Success && N("d") != 0 ? N("n") / N("d") : 0;
        if (m.Groups["ft"].Success) return N("in") < 12 ? N("ft") + (N("in") + part) / 12 : null;
        if (m.Groups["dec"].Success) return N("dec");
        if (m.Groups["only"].Success) return N("only");
        if (m.Groups["inch"].Success) return (N("inch") + part) / 12;
        if (m.Groups["m"].Success) return N("m") / .3048m;
        if (!m.Groups["unit"].Success) unit = Vertical.MillimetresInferred;
        return N("mm") / 304.8m;
    }

    // What is left of a text without the words of construction (U/S GB, SUSPENDED, EXISTING): a room name, some other statement, or nothing.
    static string Rest(string words)
    {
        var s = Named.Replace(Board.Replace(Tile.Replace(words, " "), " "), " ");
        foreach (var o in Others) s = o.Pattern.Replace(s, " ");
        return string.Join(" ", Regex.Replace(s, @"([@=:,;()\[\]+\u00B1\u2022]|(?<=\s|^)[-/.]|[-/](?=\s|$))", " $1 ").Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => !Plain.Contains(w) && !"()[],;+/\u00B1".Contains(w)));
    }
    // Words before a ceiling label that only describe how it is built are not a room (U/S GB CEILING).
    public static bool Construction(string words) => Rest(words).Length == 0;
    public static bool Drywall(string words) => Board.IsMatch(words);
    // A drywall finish with no word for ceiling or bulkhead beside it (GWB 2100).
    public static bool BoardAlone(string line) => Board.IsMatch(line) && !Named.IsMatch(line);

    // Words in front of CEILING or CLEAR that make the number a limit, a clearance or a distance, not the ceiling's height.
    static readonly Regex Limited = Words("MIN|MINIMUM|MAX|MAXIMUM|LEAST|LESS|MORE|THAN|EXCEED(?:S|ING)?|HEADROOM|OPENINGS?|CLEARANCE|WIDTH|WIDE"), Leads = new(@"\b(?:AT|TO|FROM|ABOVE|BELOW|OVER|UNDER|ON|WITH|THRU|THROUGH)$", RegexOptions.CultureInvariant), Numbered = new(@"\b(?:ROOM|RM|SUITE|UNIT|NO|#)$", RegexOptions.CultureInvariant);
    public static bool Limits(string words, string label, bool plainNumber)
    {
        if (Limited.IsMatch(words)) return true;
        // CLEAR alone does not say that a height is meant: DRIVEWAY 20'-0" CLEAR is a width.
        if (label == "CLEAR" && !Construction(words) || (label.StartsWith("CLEAR ", StringComparison.Ordinal) || label.StartsWith("CLR", StringComparison.Ordinal)) && Clearance.IsMatch(words)) return true;
        // PIPE AT CEILING, WALL TILE TO U/S CEILING: something else is measured. A room's name does not end like that.
        if (!Construction(words) && Leads.IsMatch(Regex.Replace(words, @"(?: (?:U/S|UNDERSIDE|OF|THE|EXISTING|EXIST|EX|NEW|SUSPENDED|SUSP|FINISHED|FIN))+$", ""))) return true;
        // ROOM 2105 CEILING: the number is the room's.
        return plainNumber && Numbered.IsMatch(words);
    }
    // Words in front of a ceiling that name tile and no gypsum board: ACT, LOBBY T-BAR, SUSPENDED.
    public static bool Acoustic(string words) => Tile.IsMatch(words + " CEILING") && !Board.IsMatch(words);
    // A height worked out between two lines (a dimension, two elevations) is of the ceiling the upper one names:
    // U/S ACT CEILING is acoustic and U/S CONC. CEILING is concrete, however its height was found.
    public static HeightNote Of(HeightNote n, string? top)
    {
        if (n.Surface != "Ceiling" || top == null) return n;
        var words = Vertical.Normal(top);
        return Acoustic(words) ? n with { Surface = "Acoustic" } : n with { Finish = Other(words) };
    }
    // SUSPENDED ACOUSTIC over CEILING AT 2743 AFF: the line right above, lettered alike, says what the ceiling is made of.
    static readonly Regex Starts = new("^(?:CEILING|CLG)S? ", RegexOptions.CultureInvariant);
    public static HeightNote Wrapped(HeightNote n, IReadOnlyList<TextPiece> lines)
    {
        if (n.Surface != "Ceiling" || n.Finish != null || !Starts.IsMatch(Vertical.Normal(n.Line)) || n.At is not Pt at || lines.FirstOrDefault(l => l.At == at) is not { W: > 0 } line) return n;
        var above = lines.Where(l => line.At.Y - l.At.Y is var up && up > .8 * line.Size && up <= 2 * line.Size && Math.Abs(l.Size - line.Size) <= .2 * line.Size && l.W > l.H
            && (Math.Abs(Left(l) - Left(line)) <= line.Size || Math.Abs(l.At.X - line.At.X) <= line.Size)).MaxBy(l => l.At.Y);
        if (above == null || !Construction(Vertical.Normal(above.Text))) return n;
        var of = Of(n, above.Text + " CEILING");
        return of == n ? n : of with { Line = above.Text.Trim() + " " + n.Line };
    }
    // SUSPENDED CEILING with no word for tile, in the note or in its legend: it can be drywall as well.
    static readonly Regex Hanging = Words("SUSP(?:ENDED)?"), TileWord = Words(@"(?:ACT|ATC|ACP|ACS|APC|AT)-?\d{0,2}[A-Z]?|T-? ?BAR|TBAR|LAY-IN|GRID|ACOUSTIC(?:AL)?|TILES?|MINERAL FIB(?:RE|ER)");
    public static bool OnlySuspended(HeightNote n)
    {
        if (n.Corrected != null && !Corrections.GivesValue(n)) return false;
        var words = Vertical.Normal($"{n.Tag} {n.Line} {n.Legend}");
        return Hanging.IsMatch(words) && !TileWord.IsMatch(words);
    }
    // VAULTED, CATHEDRAL and the like in front of a ceiling. Room is what else stands there (GREAT ROOM VAULTED), or null.
    static readonly Regex Slope = Words("VAULT(?:ED|S)?|CATHEDRAL|SLOPED?|SLOPING|SCISSOR");
    public static bool Sloped(string words, out string? room)
    {
        room = Rest(Slope.Replace(words, " "));
        if (room.Length == 0) room = null;
        return Slope.IsMatch(words);
    }
    // The same words behind the ceiling (CEILING VAULTED, ABOVE), or VAULTED alone, as house plans letter it over or under a room name.
    // SLOPED alone can be a floor, a roof or a counter.
    static readonly Regex Behind = new(@"^(?:(?:THE |THIS )?(?:CEILINGS?|CLGS?)(?: IS| TO BE)?,? (?:VAULTED|VAULTS|CATHEDRAL|SLOPED|SLOPES|SLOPING)\b(?!,? (?:ROOF|JOISTS?|TRUSS(?:ES)?|INSULATION|DETAIL))|\(?(?:VAULTED|CATHEDRAL)\)?$)", RegexOptions.CultureInvariant, Limit);
    public static bool SlopedAlone(string line) => line.Length <= 60 && Behind.IsMatch(line);

    // The high or low point of a sloped ceiling, in the words of a note about its height. What is returned says what the number is.
    static readonly (string Words, string Name)[] Points =
        [(@"RIDGE ?BEAM", "the height under the ridge beam"), (@"RIDGE(?: (?:LINE|BOARD))?", "the height at the ridge"), ("PEAK|APEX", "the height at the peak"),
         (@"HI(?:GH(?:EST)?)? ?(?:POINT|PT)|HP|H/P", "the height at the highest point"), (@"HI(?:GH(?:ER|EST)?)? ?(?:SIDE|END|PART)", "the height at the high side"), ("HIGHEST", "the highest height"),
         (@"LOW(?:EST)? ?(?:POINT|PT)|LP|L/P", "the height at the lowest point"), (@"LOW(?:ER|EST)? ?(?:SIDE|END|PART)", "the height at the low side"), ("LOWEST", "the lowest height"),
         ("EAVES?", "the height at the eave"), ("KNEE ?WALLS?", "the height at the knee wall")];
    // The point with the words around it: UNDER RIDGE BEAM, @ PEAK, (LOW END), HEIGHT TO HIGHEST POINT OF the ceiling named next.
    static readonly Regex Where = new(@"\(?\s?(?:(?<lead>@\s?|\b(?:MEASURED|TAKEN|AT|TO|UNDER|BELOW|FROM|OF|U/S|UNDERSIDE)\s)|\b(?:THE|ITS|THIS|HEIGHT|HT)\s)*\b(?<at>" + string.Join("|", Points.Select(p => p.Words)) + @")\b(?:\s(?:ABOVE|ONLY|OF(?: THE)?(?=\s(?:CEILING|CLG|VAULTED|SLOPED)\b)|OF (?:THE )?(?:VAULT|SLOPE|ROOF|ROOM)\b))?\s?\)?,?", RegexOptions.CultureInvariant, Limit);
    // HIGH SIDE and LOWEST can also be the parts of a ceiling with a step in it: only a ridge, a peak, an eave or a point means a slope.
    public static bool Stepped(string point) => point is "the height at the high side" or "the highest height" or "the height at the low side" or "the lowest height";
    static string PointName(Match m) => Points.First(p => Regex.IsMatch(m.Groups["at"].Value, "^(?:" + p.Words + ")$", RegexOptions.CultureInvariant)).Name;
    static readonly Regex NamesCeiling = Words("CEILINGS?|CLGS?|CH|C H");
    // A line about a ceiling height without the words for the point: the rest is read like any other note. Null when it names no point.
    public static string? WithoutPoint(string line, out string? point)
    {
        point = null;
        if (line.Length > 90 || !line.Any(char.IsDigit) || !NamesCeiling.IsMatch(line) || Where.Match(line) is not { Success: true } m) return null;
        point = PointName(m);
        return Vertical.Normal(line.Remove(m.Index, m.Length).Insert(m.Index, " ")).TrimStart('-', ',', ':', ' ').TrimEnd('-', ',', ' ');
    }
    // CEILING HEIGHT = 9'-7" over UNDER RIDGE BEAM: the next line of the same note says that this is only one point of a slope. RIDGE or
    // EAVE alone beside a height can be the name of another line on the drawing: those need a word that leads to them.
    public static HeightNote AtPoint(HeightNote n, IReadOnlyList<TextPiece> lines)
    {
        if (n.Surface is not ("Ceiling" or "Vault") || !n.HasValue || n.Point != null || n.At is not Pt at || lines.FirstOrDefault(l => l.At == at) is not { W: > 0 } line || line.H > line.W) return n;
        foreach (int way in new[] { 1, -1 })
            for (var from = line; from != null;)
            {
                var next = lines.Where(l => l != from && (l.At.Y - from.At.Y) * way is var off && off > .8 * from.Size && off <= 2 * from.Size && Math.Abs(l.Size - from.Size) <= .2 * from.Size && l.W > l.H
                    && (Math.Abs(Left(l) - Left(from)) <= from.Size || Math.Abs(l.At.X - from.At.X) <= from.Size || Math.Abs(l.At.X + l.W / 2 - from.At.X - from.W / 2) <= from.Size)).MinBy(l => Math.Abs(l.At.Y - from.At.Y));
                if (next == null) break;
                var words = Regex.Replace(Vertical.Normal(next.Text), " OF(?: THE)?(?: VAULTED| SLOPED)? (?:CEILING|CLG)$", "").TrimEnd('.');
                if (Where.Match(words) is { Success: true } m && m.Length == words.Length && (m.Groups["lead"].Success || !Regex.IsMatch(words, @"^\(?(?:RIDGE|EAVE|KNEE)")))
                {
                    var both = way > 0 ? $"{n.Line} {next.Text.Trim()}" : $"{next.Text.Trim()} {n.Line}";
                    return n with { Line = both, Point = PointName(m) };
                }
                // The label and its height can be two lines already joined: the words for the point come after both.
                from = n.Line.Contains(next.Text.Trim(), StringComparison.Ordinal) ? next : null;
            }
        return n;
    }
    // SLOPED over CEILING, also lettered up the page: one note on two lines.
    static readonly Regex SlopeWord = new("^(?:VAULTED|CATHEDRAL|SLOPED|SLOPING)$", RegexOptions.CultureInvariant), CeilingWord = new("^(?:CEILING|CLG)S?$", RegexOptions.CultureInvariant);
    static List<TextPiece> JoinSloped(List<TextPiece> pieces)
    {
        var slopes = pieces.Where(p => p.W > 0 && SlopeWord.IsMatch(Vertical.Normal(p.Text))).ToList();
        if (slopes.Count == 0) return pieces;
        var words = pieces.Where(p => p.W > 0 && CeilingWord.IsMatch(Vertical.Normal(p.Text))).ToList();
        var result = pieces.ToList();
        foreach (var s in slopes)
        {
            bool up = s.H > s.W;
            var word = words.Where(w => w.H > w.W == up && Math.Abs(w.Size - s.Size) <= .2 * s.Size && (up ? Math.Abs(w.At.X - s.At.X) : w.At.Y - s.At.Y) is var over && over > .8 * s.Size && over <= 2 * s.Size
                && (up ? Math.Abs(w.At.Y - s.At.Y) <= s.Size : Math.Abs(w.At.X - s.At.X) <= s.Size || Math.Abs(Left(w) - Left(s)) <= s.Size)).MinBy(w => w.At.Distance(s.At));
            if (word == null) continue;
            words.Remove(word); result.Remove(word);
            result[result.IndexOf(s)] = s with { Text = s.Text.Trim() + " " + word.Text.Trim() };
        }
        return result;
    }
    // A line that only names an acoustic ceiling: ACT CLG, SUSP. CLG, T-BAR, ACOUSTICAL CLG.
    // A line that breaks off (EXISTING ACT CEILING TO BE) says the rest on the next one.
    static readonly Regex TBar = Words("T-? ?BAR"), Overall = Words("CEILINGS?|CLGS?"), Broken = new(@"(?:\b(?:TO|BE|OF|OR|AND|ON|WITH)|[/&,-])$", RegexOptions.CultureInvariant);
    public static bool AcousticAlone(string line) => line.Length <= 45 && !Broken.IsMatch(line) && !line.Any(char.IsDigit) && Tile.IsMatch(line) && (Overall.IsMatch(line) || TBar.IsMatch(line)) && !Bulkhead.IsMatch(line) && !Board.IsMatch(line) && !Refused.IsMatch(line) && !Hung(line) && Rest(line).Length == 0;

    // The places on a page that name an acoustic tile ceiling without a height: ACT CLG, T-BAR, ACT-1 in a finish schedule or on a plan. ACP and
    // the like are left out, because on an elevation they are metal panels, and so are the lines of an abbreviation list.
    static readonly Regex TileCode = new(@"^(?:(?:EX|EXG|EXIST|EXISTING|NEW) )?(?:(?:ACT|ATC)(?: ?-? ?\d{1,2}[A-Z]?)?|(?:SUSP(?:ENDED)? )?ACOUSTIC(?:AL)? (?:CEILING )?TILES?)$", RegexOptions.CultureInvariant, Limit);
    public static int Tiles(IReadOnlyList<TextPiece> lines) => lines.Count(l => l.Text.Length is >= 3 and <= 45 && Vertical.Normal(l.Text) is var t && (TileCode.IsMatch(t) || AcousticAlone(t) && TileWord.IsMatch(t)) && !Coded(l, lines));
    // The code or the meaning of an entry in a list of abbreviations: other short codes with their meanings stand over and under it.
    static bool Coded(TextPiece piece, IReadOnlyList<TextPiece> lines) => piece.W > 0 && (Listed(piece, lines) || lines.Where(t => t != piece && Text(t) && Math.Abs(t.At.Y - piece.At.Y) <= .5 * piece.Size && Left(t) > piece.At.X && Left(t) - piece.At.X <= 30 * piece.Size).MinBy(Left) is { } meaning && Listed(meaning, lines));

    // A ceiling height with no word on what the ceiling is made of (9'-0" CLG) is drywall as far as anyone can tell while the drawings name no
    // other ceiling. Where the same page names acoustic tile, or the other pages do so in three places or more, it can as well be the
    // height of a tile ceiling. One or two places in a whole set (the lobby in a set of houses) say nothing about the other pages.
    public const string TileElsewhere = "the note does not say drywall, and the drawings also have acoustic ceilings";
    const int Often = 3;
    public static List<HeightNote> Unsaid(List<HeightNote> notes, IReadOnlyDictionary<int, int> tiles)
    {
        // A tag and its height are one place, so the two ways of finding tile on a page are not added up.
        var places = notes.Where(n => n.Surface == "Acoustic" && !OnlySuspended(n)).GroupBy(n => n.Page).ToDictionary(g => g.Key, g => g.Count());
        foreach (var (page, count) in tiles) places[page] = Math.Max(count, places.GetValueOrDefault(page));
        int all = places.Values.Sum();
        if (all == 0) return notes;
        return notes.Select(n => n.Surface == "Ceiling" && n.HasValue && n.Finish == null && !n.Datum && n.Legend == null && n.Unit?.Contains(Vertical.NoLegend, StringComparison.Ordinal) != true && !Board.IsMatch(Vertical.Normal(n.Line))
            && (places.GetValueOrDefault(n.Page) > 0 || all >= Often) ? n with { Finish = TileElsewhere } : n).ToList();
    }

    // A one-line note that names a ceiling, a bulkhead or a finish and gives one height, with nothing else on it that could change what
    // the height is. A finish of drywall alone (GB - P @ 3000) is a ceiling only on a ceiling plan: elsewhere it is as often a wall's board.
    public static HeightNote? Read(int page, string line, string sheet, string raw, bool plan = false)
    {
        if (line.Length > 90 || !line.Any(char.IsDigit) || !Named.IsMatch(line) && !Tile.IsMatch(line) && !(plan && Board.IsMatch(line))) return null;
        var s = Ignored.Replace(line, " ");
        if (Refused.IsMatch(s) || Hung(s)) return null;
        var values = Value.Matches(s);
        if (values.Count != 1 || Feet(values[0], out var unit) is not decimal feet) return null;
        string before = s[..values[0].Index], after = s[(values[0].Index + values[0].Length)..], rest = before + " " + after;
        if (OrMore.IsMatch(after)) return null;
        bool named = Named.IsMatch(rest), inches = values[0].Groups["inch"].Success, elevation = Elevation.IsMatch(before);
        // A finish alone (ACT, GB - P) needs a sign that the number is its height; so do inches, which are mostly sizes.
        if ((!named || inches) && !Lead.IsMatch(Tolerance.Replace(before, " "))) return null;
        // Nothing may be left over but a room name in front of the named ceiling.
        string? room = null;
        var name = Named.Match(before);
        if (Rest(after).Length > 0 || Rest(name.Success ? before[(name.Index + name.Length)..] : before).Length > 0) return null;
        if (name.Success && !before[..name.Index].EndsWith('-') && Rest(before[..name.Index]) is { Length: > 0 } r)
        {
            // CROWN MOULDING AT CEILING: something else is measured, as in Vertical.Parse.
            if (r.Length > 30 || !RoomName.IsMatch(r) || Limits(before[..name.Index].Trim(), "", false)) return null;
            room = r;
        }
        string kind = Bulkhead.IsMatch(rest) ? "Bulkhead" : Tile.IsMatch(rest) && !Board.IsMatch(rest) ? "Acoustic" : "Ceiling";
        // Above 60 ft it is an elevation from the project datum, given for an underside or a level. It never becomes a height.
        bool datum = feet > 60;
        if (datum ? !Underside.IsMatch(rest) || feet > 10000 : feet < (kind == "Bulkhead" ? 5 : 6.5m) || feet > (named ? 40 : 20)) return null;
        if (!datum && elevation && !inches) return null;
        return new(page, datum && kind == "Ceiling" ? "Ceiling datum" : kind, feet, raw, sheet)
        {
            Room = room, Unit = unit, Datum = datum, General = Everywhere.IsMatch(rest), Approximate = Tolerance.IsMatch(rest) || Rough.IsMatch(rest), Finish = !datum && kind == "Ceiling" ? Other(rest) : null
        };
    }
    // GWB 9'-0", 2750 MM GWB: by its words alone a number with a board (Vertical calls it a Board note), which on a wall section or in a
    // wall type list is about the board on a wall. On a sheet titled as a ceiling plan it is the height of the drywall ceiling, like
    // GWB over 2750 there. A thickness, a size and a note with other words on it stay what they are.
    public static HeightNote CeilingBoard(HeightNote n)
    {
        if (n.Surface != "Board note" || n.Tag != null || n.Datum || Vertical.IsElevation(n) || n.Feet is < 6.5m or > 20) return n;
        var words = Ignored.Replace(Vertical.Normal(n.Line), " ");
        if (Refused.IsMatch(words) || Hung(words)) return n;
        var rest = Rest(Value.Replace(words, " "));
        return rest.Length == 0 ? n with { Surface = "Ceiling", Room = null } : rest.Length <= 30 && RoomName.IsMatch(rest) && n.Room != null ? n with { Surface = "Ceiling", Room = rest } : n;
    }
    // Lights, signs and doors have heights of their own; the tiles of an acoustic ceiling are the ceiling.
    static bool Hung(string s) => CeilingTags.Hung(Tile.Replace(s, " "));

    // A line that names a ceiling or a bulkhead and gives no height: the height can stand on the next line (U/S SOFFIT over 103 050).
    static bool Label(string line)
    {
        // Naming both (BULKHEAD CEILING) it does not say which of the two is measured.
        if (line.Length is < 6 or > 45 || line.Any(char.IsDigit) || Named.Matches(line) is not { Count: 1 } names || Refused.IsMatch(line) || Hung(line)) return false;
        var name = names[0];
        return Rest(line[(name.Index + name.Length)..]).Length == 0 && (Rest(line[..name.Index]) is not { Length: > 0 } r || r.Length <= 30 && RoomName.IsMatch(r));
    }
    // The height itself, alone on its line: @3200, AT 2743mm AFF, E = 106", ELEV. 102 158.
    static bool HeightAlone(string line) => line.Length <= 24 && line.Any(char.IsDigit) && Value.Matches(line) is { Count: 1 } v && Rest(Tolerance.Replace(line[..v[0].Index], " ")).Length == 0 && Rest(Tolerance.Replace(line[(v[0].Index + v[0].Length)..], " ")).Length == 0
        && !Tile.IsMatch(line) && !Board.IsMatch(line) && !Named.IsMatch(line);
    static readonly Regex To = Words("TO");
    // The value stands directly under the label, or right after it on the same row. Turned on their side, both stand along one
    // vertical dimension line, and the label says what it runs to (4370 beside CLEAR TO CEILING).
    static bool Follows(TextPiece label, TextPiece value)
    {
        double size = Math.Max(label.Size, value.Size), down = value.At.Y - label.At.Y;
        if (label.H > label.W && value.H > value.W) return To.IsMatch(Vertical.Normal(label.Text)) && label.W > 0 && value.W > 0 && Math.Abs(down) <= 1.5 * size && Math.Abs(value.At.X - label.At.X) is var apart && apart > .5 * size && apart <= 3.4 * size;
        if (label.W <= 0 || value.W <= 0 || label.W < label.H || value.W < value.H || Math.Abs(label.Size - value.Size) > .35 * size) return false;
        if (Math.Abs(down) <= .5 * size) return Left(value) - label.At.X - label.W / 2 is var gap && gap >= -.5 * size && gap <= 4 * size;
        return down > 0 && down <= 2.6 * size && (Math.Abs(value.At.X - label.At.X) <= 1.5 * size || Math.Abs(Left(value) - Left(label)) <= 1.5 * size || Math.Abs(value.At.X + value.W / 2 - label.At.X - label.W / 2) <= size);
    }
    // Joins such a label with its height, when each has only the other to go with.
    public static List<TextPiece> Join(List<TextPiece> pieces)
    {
        pieces = JoinSloped(pieces);
        var labels = Enumerable.Range(0, pieces.Count).Where(i => Label(Vertical.Normal(pieces[i].Text))).ToList();
        if (labels.Count == 0) return pieces;
        var values = Enumerable.Range(0, pieces.Count).Where(i => HeightAlone(Vertical.Normal(pieces[i].Text))).ToList();
        var words = Vertical.HeightWords(pieces);
        var pairs = labels.SelectMany(l => values.Where(v => Follows(pieces[l], pieces[v]) && !Vertical.Contested(pieces[l], pieces[v], words, pieces)).Select(v => (Label: l, Value: v))).ToList();
        var single = pairs.Where(p => pairs.Count(q => q.Label == p.Label) == 1 && pairs.Count(q => q.Value == p.Value) == 1).ToDictionary(p => p.Label, p => p.Value);
        if (single.Count == 0) return pieces;
        var taken = single.Values.ToHashSet();
        return pieces.Select((p, i) => single.TryGetValue(i, out int v) ? p with { Text = p.Text.Trim() + " " + pieces[v].Text.Trim() } : p).Where((_, i) => !taken.Contains(i)).ToList();
    }

    // Heights a ceiling plan prints without a finish or a sign: right under the number of their room, the same way at three rooms or
    // more. Grid and fixture dimensions are not placed like that.
    static readonly Regex RoomNumber = new(@"^(?:[A-Z]{1,2}-?\d{2,4}|\d{2,3})[A-Z]?$", RegexOptions.CultureInvariant);
    public static HashSet<Pt> Placed(IReadOnlyList<TextPiece> lines, Func<TextPiece, bool> height)
    {
        var result = new HashSet<Pt>();
        var numbers = lines.Where(height).ToList();
        var rooms = lines.Where(t => t.W > 0 && RoomNumber.IsMatch(Vertical.Normal(t.Text))).ToList();
        var pairs = numbers.SelectMany(v => rooms.Where(r => v.At.Y - r.At.Y > .7 * v.H && v.At.Y - r.At.Y < 2.6 * v.H && (Math.Abs(r.At.X - v.At.X) <= 1.2 * v.H || Math.Abs(Left(r) - Left(v)) <= 1.2 * v.H)).Select(r => (Room: r, Height: v))).ToList();
        // One height over another is a column of a schedule.
        pairs.RemoveAll(p => numbers.Any(t => t != p.Height && Math.Abs(t.At.X - p.Height.At.X) <= 1.2 * p.Height.H && Math.Abs(t.At.Y - p.Height.At.Y) <= 4 * p.Height.H));
        foreach (var (room, v) in pairs)
            if (pairs.Where(p => Math.Abs(p.Height.At.Y - p.Room.At.Y - v.At.Y + room.At.Y) <= .3 * v.H && (Math.Abs(p.Height.At.X - p.Room.At.X - v.At.X + room.At.X) <= .3 * v.H || Math.Abs(Left(p.Height) - Left(p.Room) - Left(v) + Left(room)) <= .3 * v.H))
                .Select(p => Vertical.Normal(p.Room.Text)).Distinct().Count() >= 3) result.Add(v.At);
        return result;
    }

    static readonly Regex Clear = new(@"\bCLEAR$", RegexOptions.CultureInvariant), Clearance = Words("HEADROOM|STAIRS?|WIDTH|OPENINGS?|DOORS?|PASSAGE|AISLE|LANDING|NOSINGS?");
    static readonly Regex Heading = Words(@"LEGENDS?|SYMBOLS?|ABBREVIATIONS?"), Elsewhere = Words("SEE|REFER|PER|SHOWN");
    static double Left(TextPiece t) => t.At.X - t.W / 2;
    static bool Text(TextPiece t) => t.W > t.H && Regex.IsMatch(t.Text, @"[A-Za-z]{3}");
    // True when the note only explains a sign or an abbreviation. A legend draws its samples between its heading and a
    // column of descriptions; an abbreviation list has a short code beside each meaning, row under row.
    public static bool Explained(HeightNote note, TextPiece piece, IReadOnlyList<TextPiece> lines)
    {
        if (piece.W <= 0) return false;
        if (note.Surface is "Open to above" or "Open to below" || note.Surface == "Acoustic" && !note.HasValue && Listed(piece, lines)) return Listed(piece, lines);
        // 6'-8" CLEAR with HEADROOM LINE under it is the clearance over a stair.
        if (note.Surface == "Ceiling" && Clear.IsMatch(Vertical.Normal(piece.Text)) && lines.Any(l => l != piece && Clearance.IsMatch(Vertical.Normal(l.Text)) && Math.Abs(l.At.Y - piece.At.Y) <= 2.6 * piece.Size && Math.Abs(l.At.X - piece.At.X) <= (l.W + piece.W) / 2)) return true;
        if (note.Surface is not ("Ceiling" or "Acoustic" or "Bulkhead" or "Board note" or "Finish tag" or "Other finish")) return false;
        double h = piece.Size;
        foreach (var heading in lines.Where(l => l.Text.Length <= 45 && l.W > l.H && l.At.Y < piece.At.Y && Left(l) <= piece.At.X + h && l.At.X + l.W / 2 + 12 * h >= piece.At.X && Heading.IsMatch(Vertical.Normal(l.Text)) && !Elsewhere.IsMatch(Vertical.Normal(l.Text))))
            // The descriptions start right of the sample at one left edge, one of them on its row, from the heading down without a wide gap.
            foreach (var beside in lines.Where(t => Text(t) && Left(t) > piece.At.X + piece.W / 2 - .5 * h && Left(t) - piece.At.X <= 14 * h && Math.Abs(t.At.Y - piece.At.Y) <= 2.6 * h))
            {
                var column = lines.Where(t => Text(t) && Math.Abs(Left(t) - Left(beside)) <= .8 * h && t.At.Y > heading.At.Y).Select(t => t.At.Y).Order().ToList();
                double from = heading.At.Y;
                int rows = 0;
                foreach (double y in column)
                {
                    if (y - from > 16 * h) break;
                    from = y; rows++;
                    if (rows >= 4 && from >= beside.At.Y) return true;
                }
            }
        return false;
    }
    static readonly Regex Short = new(@"^[A-Z][A-Z0-9/&#.]{0,6}$", RegexOptions.CultureInvariant);
    static bool Listed(TextPiece piece, IReadOnlyList<TextPiece> lines)
    {
        double s = piece.Size;
        TextPiece? Code(TextPiece t) => lines.Where(c => c != t && Math.Abs(c.At.Y - t.At.Y) <= .5 * s && c.At.X + c.W / 2 <= Left(t) && Left(t) - c.At.X <= 30 * s && Short.IsMatch(Vertical.Normal(c.Text))).MaxBy(c => c.At.X);
        return Code(piece) is { } code && lines.Count(t => t != piece && Text(t) && Math.Abs(Left(t) - Left(piece)) <= .5 * s && Math.Abs(t.At.Y - piece.At.Y) <= 6 * s && Code(t) is { } c && Math.Abs(Left(c) - Left(code)) <= .5 * s) >= 2;
    }

    // The set's own list of ceiling types, code by code: a code with its description beside it or right under it, in rows that share
    // their edges, under a heading that names ceilings or on a ceiling plan. A code means nothing outside such a list: C1 is as often a
    // column or a window. Every entry is returned; Meanings leaves out a code that the set gives two materials.
    static readonly Regex Type = new(@"^(?:[A-Z]{1,5}(?: ?- ?[A-Z]{1,2})?|[A-Z]{1,5} ?-? ?\d{1,2}[A-Z]?|[A-Z]{2,5}#)$", RegexOptions.CultureInvariant);
    static readonly Regex TypeList = Words("TYPES?|LEGENDS?|ABBREVIATIONS?|FINISH(?:ES)?|SCHEDULE|KEY|TAGS?|ASSEMBL(?:Y|IES)"), Overhead = Words("CEILINGS?|CLGS?|RCP|SOFFITS?"), NotOverhead = Words("WALLS?|PARTITIONS?|COLUMNS?|DOORS?|WINDOWS?|GLAZ(?:ED|ING)|FOOTINGS?|ROOF(?:ING)?|FLOOR(?:ING)?|DIFFUSERS?|LIGHTS?|LIGHTING|FIXTURES?");
    static string Code(string text) => Vertical.Normal(text).TrimEnd(':', '-', '=', ' ').Replace(" ", "");
    public static string? TypeCode(string text) => Type.IsMatch(Vertical.Normal(text)) ? Code(text) : null;
    public static Dictionary<string, string> Meanings(IEnumerable<(string Code, string Text)> types) =>
        types.GroupBy(t => t.Code).Where(g => g.Select(t => Vertical.Material(t.Text)).Distinct().Count() == 1).ToDictionary(g => g.Key, g => g.First().Text);
    public static List<(string Code, string Text)> Types(IReadOnlyList<TextPiece> lines)
    {
        var result = new List<(string, string)>();
        var headings = lines.Where(l => l.Text.Length <= 60 && l.W > l.H && Vertical.Normal(l.Text) is var t && TypeList.IsMatch(t) && !Elsewhere.IsMatch(t)).ToList();
        if (headings.Count == 0) return result;
        bool plan = CeilingTags.Sheet(lines);
        var lists = headings.Where(l => plan || Overhead.IsMatch(Vertical.Normal(l.Text))).ToList();
        if (lists.Count == 0) return result;
        var rows = new List<(TextPiece Code, TextPiece Meaning, bool Under)>();
        var texts = lines.Where(Text).ToList();
        foreach (var c in lines.Where(l => l.W > 0 && l.H > 0 && l.W >= .8 * l.H && l.Text.Trim().TrimEnd(':', '-', '=').TrimEnd() is { Length: >= 1 and <= 8 } t && Type.IsMatch(Vertical.Normal(t))))
        {
            double s = c.Size;
            // Asked last: a sheet can carry thousands of lines and codes, and comparing places is much quicker than reading words.
            bool Describes(TextPiece t) => t != c && Vertical.Normal(t.Text) is { Length: >= 5 } d && !Type.IsMatch(d) && Regex.IsMatch(d, "[A-Z]{4}");
            var beside = texts.Where(t => Math.Abs(t.At.Y - c.At.Y) <= .7 * s && Left(t) >= c.At.X + c.W / 2 - .5 * s && Left(t) - c.At.X - c.W / 2 <= 30 * s && Describes(t)).MinBy(Left);
            if (beside != null) { rows.Add((c, beside, false)); continue; }
            var under = texts.Where(t => t.At.Y > c.At.Y && t.At.Y - c.At.Y <= 2.2 * s && Math.Abs(Left(t) - Left(c)) <= .8 * s && Describes(t)).MinBy(t => t.At.Y);
            if (under != null) rows.Add((c, under, true));
        }
        foreach (var row in rows)
        {
            double s = row.Code.Size;
            // A row of a list, not a tag on the plan with some text to its right: another code has its meaning at the same edge.
            if (!rows.Any(o => o.Code != row.Code && o.Under == row.Under && Math.Abs(Left(o.Meaning) - Left(row.Meaning)) <= .8 * s && Math.Abs(o.Code.At.Y - row.Code.At.Y) is var far && far > .5 * s && far <= 20 * s
                && (Math.Abs(Left(o.Code) - Left(row.Code)) <= 1.5 * s || Math.Abs(o.Code.At.X - row.Code.At.X) <= 1.5 * s))) continue;
            if (!lists.Any(h => h.At.Y < row.Code.At.Y && row.Code.At.Y - h.At.Y <= 90 * s && Left(h) <= row.Code.At.X + 6 * s && h.At.X + h.W / 2 >= Left(row.Code) - 6 * s)) continue;
            var text = Vertical.Normal(row.Meaning.Text).TrimStart('-', ':', '=', ' ');
            if (NotOverhead.IsMatch(text) && !Overhead.IsMatch(text)) continue;
            result.Add((Code(row.Code.Text), text));
        }
        return result;
    }

    // A room schedule with a height column for ceilings: a heading row with the room's number or name, the ceiling (or, in a table titled
    // for ceilings, its material) and HEIGHT. A door or window schedule has HEIGHT too, so its other headings rule it out.
    static readonly Regex HeightHead = new(@"^(?:(?:CEILING|CLG) )?(?:HEIGHT|HT|HGT)(?: ?\(?(?<unit>MM|M|FT)\)?)?$", RegexOptions.CultureInvariant);
    static readonly Regex RoomHead = new(@"^(?:(?:ROOM|RM|SPACE)(?: (?:NO|NUMBER|NAME|#))?|NO|NUMBER|NAME)$", RegexOptions.CultureInvariant), CeilingHead = new(@"^(?:CEILINGS?|CLG)(?: (?:FINISH|TYPE|MATERIAL))?$|^MATERIAL$", RegexOptions.CultureInvariant);
    static readonly Regex CeilingTitle = new(@"^(?:CEILINGS?|CLGS?)(?: (?:FINISH(?:ES)?))?$", RegexOptions.CultureInvariant), MaterialHead = new(@"^(?:MAT|MATL|MAT'L|MATERIALS?|FIN|FINISH|TYPE)$", RegexOptions.CultureInvariant);
    static readonly Regex OtherTable = Words("DOORS?|WIDTH|THICKNESS|THK|LEAFS?|LEAVES|FRAME|SILL|JAMB|HEAD|GLASS|GLAZING|LOUVRE|LOUVER|HARDWARE|HDWR|MARK|LAMP|MOUNTING|WATTS?|QTY|COUNT");
    // Behind the height the number of a remark can follow: 10'-0" 3.
    static readonly Regex Cell = new(@"^(?:EX(?:IST(?:ING)?)?\s)?(?:±|\+\s*/\s*-)?\s*(?:(?<mm>\d{4})(?:\s?(?<unit>MM))?|(?<ft>\d{1,2})'\s*-?\s*(?<in>\d{1,2})(?:\s+(?<n>\d{1,2})/(?<d>\d{1,2}))?\s?"")\s*(?:±|\+\s*/\s*-)?\s*(?:EX(?:IST(?:ING)?)?|AFF)?(?:(?<="")\s\d{1,2}(?:, ?\d{1,2})*)?$", RegexOptions.CultureInvariant);
    public static List<HeightNote> Schedule(int page, string sheet, IReadOnlyList<TextPiece> lines)
    {
        var result = new List<HeightNote>();
        foreach (var head in lines.Where(l => l.W > l.H && l.Text.Length <= 24 && HeightHead.IsMatch(Vertical.Normal(l.Text))))
        {
            double s = head.Size;
            // The headings of this table: leftwards from HEIGHT to the room's number or name, but not into another table with its own HEIGHT.
            var heads = lines.Where(l => l != head && l.W > l.H && Math.Abs(l.At.Y - head.At.Y) <= .6 * s && l.At.X < head.At.X).OrderByDescending(l => l.At.X)
                .TakeWhile(l => !HeightHead.IsMatch(Vertical.Normal(l.Text))).Reverse().SkipWhile(l => !RoomHead.IsMatch(Vertical.Normal(l.Text))).Append(head).ToList();
            var ids = heads.Where(h => RoomHead.IsMatch(Vertical.Normal(h.Text))).ToList();
            var ceiling = heads.LastOrDefault(h => CeilingHead.IsMatch(Vertical.Normal(h.Text)));
            // Two rows of headings: CEILING over MAT. and HEIGHT. Each column belongs to the nearest heading over it. A column titled CEILING
            // HEIGHT, on one line or on two, needs no column for the material: then nothing says what the ceiling is made of.
            string? Over(TextPiece h) => lines.Where(l => l.W > l.H && h.At.Y - l.At.Y is var up && up > .8 * s && up <= 3 * s && Math.Abs(l.At.X - h.At.X) <= 20 * s).MinBy(l => Math.Abs(l.At.X - h.At.X))?.Text;
            bool named = Vertical.Normal(head.Text).StartsWith('C') || ceiling == null && Over(head) is { } title && CeilingTitle.IsMatch(Vertical.Normal(title));
            if (ceiling == null && named) ceiling = heads.LastOrDefault(h => h != head && MaterialHead.IsMatch(Vertical.Normal(h.Text)) && Over(h) is { } over && CeilingTitle.IsMatch(Vertical.Normal(over)));
            if (ids.Count == 0 || ceiling == null && !named || lines.Any(l => Math.Abs(l.At.Y - head.At.Y) <= 1.2 * s && l.At.X > Left(heads[0]) && l.At.X < head.At.X + 60 * s && OtherTable.IsMatch(Vertical.Normal(l.Text)))) continue;
            // MATERIAL alone says ceiling only in a table titled for ceilings (RCP - OFFICE).
            if (ceiling != null && !named && Vertical.Normal(ceiling.Text) == "MATERIAL" && !lines.Any(l => l.Text.Length <= 60 && l.W > l.H && head.At.Y - l.At.Y > 0 && head.At.Y - l.At.Y <= 12 * s && l.At.X > Left(heads[0]) && l.At.X < head.At.X + head.W && Overhead.IsMatch(Vertical.Normal(l.Text)))) continue;
            var rows = new List<HeightNote>();
            bool metric = HeightHead.Match(Vertical.Normal(head.Text)).Groups["unit"].Value == "MM";
            // The table goes on as long as its rows do, also where rows give no ceiling height.
            double end = head.At.Y;
            foreach (double y in lines.Where(l => l.W > l.H && l.At.Y > head.At.Y && ids.Append(head).Any(h => Math.Abs(l.At.X - h.At.X) <= (h.W + l.W) / 2 + 2 * s)).Select(l => l.At.Y).Order())
                if (y - end <= 12 * s) end = y;
                else break;
            foreach (var cell in lines.Where(l => l.W > 0 && l.At.Y > head.At.Y && l.At.Y <= end && Math.Abs(l.At.X - head.At.X) <= (head.W + l.W) / 2 + 2 * s).OrderBy(l => l.At.Y))
            {
                if (Cell.Match(Vertical.Normal(cell.Text)) is not { Success: true } m || Feet(m, out _) is not decimal feet || feet is < 6.5m or > 40) continue;
                var row = lines.Where(l => l != cell && l.W > l.H && Math.Abs(l.At.Y - cell.At.Y) <= .6 * s && Left(l) >= Left(heads[0]) - 4 * s && l.At.X < Left(cell)).ToList();
                // A cell starts under its heading, or left of a heading centred over the column. Columns without a heading of their own
                // (WALLS over NORTH, EAST, SOUTH) leave several candidates: the one that lines up best is taken.
                string? Under(TextPiece heading) => row.Where(l => heads.First(h => h == head || h.At.X + h.W / 2 >= Left(l) + .5 * s) == heading)
                    .MinBy(l => Math.Min(Math.Abs(l.At.X - heading.At.X), Math.Abs(Left(l) - Left(heading))))?.Text.Trim();
                var names = ids.Select(Under).OfType<string>().ToList();
                string material = ceiling == null ? "" : Under(ceiling) ?? "";
                if (ceiling != null && !material.Any(char.IsLetter) || names.Count == 0) continue;
                var text = Vertical.Normal(material);
                string? surface = CeilingTags.Finish(text, out var other);
                // PT GWB, GWB / PAINT: drywall with other words beside it. Both kinds in one cell say nothing about which part is how high.
                if (surface == null) surface = Board.IsMatch(text) && !Tile.IsMatch(text) ? "Ceiling" : Tile.IsMatch(text) && !Board.IsMatch(text) ? "Acoustic" : null;
                string? code = surface == null || Regex.IsMatch(text, @"^C ?-? ?\d") ? TypeCode(text) : null;
                rows.Add(new(page, surface ?? "Ceiling", feet, $"{string.Join(" ", names)}: {(material.Length == 0 ? "" : material + " ")}{cell.Text.Trim()}", sheet)
                {
                    At = cell.At, Mark = RoomLinks.Mark(names, cell), Unit = m.Groups["mm"].Success && !m.Groups["unit"].Success && !metric ? Vertical.MillimetresInferred : null, Room = names.Where(n => n.Count(char.IsLetter) >= 3).Select(Vertical.Normal).LastOrDefault(),
                    Tag = code, Finish = surface == null ? NotKnown : other, Approximate = Tolerance.IsMatch(cell.Text)
                });
            }
            // One line under a heading is no table yet.
            if (rows.Count < 2) continue;
            // Several rooms with one name and different ceilings: only the number tells them apart (RoomLinks).
            result.AddRange(rows.Select(r => r.Room != null && r.Mark?.Number != null && rows.Any(o => o.Room == r.Room && o.Mark?.Number != r.Mark.Number && (o.Feet != r.Feet || o.Surface != r.Surface || o.Finish != r.Finish)) ? r with { Room = null } : r));
        }
        return result;
    }
}
