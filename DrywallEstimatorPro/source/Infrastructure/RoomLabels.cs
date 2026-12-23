using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Drywall;

public sealed partial class Blueprint
{
    [DllImport(Lib)] static extern uint FPDFText_GetUnicode(nint text, int index);
    [DllImport(Lib)] static extern int FPDFText_GetCharBox(nint text, int index, out double left,
        out double right, out double bottom, out double top);

    public string[] RoomLabels(int number, IReadOnlyList<Space> rooms, double ratio)
    {
        lock (Gate)
        {
            Rules.Require(doc != 0 && number > 0 && number <= Count, "Invalid page.");
            var page = FPDF_LoadPage(doc, number - 1);
            Rules.Require(page != 0, "Cannot read room labels.");
            nint text = 0;
            try
            {
                text = FPDFText_LoadPage(page);
                var names = rooms.Select(_ => new List<string>()).ToArray();
                int count = text == 0 ? 0 : Math.Min(250000, FPDFText_CountChars(text));
                var contents = new StringBuilder();
                for (int i = 0; i < count; i++)
                {
                    uint code = FPDFText_GetUnicode(text,i);
                    contents.Append(code <= 65535 ? (char)code : ' ');
                }
                var matches = Regex.Matches(contents.ToString(),
                    @"\b(?:BEDROOM|BATHROOM|BATH|KITCHEN|LIVING|DINING|GARAGE|LAUNDRY|OFFICE|CLOSET|HALL|FOYER|FAMILY|ENSUITE|PANTRY|WASH ?ROOM|POWDER(?: ROOM)?|PDWR|PWDR|REST ?ROOM|LAVATORY|SHOWER|TOILET|WC|W/C|W\.C)\b(?: *[0-9]{1,2}\b)?",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                foreach (Match match in matches)
                {
                    if (FPDFText_GetCharBox(text,match.Index+match.Length/2,out var left,out var right,out var bottom,out var top)==0) continue;
                    if (FPDF_PageToDevice(page,0,0,100000,(int)Math.Round(100000*ratio),0,
                        (left+right)/2,(bottom+top)/2,out var u,out var v)==0) continue;
                    for (int i=0;i<rooms.Count;i++)
                    {
                        if (rooms[i].Contains(new Pt(u/100.0,v/100.0))) names[i].Add(match.Value.ToUpperInvariant());
                    }
                }
                // Rooms before what is printed on the fixtures in them, and closets last.
                return names.Select(list=>string.Join(" / ",list.Distinct().OrderBy(x=>x=="CLOSET"?2:x is "SHOWER" or "TOILET" or "WC" or "W/C" or "W.C"?1:0).Take(3))).ToArray();
            }
            finally
            {
                if (text != 0) FPDFText_ClosePage(text);
                FPDF_ClosePage(page);
            }
        }
    }
}
