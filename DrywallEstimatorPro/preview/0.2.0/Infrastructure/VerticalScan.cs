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
                        lines.Add(new(s,new((minX+maxX)/2,(minY+maxY)/2),sizes[sizes.Count/2]){W=maxX-minX,H=maxY-minY});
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

    // Reads every page. Pages without embedded text are passed to ocr, when given, which returns
    // positioned text in page units (an empty list when nothing was recognized). OCR runs on the
    // caller's context because the Windows recognizer is driven from the desktop app.
    // Every reading of the last Heights pass with its class (section 9).
    public List<Readings.Classified> Classified { get; private set; } = [];
    // Page quality from the last Heights pass, by page.
    public Dictionary<int,PageQuality.Result> Quality { get; } = [];
    public async Task<(List<HeightNote> Notes,List<int> Skipped,Dictionary<int,string> Levels,List<int> Ocr)> Heights(IProgress<int>? progress,CancellationToken token,
        Func<int,CancellationToken,Task<List<TextPiece>>>? ocr=null)
    {
        var scan=new HeightCollector();
        List<int> skipped=await Task.Run(() =>
        {
            List<int> none=[];
            for(int p=1;p<=Count;p++)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var (lines,text)=Pieces(p);
                    // Page quality: little or no text is checked against the page's linework; a
                    // corrupted text layer is kept as read and the page is passed to OCR as well.
                    int chars=text.Count(c=>!char.IsWhiteSpace(c));
                    var quality=PageQuality.Classify(text,chars<40?Strokes(p).Strokes.Count:0,chars<1500?ImageCoverage(p):0);
                    Quality[p]=quality;
                    if(string.IsNullOrWhiteSpace(text)) none.Add(p);
                    else
                    {
                        if(quality.NeedsOcr) none.Add(p);
                        scan.Add(p,lines,text,null);
                        if(DimensionPage(text)) scan.AddDimensions(p,DimensionNotes(p,lines,text));
                    }
                }
                catch(ArgumentException){none.Add(p);}
                progress?.Report(p);
            }
            return none;
        },token);
        List<int> read=[];
        if(ocr!=null)
            foreach(int p in skipped.ToList())
            {
                token.ThrowIfCancellationRequested();
                var pieces=await ocr(p,token);
                if(pieces.Count==0) continue;
                scan.Add(p,pieces,string.Join("\n",pieces.Select(x=>x.Text)),OcrText.Method);
                skipped.Remove(p);read.Add(p);
            }
        var (notes,levels)=await Task.Run(scan.Finish,token);
        Classified=scan.Classified;
        return (notes,skipped,levels,read);
    }

    // Dimension lines are read only on pages that name both a floor and a ceiling or plate datum:
    // that is where a vertical dimension can be labelled at both ends, and it keeps the stroke
    // pass off the many plan and detail pages where it could not produce a height.
    public static bool DimensionPage(string text)
    {
        var kinds=text.Split(['\r','\n']).Select(x=>Dimensions.EndKind(x)).Where(k=>k!=null).ToList();
        int floors=kinds.Count(k=>k=="Floor");
        return floors>=1 && kinds.Any(k=>k is "Ceiling" or "Plate") || floors>=2;
    }
    public List<HeightNote> DimensionNotes(int p,List<TextPiece> lines,string text)
    {
        var (strokes,_)=Strokes(p);
        var (found,_)=Dimensions.Find(p,strokes,lines.Select(l=>new PlacedText(l.Text,l.At,l.Size,l.W,l.H)).ToList());
        var level=PageLevel(p,text);
        return Dimensions.Notes(p,Vertical.SheetType(text),found).Select(n=>level!=null?n with {Level=level}:n).ToList();
    }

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
        var sheet=Vertical.SheetType(text);
        // On a plan titled for one storey, that storey's name is the title or a unit label;
        // a dimension joined to it (a 6'-8" door) is not a level marker.
        var read=Vertical.Read(page,lines,sheet).Where(n=>!(level!=null && n.Surface=="Level" && n.Level!=null
            && Vertical.Normal(n.Level)==Vertical.Normal(level) && !n.Line.Contains('.') && n.Unit==null)).ToList();
        read.AddRange(Datums.Between(page,read,Vertical.JoinFractions(lines),sheet));
        return read.Select(n=>n.Level==null && level!=null?n with {Level=level}:n)
            .DistinctBy(n=>(n.Surface,n.Feet,n.Rise,Vertical.Normal(n.Line),Math.Round(n.At?.X??0),Math.Round(n.At?.Y??0))).ToList();
    }
}

// Collects height evidence page by page, then settles units and tag meanings across the whole set.
public sealed class HeightCollector
{
    readonly List<HeightNote> notes=[];
    readonly Dictionary<int,string> levels=[];
    readonly Dictionary<int,Dictionary<string,string>> legends=[];
    readonly Dictionary<int,(List<TextPiece>,string)> bare=[];
    readonly HashSet<int> site=[];
    // Every reading with its class (section 9), from the last Finish.
    public List<Readings.Classified> Classified { get; private set; } = [];
    // For measuring the filter: when set, unrelated and rejected readings are returned as well.
    public static bool KeepAll { get; set; }
    int metric,imperial;

    public void Add(int p,List<TextPiece> lines,string text,string? method)
    {
        var found=Blueprint.PageHeights(p,lines,text);
        notes.AddRange(method==null?found:found.Select(n=>n with {Method=method}));
        var (m,i)=Vertical.UnitEvidence(text);metric+=m;imperial+=i;
        if(Vertical.Legend(lines) is {Count:>0} legend) legends[p]=legend;
        var numbers=lines.Where(x=>x.Text.Length<=12 && System.Text.RegularExpressions.Regex.IsMatch(x.Text.Trim(),@"^[\d .']+$")).ToList();
        // Site plans carry ground grades, not floor spots. Sheets with their own level
        // markers are left out in Datums.Spots.
        if(numbers.Count>0 && !System.Text.RegularExpressions.Regex.IsMatch(text,@"SITE PLAN",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            bare[p]=(numbers,Vertical.SheetType(text));
        if(Blueprint.PageLevel(p,text) is string level) levels[p]=level;
        if(Readings.SitePage(lines)) site.Add(p);
        Rules.Require(notes.Count<=20000,"Too many annotations. Split this PDF by building.");
    }

    // Heights read from dimension lines. A value already read from the same text at the same place is not added twice.
    public void AddDimensions(int p,IEnumerable<HeightNote> found)
    {
        foreach(var n in found)
            if(!notes.Any(x=>x.Page==p && x.Feet==n.Feet && x.At is Pt a && n.At is Pt b && a.Distance(b)<3)) notes.Add(n);
    }

    public (List<HeightNote> Notes,Dictionary<int,string> Levels) Finish()
    {
        var all=new List<HeightNote>(notes);
        var spots=Datums.Spots(all,bare).ToList();
        // A spot elevation inherits OCR from its page.
        var scanned=notes.Where(n=>n.Method!=null).Select(n=>n.Page).ToHashSet();
        all.AddRange(spots.Select(n=>scanned.Contains(n.Page)?n with {Method=OcrText.Method}:n));
        // Numbers printed without a unit are settled only when the whole set is clearly metric or imperial.
        var system=Vertical.System((metric,imperial));
        // Tag meanings come from this drawing set only: the page's own legend first, then a code
        // defined the same way everywhere in the set.
        var set=legends.Values.SelectMany(x=>x).GroupBy(x=>x.Key).Where(g=>g.Select(x=>x.Value).Distinct().Count()==1)
            .ToDictionary(g=>g.Key,g=>g.First().Value);
        all=all.Select(n=>Vertical.Meaning(Vertical.Settle(n,system),legends.GetValueOrDefault(n.Page),set)).ToList();
        // A fixed order (page, position, text) so results never depend on PDF storage order.
        all=all.OrderBy(n=>n.Page).ThenBy(n=>n.At?.Y??double.MaxValue).ThenBy(n=>n.At?.X??double.MaxValue)
            .ThenBy(n=>n.Line,StringComparer.Ordinal).ThenBy(n=>n.Surface,StringComparer.Ordinal).ThenBy(n=>n.Feet).ToList();
        Classified=Readings.Classify(all,site.Contains);
        return (KeepAll?all:Classified.Where(c=>Readings.Usable(c.Class)).Select(c=>c.Note).ToList(),new(levels));
    }
}
