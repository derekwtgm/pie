using System.Text;
namespace Drywall;

public sealed partial class Blueprint
{
    // Positioned text lines in page units (1,000 across). PDFium reports line
    // breaks as generated characters. Long gaps also split a line.
    public (List<TextPiece> Lines,string Text) Pieces(int number)
    {
        lock(Gate)
        {
            Rules.Require(doc!=0 && number>=1 && number<=Count,"Page outside drawing.");
            var page=FPDF_LoadPage(doc,number-1);
            Rules.Require(page!=0,$"Unable to open page {number}.");
            nint text=0;
            try
            {
                double ratio=(double)FPDF_GetPageHeightF(page)/FPDF_GetPageWidthF(page);
                Rules.Require(ratio is >= .01 and <= 100,"Invalid page dimensions.");
                int sx=100000,sy=(int)Math.Round(100000*ratio);
                text=FPDFText_LoadPage(page);
                var lines=new List<TextPiece>();
                var all=new StringBuilder();
                if(text==0) return (lines,"");
                int n=FPDFText_CountChars(text);
                Rules.Require(n is >= 0 and <= 2000000,$"Unsupported character count on page {number}.");
                var run=new StringBuilder();
                double minX=0,minY=0,maxX=0,maxY=0;
                var sizes=new List<double>();
                Pt last=default;
                void Flush()
                {
                    var s=run.ToString().Trim();
                    if(s.Length>0 && sizes.Count>0)
                    {
                        sizes.Sort();
                        lines.Add(new(s,new((minX+maxX)/2,(minY+maxY)/2),sizes[sizes.Count/2]));
                    }
                    run.Clear();sizes.Clear();
                }
                for(int i=0;i<n;i++)
                {
                    uint code=FPDFText_GetUnicode(text,i);
                    char c=code<=65535?(char)code:' ';
                    all.Append(c);
                    if(c is '\r' or '\n'){Flush();continue;}
                    if(FPDFText_GetCharBox(text,i,out var l,out var r,out var b,out var t)==0 || char.IsWhiteSpace(c))
                    {
                        if(run.Length>0) run.Append(' ');
                        continue;
                    }
                    FPDF_PageToDevice(page,0,0,sx,sy,0,l,b,out int x1,out int y1);
                    FPDF_PageToDevice(page,0,0,sx,sy,0,r,t,out int x2,out int y2);
                    double ax=Math.Min(x1,x2)/100d,bx=Math.Max(x1,x2)/100d,ay=Math.Min(y1,y2)/100d,by=Math.Max(y1,y2)/100d;
                    var centre=new Pt((ax+bx)/2,(ay+by)/2);
                    double size=Math.Max(bx-ax,by-ay);
                    if(run.Length>0 && sizes.Count>0)
                    {
                        double typical=Math.Max(size,sizes.Average());
                        if(centre.Distance(last)>3*typical) Flush();
                    }
                    if(sizes.Count==0){minX=ax;maxX=bx;minY=ay;maxY=by;}
                    else{minX=Math.Min(minX,ax);maxX=Math.Max(maxX,bx);minY=Math.Min(minY,ay);maxY=Math.Max(maxY,by);}
                    run.Append(c);
                    sizes.Add(size);
                    last=centre;
                }
                Flush();
                return (lines,all.ToString());
            }
            finally
            {
                if(text!=0) FPDFText_ClosePage(text);
                FPDF_ClosePage(page);
            }
        }
    }

    public Task<(List<HeightNote> Notes,List<int> Skipped,Dictionary<int,string> Levels)> Heights(IProgress<int>? progress,CancellationToken token)
        => Task.Run(() =>
        {
            List<HeightNote> notes=[];
            List<int> skipped=[];
            Dictionary<int,string> levels=[];
            for(int p=1;p<=Count;p++)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var (lines,text)=Pieces(p);
                    if(string.IsNullOrWhiteSpace(text)) skipped.Add(p);
                    else
                    {
                        notes.AddRange(PageHeights(p,lines,text));
                        if(PageLevel(p,text) is string level) levels[p]=level;
                    }
                }
                catch(ArgumentException){skipped.Add(p);}
                progress?.Report(p);
                Rules.Require(notes.Count<=20000,"Too many annotations. Split this PDF by building.");
            }
            // A fixed order (page, position, text) so results never depend on PDF storage order.
            notes=notes.OrderBy(n=>n.Page).ThenBy(n=>n.At?.Y??double.MaxValue).ThenBy(n=>n.At?.X??double.MaxValue)
                .ThenBy(n=>n.Line,StringComparer.Ordinal).ThenBy(n=>n.Surface,StringComparer.Ordinal).ThenBy(n=>n.Feet).ToList();
            return (notes,skipped,levels);
        },token);
    // The storey a page shows, taken only from plan titles such as "UPPER FLOOR PLAN".
    // Cross-references ("SEE", "BELOW", "ABOVE") and pages titled with several storeys give none.
    static readonly System.Text.RegularExpressions.Regex Storey=new(@"\b(?<s>BASEMENT|(?:GROUND|MAIN|FIRST|SECOND|THIRD|FOURTH|UPPER|LOWER) (?:FLOOR|LEVEL)|LEVEL [A-Z]?\d{1,3}[A-Z]?)\b.{0,30}?\bPLAN\b");
    public static string? PageLevel(int page,string text)
    {
        var found=text.Split(['\r','\n']).Select(Vertical.Normal)
            .Where(x=>x.Length<=80 && !System.Text.RegularExpressions.Regex.IsMatch(x,@"\b(?:SEE|BELOW|ABOVE|REFER)\b"))
            .SelectMany(x=>Storey.Matches(x).Select(m=>m.Groups["s"].Value)).Distinct().ToArray();
        return found.Length==1?found[0]:null;
    }

    // A page naming exactly one storey lends that storey to its notes.
    public static IEnumerable<HeightNote> PageHeights(int page,List<TextPiece> lines,string text)
    {
        string? level=PageLevel(page,text);
        // Overprinted duplicate text objects yield one note.
        return Vertical.Read(page,lines,Vertical.SheetType(text)).Select(n=>n.Level==null && level!=null?n with {Level=level}:n)
            .DistinctBy(n=>(n.Surface,n.Feet,n.Rise,Vertical.Normal(n.Line),Math.Round(n.At?.X??0),Math.Round(n.At?.Y??0))).ToList();
    }
}
