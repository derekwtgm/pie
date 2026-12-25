using System.Text;
namespace Drywall;

public sealed partial class Blueprint
{
    // Positioned text lines in page units (1,000 across). PDFium reports line
    // breaks as generated characters. Long gaps also split a line.
    // Extracted text is cached per page for the life of the open drawing (0.2.3.3 §20): a second scan,
    // search or review of the same page reads the cache instead of PDFium. Callers get their own list.
    readonly System.Collections.Concurrent.ConcurrentDictionary<int,(TextPiece[] Lines,string Text)> textCache=new();
    public int CachedPages => textCache.Count;
    public static bool UseCache { get; set; } = true;
    public (List<TextPiece> Lines,string Text) Pieces(int number)
    {
        if(UseCache && textCache.TryGetValue(number,out var hit)) return (new List<TextPiece>(hit.Lines),hit.Text);
        var read=ReadPieces(number);
        if(UseCache) textCache[number]=(read.Lines.ToArray(),read.Text);
        return read;
    }
    // Every letter counts with its distance from the middle of the text. A single step can mislead: a foot mark stands beside and above its figure.
    static Pt Way(List<Pt> places)
    {
        double x=0,y=0,middle=(places.Count-1)/2d;
        for(int i=0;i<places.Count;i++){x+=(i-middle)*places[i].X;y+=(i-middle)*places[i].Y;}
        return new(x,y);
    }

    (List<TextPiece> Lines,string Text) ReadPieces(int number)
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
                scannerText[number]=HiddenOverPictures(page);
                if(text==0) return (lines,"");
                int n=FPDFText_CountChars(text);
                Rules.Require(n is >= 0 and <= 2000000,$"Unsupported character count on page {number}.");
                var run=new StringBuilder();
                double minX=0,minY=0,maxX=0,maxY=0;
                var sizes=new List<double>();
                var places=new List<Pt>();
                Pt last=default;
                void Flush()
                {
                    var s=run.ToString().Trim();
                    if(s.Length>0 && sizes.Count>0)
                    {
                        sizes.Sort();
                        lines.Add(new(s,new((minX+maxX)/2,(minY+maxY)/2),sizes[sizes.Count/2]){W=maxX-minX,H=maxY-minY,Run=Way(places)});
                    }
                    run.Clear();sizes.Clear();places.Clear();
                }
                foreach(var (c,boxed,l,r,b,t) in Letters(page,text,n))
                {
                    all.Append(c);
                    if(c is '\r' or '\n'){Flush();continue;}
                    if(!boxed || char.IsWhiteSpace(c))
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
                    places.Add(centre);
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
    // Threads used to analyse pages; 1 reproduces the single-threaded order of work.
    public static int Workers { get; set; } = Environment.ProcessorCount;
    // Time spent in each stage of the last scans of this drawing, summed over pages and threads (diagnostics, §6).
    readonly System.Collections.Concurrent.ConcurrentDictionary<string,long> stages=new();
    void Stage(string name,long ticks)=>stages.AddOrUpdate(name,ticks,(_,v)=>v+ticks);
    public IReadOnlyDictionary<string,double> StageSeconds=>stages.OrderBy(x=>x.Key).ToDictionary(x=>x.Key,x=>(double)x.Value/System.Diagnostics.Stopwatch.Frequency);
    // Called as each page is started. The checks use it to make one page fail.
    public Action<int>? PageStarted { get; set; }
    // A page that cannot be read, or on which a text search runs out of time, is listed as skipped. The other pages go on.
    public static bool Unreadable(Exception e)=>e is ArgumentException or System.Text.RegularExpressions.RegexMatchTimeoutException;
    sealed record PageWork(PageQuality.Result? Quality,bool Skip,HeightCollector.PageRead? Page,List<HeightNote>? Dimensions);
    public async Task<(List<HeightNote> Notes,List<int> Skipped,Dictionary<int,string> Levels,List<int> Ocr)> Heights(IProgress<int>? progress,CancellationToken token,
        Func<int,CancellationToken,Task<List<TextPiece>>>? ocr=null)
    {
        var scan=new HeightCollector();
        // Pages are analysed on several threads (0.2.3.3 §20). PDFium itself is used by one thread at a
        // time (each extraction takes the drawing lock); parsing, page quality and dimension lines run in
        // parallel. Results are merged in page order, so the output is the same for any thread count.
        var work=new PageWork?[Count+1];
        int done=0;
        await Task.Run(() => Parallel.For(1,Count+1,new ParallelOptions{CancellationToken=token,MaxDegreeOfParallelism=Math.Max(1,Workers)},p=>
        {
            try
            {
                PageStarted?.Invoke(p);
                long t0=System.Diagnostics.Stopwatch.GetTimestamp();
                var (lines,text)=Pieces(p);
                long t1=System.Diagnostics.Stopwatch.GetTimestamp();
                // Page quality: little or no text is checked against the page's linework; a
                // corrupted text layer is kept as read and the page is passed to OCR as well.
                int chars=text.Count(c=>!char.IsWhiteSpace(c));
                var quality=PageQuality.Classify(text,chars<40?Strokes(p).Strokes.Count:0,chars<1500?ImageCoverage(p):0,scannerText.GetValueOrDefault(p));
                // Text a scanner's own recognition put on the page is text recognition like any other: Low, every digit to be checked.
                string? method=quality.Scanner?OcrText.Method:null;
                long t2=System.Diagnostics.Stopwatch.GetTimestamp();
                var page=string.IsNullOrWhiteSpace(text)?null:HeightCollector.Read(p,lines,text,method);
                long t3=System.Diagnostics.Stopwatch.GetTimestamp();
                var dims=page!=null && (DimensionPage(text) || page.Notes.Count(Datums.StoodOn)>=2)?DimensionNotes(p,lines,text,page.Notes):null;
                // Ceiling tags are read where the sheet is a reflected ceiling plan; its lines tell a tag from a dimension.
                if(page!=null && CeilingTags.Sheet(lines))
                {
                    // An arrow from GWB 2100 can lead to a lowered strip, whether the two are one text or two. One from a tile tag leads to its room.
                    if(page.Notes.Any(CeilingTags.Led)) page=page with {Notes=page.Notes.Select(n=>CeilingTags.Led(n)?CeilingTags.Arrow(n,lines,Strokes(p).Strokes):n).ToList()};
                    var tags=CeilingTags.Read(p,Vertical.SheetType(text),lines,page.Notes,()=>Strokes(p).Strokes,true).Select(n=>CeilingNotes.AtPoint(n,lines)).ToList();
                    if(PageLevel(p,text) is string level) tags=tags.Select(n=>n with {Level=level}).ToList();
                    if(tags.Count>0) (dims??=[]).AddRange(tags);
                }
                else if(page!=null && CeilingTags.UnderRooms(p,Vertical.SheetType(text),lines,page.Notes).ToList() is {Count:>0} under)
                    (dims??=[]).AddRange(PageLevel(p,text) is string storey?under.Select(n=>n with {Level=storey}):under);
                if(method!=null) dims=dims?.Select(n=>n with {Method=method}).ToList();
                long t4=System.Diagnostics.Stopwatch.GetTimestamp();
                Stage("1 text extraction",t1-t0);Stage("2 page quality",t2-t1);Stage("3 height notes",t3-t2);Stage("4 dimension lines",t4-t3);
                work[p]=new(quality,string.IsNullOrWhiteSpace(text) || quality.NeedsOcr,page,dims);
            }
            catch(Exception e) when(Unreadable(e)){work[p]=new(null,true,null,null);}
            progress?.Report(Interlocked.Increment(ref done));
        }),token);
        List<int> skipped=[];
        for(int p=1;p<=Count;p++)
        {
            var w=work[p]!;
            if(w.Quality is {} q) Quality[p]=q;
            if(w.Skip) skipped.Add(p);
            if(w.Page!=null) scan.Merge(w.Page);
            if(w.Dimensions!=null) scan.AddDimensions(p,w.Dimensions);
        }
        List<int> read=[];
        if(ocr!=null)
            foreach(int p in skipped.ToList())
            {
                token.ThrowIfCancellationRequested();
                long o0=System.Diagnostics.Stopwatch.GetTimestamp();
                var pieces=await ocr(p,token);
                Stage("5 OCR",System.Diagnostics.Stopwatch.GetTimestamp()-o0);
                if(pieces.Count==0) continue;
                scan.Add(p,pieces,string.Join("\n",pieces.Select(x=>x.Text)),OcrText.Method);
                skipped.Remove(p);read.Add(p);
            }
        long f0=System.Diagnostics.Stopwatch.GetTimestamp();
        var (notes,levels)=await Task.Run(scan.Finish,token);
        Stage("6 association and filtering",System.Diagnostics.Stopwatch.GetTimestamp()-f0);
        Classified=scan.Classified;
        return (notes,skipped,levels,read);
    }

    // Dimension lines are read only on pages that name both a floor and a ceiling, plate or underside datum:
    // that is where a vertical dimension can be labelled at both ends, and it keeps the stroke
    // pass off the many plan and detail pages where it could not produce a height.
    public static bool DimensionPage(string text)
    {
        var kinds=text.Split(['\r','\n']).Select(x=>Dimensions.EndKind(x)).Where(k=>k!=null).ToList();
        int floors=kinds.Count(k=>k=="Floor");
        return floors>=1 && kinds.Any(k=>k is "Ceiling" or "Plate" or "Structure") || floors>=2;
    }
    // A sheet titled as a section, in lettering larger than its ordinary text, and with no elevation on it.
    static bool SectionSheet(List<TextPiece> lines)
    {
        if(lines.Count==0) return false;
        var sizes=lines.Select(l=>l.Size).Order().ToArray();
        var titles=lines.Where(l=>l.Text.Length<=60 && l.Size>=1.2*sizes[sizes.Length/2]).Select(l=>Vertical.Normal(l.Text)).ToList();
        return titles.Any(t=>System.Text.RegularExpressions.Regex.IsMatch(t,@"\bSECTIONS?\b")) && !titles.Any(t=>System.Text.RegularExpressions.Regex.IsMatch(t,@"\bELEVATIONS?$"));
    }
    public List<HeightNote> DimensionNotes(int p,List<TextPiece> lines,string text,IReadOnlyList<HeightNote>? read=null)
    {
        var (strokes,_)=Strokes(p);
        var (found,_)=Dimensions.Find(p,strokes,lines.Select(l=>new PlacedText(l.Text,l.At,l.Size,l.W,l.H)).ToList(),read);
        var level=PageLevel(p,text);
        var sheet=Vertical.SheetType(text);
        var notes=Dimensions.Notes(p,sheet,found);
        // Unnamed room heights stacked over one another are taken on sections only: an elevation stacks window heads the same way.
        if(SectionSheet(lines)) notes=notes.Concat(Dimensions.Stacked(p,sheet,found));
        return notes.Select(n=>level!=null?n with {Level=level}:n).ToList();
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
        var read=Vertical.Read(page,lines,sheet).Where(n=>!(level!=null && !n.Datum && n.Surface=="Level" && n.Level!=null
            && Vertical.Normal(n.Level)==Vertical.Normal(level) && !n.Line.Contains('.') && n.Unit==null)).ToList();
        // The samples of a legend and the lines of an abbreviation list explain signs: they are not about a room.
        read.RemoveAll(n=>n.At is Pt at && lines.FirstOrDefault(l=>l.At==at) is {} piece && CeilingNotes.Explained(n,piece,lines));
        bool plan=read.Any(n=>n.Surface=="Board note") && CeilingTags.Sheet(lines);
        read=read.Select(n=>CeilingNotes.AtPoint(CeilingNotes.Wrapped(plan?CeilingNotes.CeilingBoard(n):n,lines),lines)).ToList();
        // A room schedule names the room of its height: it replaces the same height read from the row alone.
        foreach(var row in CeilingNotes.Schedule(page,sheet,lines))
        {
            read.RemoveAll(n=>n.At is Pt a && Math.Abs(a.Y-row.At!.Value.Y)<=1 && Math.Abs(a.X-row.At.Value.X)<=40 && Math.Abs(n.Feet-row.Feet)<.001m);
            read.Add(row);
        }
        read.AddRange(Datums.Between(page,read,Vertical.JoinFractions(Vertical.JoinFeet(lines)),sheet));
        // A bulkhead on one line (BULKHEAD @ 2100) is read already.
        read.AddRange(WallHeights.Read(page,lines,sheet).Where(n=>n.Surface!="Bulkhead" || !read.Any(o=>o.Surface=="Bulkhead" && Math.Abs(o.Feet-n.Feet)<.01m && o.At is Pt a && a.Distance(n.At!.Value)<=10)));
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
    readonly List<(string Code,string Text)> types=[];
    readonly Dictionary<int,(List<TextPiece>,string)> bare=[];
    readonly HashSet<int> site=[];
    readonly Dictionary<int,int> tiles=[];
    // Every reading with its class (section 9), from the last Finish.
    public List<Readings.Classified> Classified { get; private set; } = [];
    // For measuring the filter: when set, unrelated and rejected readings are returned as well.
    public static bool KeepAll { get; set; }
    int metric,imperial;

    public void Add(int p,List<TextPiece> lines,string text,string? method)=>Merge(Read(p,lines,text,method));

    // Everything read from one page. Read is pure, so pages can be read in parallel; Merge adds them in order.
    public sealed record PageRead(int Page,List<HeightNote> Notes,int Metric,int Imperial,Dictionary<string,string>? Legend,
        (List<TextPiece>,string)? Bare,string? Level,bool Site,List<(string Code,string Text)> Types,int Tiles);
    public static PageRead Read(int p,List<TextPiece> lines,string text,string? method)
    {
        var found=Blueprint.PageHeights(p,lines,text).ToList();
        if(method==OcrText.Method)
        {
            // Readings that appear only after an OCR correction candidate: added for the contractor to pick,
            // marked as unconfirmed suggestions with the raw OCR text kept.
            var (fixedLines,changed)=OcrText.Corrected(lines);
            if(changed.Count>0)
                foreach(var n in Blueprint.PageHeights(p,fixedLines,string.Join("\n",fixedLines.Select(x=>x.Text))))
                    if(OcrText.Behind(n,changed) is string from && !found.Any(x=>x.Feet==n.Feet && x.Surface==n.Surface && x.At is Pt a && n.At is Pt b && a.Distance(b)<3))
                        found.Add(n with {Method=OcrText.Suggested,Line=$"{n.Line} [{from}]"});
        }
        var (m,i)=Vertical.UnitEvidence(text);
        var legend=Vertical.Legend(lines) is {Count:>0} l?l:null;
        var numbers=lines.Where(x=>x.Text.Length<=12 && System.Text.RegularExpressions.Regex.IsMatch(x.Text.Trim(),@"^[\d .']+$")).ToList();
        // Site plans carry ground grades, not floor spots. Sheets with their own level
        // markers are left out in Datums.Spots.
        (List<TextPiece>,string)? bareNumbers=numbers.Count>0 && !System.Text.RegularExpressions.Regex.IsMatch(text,@"SITE PLAN",System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            ?(numbers,Vertical.SheetType(text)):null;
        var types=CeilingNotes.Types(lines);
        return new(p,method==null?found:found.Select(n=>n.Method==OcrText.Suggested?n:n with {Method=method}).ToList(),m,i,legend,bareNumbers,Blueprint.PageLevel(p,text),Readings.SitePage(lines),types,CeilingNotes.Tiles(lines)+types.Count(t=>Vertical.Material(t.Text)=="Acoustic"));
    }
    public void Merge(PageRead r)
    {
        notes.AddRange(r.Notes);
        metric+=r.Metric;imperial+=r.Imperial;
        if(r.Legend!=null) legends[r.Page]=r.Legend;
        if(r.Bare is {} b) bare[r.Page]=b;
        if(r.Level!=null) levels[r.Page]=r.Level;
        if(r.Site) site.Add(r.Page);
        types.AddRange(r.Types);
        if(r.Tiles>0) tiles[r.Page]=r.Tiles;
        Rules.Require(notes.Count<=20000,"Too many annotations. Split this PDF by building.");
    }

    // Heights read from dimension lines. A value already read from the same text at the same place is not added twice.
    // The two readers round fractions of an inch differently (8.0208 and 8.020833 ft), so values are compared to a thousandth.
    public void AddDimensions(int p,IEnumerable<HeightNote> found)
    {
        foreach(var n in found)
            if(!notes.Any(x=>x.Page==p && Math.Abs(x.Feet-n.Feet)<.001m && x.At is Pt a && n.At is Pt b && a.Distance(b)<3)) notes.Add(n);
    }

    public (List<HeightNote> Notes,Dictionary<int,string> Levels) Finish()
    {
        var all=new List<HeightNote>(notes);
        var spots=Datums.Spots(all,bare).ToList();
        // A spot elevation inherits OCR from its page.
        var scanned=notes.Where(n=>n.Method is OcrText.Method or OcrText.Suggested).Select(n=>n.Page).ToHashSet();
        all.AddRange(spots.Select(n=>scanned.Contains(n.Page)?n with {Method=OcrText.Method}:n));
        // Numbers printed without a unit are settled only when the whole set is clearly metric or imperial.
        var system=Vertical.System((metric,imperial));
        // Tag meanings come from this drawing set only: the page's own legend first, then a code
        // defined the same way everywhere in the set.
        var set=legends.Values.SelectMany(x=>x).GroupBy(x=>x.Key).Where(g=>g.Select(x=>x.Value).Distinct().Count()==1)
            .ToDictionary(g=>g.Key,g=>g.First().Value);
        // The set's lists of ceiling types explain the codes no legend entry of the older kind does (C1, AT1).
        foreach(var (code,text) in CeilingNotes.Meanings(types)) if(!legends.Values.Any(l=>l.ContainsKey(code))) set[code]=text;
        // Elevations with two decimals and no unit: the distance from floor to floor says what they are in, whatever unit the
        // other dimensions of the set are in.
        var open=Datums.OpenUnits(all,system);
        all=all.Select(n=>Vertical.Meaning(Datums.Settle(n,system,open),legends.GetValueOrDefault(n.Page),set))
            // A code over a number is a ceiling height only through such a list.
            .Where(n=>!(n.Surface=="Finish tag" && n.Finish!=null)).ToList();
        // What nothing says is drywall may be tile where the drawings have tile ceilings too.
        all=CeilingNotes.Unsaid(all,tiles);
        // Three decimals are metres. What is left of two such elevations is a height, used where the set is clearly metric.
        all.AddRange(Datums.AboveFloors(all).Select(n=>system=="metric" && n.Unit=="m assumed"?n with {Unit=Vertical.MetresMetric}:n));
        all=Datums.FromLowerFloor(all);
        // A fixed order (page, position, text) so results never depend on PDF storage order.
        all=all.OrderBy(n=>n.Page).ThenBy(n=>n.At?.Y??double.MaxValue).ThenBy(n=>n.At?.X??double.MaxValue)
            .ThenBy(n=>n.Line,StringComparer.Ordinal).ThenBy(n=>n.Surface,StringComparer.Ordinal).ThenBy(n=>n.Feet).ToList();
        Classified=Readings.Classify(all,site.Contains);
        return (KeepAll?all:Classified.Where(c=>Readings.Usable(c.Class)).Select(c=>c.Note).ToList(),new(levels));
    }
}
