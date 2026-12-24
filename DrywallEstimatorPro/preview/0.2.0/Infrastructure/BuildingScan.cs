namespace Drywall;

public record Gap(int Edge, decimal Offset, decimal Width)
{
    public string? ProjectedTag { get; init; }
}
public record Space(Pt[] Corners, decimal Area, Gap[] Gaps)
{
    public bool RepairedEntry { get; init; }
    public bool Contains(Pt point)
    {
        bool inside = false;
        for (int i = 0; i < Corners.Length; i++)
        {
            var a = Corners[i];
            var b = Corners[(i+1)%Corners.Length];
            if ((a.Y > point.Y) != (b.Y > point.Y) && a.X+(point.Y-a.Y)*(b.X-a.X)/(b.Y-a.Y) > point.X) inside = !inside;
        }
        return inside;
    }
}

public static class BuildingScan
{
    // Keep dense, long horizontal/vertical strokes. Close short gaps before
    // finding enclosed components, but retain original ink for opening review.
    public static List<Space> Detect(Raster r, Calibration scale, CancellationToken token = default, bool fineLines = false, bool diagonals = false) =>
        Detect(r, scale, token, fineLines, diagonals, out _);

    // Also gives a way to look for openings in the sides of any other outline on the same page, as in the sides of the rooms found.
    internal static List<Space> Detect(Raster r, Calibration scale, CancellationToken token, bool fineLines, bool diagonals, out Func<Pt[], Gap[]> openings)
    {
        int w = r.Width, h = r.Height;
        double foot = w / (1000 * (double)scale.Factor);
        Rules.Require(foot >= 5 && foot <= Math.Max(w,h), "Check calibration. The plan needs at least 5 pixels per foot.");
        var mask = new byte[w*h];
        var pixels = r.Pixels;
        bool Dark(int n) => pixels[n*4] + pixels[n*4+1] + pixels[n*4+2] < 430;
        int minimum = Math.Max(9, (int)foot);
        void Lines(int size, int rows, int stride, int step, byte bit)
        {
            for (int y=1; y<rows-1; y++)
            {
                token.ThrowIfCancellationRequested();
                int start = -1, previous = -1;
                int origin = y*step;
                for (int x=0; x<=size; x++)
                {
                    int n = origin + x*stride;
                    if (x<size && Dark(n) && (Dark(n-step) || Dark(n+step)))
                    {
                        if (start < 0) start = x;
                        continue;
                    }
                    if (start < 0) continue;
                    if (x-start >= minimum)
                    {
                        for (int j=start; j<x; j++) mask[origin+j*stride] |= bit;
                        if (previous >= 0 && start-previous <= foot*9)
                            for (int j=previous; j<start; j++) mask[origin+j*stride] |= (byte)(bit<<4);
                        previous = x;
                    }
                    start = -1;
                }
            }
        }
        Lines(w,h,1,w,1);
        Lines(h,w,w,1,2);
        // Low bits hold measured strokes. Bits 16 and 32 mark inferred spans.
        var strokes=(byte[])mask.Clone();
        bool Paired(int x,int size,int origin,int stride,byte bits)
        {
            int near=Math.Max(3,(int)Math.Ceiling(foot*.2)), far=(int)(foot*.9);
            for(int k=near;k<=far;k++)
            {
                if(x-k>=0 && (strokes[origin+(x-k)*stride]&bits)!=0) return true;
                if(x+k<size && (strokes[origin+(x+k)*stride]&bits)!=0) return true;
            }
            return false;
        }
        // Strokes thinner than three pixels are dropped unless they are one
        // face of a double-line wall: a run of thin stroke at least two feet
        // long with a parallel stroke a wall thickness away along most of it.
        // Single thin lines (fixtures, furniture, dimensions) are still dropped.
        var thin=new byte[w*h];
        void Filter(int size,int rows,int stride,int step,byte bits)
        {
            // The other face is one line at one distance, and both are drawn, not
            // closed gaps. A dimension line or tub edge that only passes short
            // strokes at different distances is not a wall.
            bool OneFace(int x,int from,int to)
            {
                int near=Math.Max(3,(int)(foot*.28)), far=(int)(foot*.9);
                for(int k=-far;k<=far;k++)
                {
                    if(Math.Abs(k)<near || x+k<0 || x+k>=size) continue;
                    int hits=0;
                    for(int j=from;j<to;j++) if((strokes[j*step+x*stride]&strokes[j*step+(x+k)*stride]&bits&3)!=0) hits++;
                    if(hits>=(to-from)*.6) return true;
                }
                return false;
            }
            Array.Clear(thin);
            for(int row=0;row<rows;row++)
            {
                int n=row*step;
                for(int x=0;x<size;x++,n+=stride)
                {
                    if((strokes[n]&bits)==0) continue;
                    int lo=x,hi=x;
                    while(lo>0 && (strokes[row*step+(lo-1)*stride]&bits)!=0 && x-lo<2) lo--;
                    while(hi<size-1 && (strokes[row*step+(hi+1)*stride]&bits)!=0 && hi-x<2) hi++;
                    if(hi-lo>=(fineLines ? 1 : 2)) continue;
                    if(hi-lo<1) { mask[n]&=(byte)~bits; continue; }
                    thin[n]=(byte)(Paired(x,size,row*step,stride,bits) ? 1 : 2);
                }
            }
            for(int x=0;x<size;x++)
            {
                int row=0;
                while(row<rows)
                {
                    if(thin[row*step+x*stride]==0) { row++; continue; }
                    int from=row, paired=0;
                    while(row<rows && thin[row*step+x*stride]!=0) { if(thin[row*step+x*stride]==1) paired++; row++; }
                    if(row-from>=foot*2 && paired>=(row-from)*.8 && OneFace(x,from,row)) continue;
                    for(int j=from;j<row;j++) mask[j*step+x*stride]&=(byte)~bits;
                }
            }
        }
        Filter(h,w,w,1,17);
        Filter(w,h,1,w,34);
        // Short isolated fixture strokes often land a tub depth away from
        // a full wall. Suppress them before bridging doorways. Preserve
        // paired strokes, solid fills and clear spans between wall faces.
        void RemoveFixtures(int size,int rows,int stride,int step,int bits,int ink)
        {
            for(int row=0;row<rows;row++)
            {
                int origin=row*step;
                for(int x=0;x<size;x++)
                {
                    if((mask[origin+x*stride]&bits)==0) continue;
                    int from=x, dark=0;
                    while(x<size && (mask[origin+x*stride]&bits)!=0)
                    {
                        if((mask[origin+x*stride]&ink)!=0) dark++;
                        x++;
                    }
                    int span=x-from;
                    if(span>foot*14 || dark>foot*8.5 || dark<minimum) continue;
                    bool paired=false, nearby=false;
                    for(int k=-(int)(foot*4.0);k<=foot*4.0;k++)
                    {
                        if(Math.Abs(k)<foot*.17 || row+k<0 || row+k>=rows) continue;
                        int hits=0;
                        for(int j=from;j<x;j+=3)
                            if((mask[(row+k)*step+j*stride]&bits)!=0) hits++;
                        if(hits*3<span*.65) continue;
                        if(Math.Abs(k)<=foot*.9) paired=true;
                        else if(Math.Abs(k)>=foot*1.6) nearby=true;
                    }
                    if(!paired && nearby)
                        for(int j=from;j<x;j++) mask[origin+j*stride]&=(byte)~bits;
                }
            }
        }
        RemoveFixtures(w,h,1,w,17,1);
        RemoveFixtures(h,w,w,1,34,2);
        void Connect(int size,int rows,int stride,int step,int bits,int cross)
        {
            int reach=(int)(foot*4.3);
            for(int row=0;row<rows;row++)
            {
                int origin=row*step;
                for(int x=0;x<size;x++)
                {
                    int n=origin+x*stride;
                    if((mask[n]&bits)==0) continue;
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        if(x+sign<0 || x+sign>=size || (mask[n+sign*stride]&bits)!=0) continue;
                        for(int k=1;k<=reach;k++)
                        {
                            int at=x+k*sign;
                            if(at<0 || at>=size) break;
                            if((mask[origin+at*stride]&(bits|cross))==0) continue;
                            for(int j=1;j<k;j++) mask[n+j*sign*stride]|=4;
                            break;
                        }
                    }
                }
            }
        }
        Connect(w,h,1,w,17,34);
        Connect(h,w,w,1,34,17);
        // Extend a pair of partition faces across a doorway beyond a T
        // junction only when a second perpendicular wall is within reach.
        void DoorReturns(int size,int rows,int stride,int step,int bits,int cross)
        {
            for(int row=0;row<rows;row++)
            for(int x=1;x<size-1;x++)
            {
                int n=row*step+x*stride;
                if((mask[n]&bits)==0) continue;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    if((mask[n+sign*stride]&bits)!=0) continue;
                    bool pair=false;
                    for(int k=(int)(foot*.26);k<=foot*.58 && row+k<rows;k++)
                        if((mask[n+k*step]&bits)!=0 && (mask[n+k*step+sign*stride]&bits)==0) {pair=true;break;}
                    if(!pair) continue;
                    bool junction=false;
                    for(int k=0;k<=foot*4;k++)
                    {
                        int pos=x+sign*k;
                        if(pos<0 || pos>=size) break;
                        if((mask[n+sign*k*stride]&cross)==0) continue;
                        if(k<foot*.65) junction=true;
                        if(k<foot*2 || !junction) continue;
                        for(int j=1;j<k;j++) mask[n+sign*j*stride]|=4;
                        break;
                    }
                }
            }
        }
        DoorReturns(w,h,1,w,17,34);
        DoorReturns(h,w,w,1,34,17);
        // A wide window can interrupt both heavy wall lines. Require
        // continuous lighter linework across most of an extended span.
        void Windows(int size,int rows,int stride,int step,int bits)
        {
            for(int row=0;row<rows;row++)
            {
                int last=-1;
                for(int x=0;x<size;x++)
                {
                    int origin=row*step;
                    if((mask[origin+x*stride]&bits)==0) continue;
                    int gap=x-last-1;
                    if(last>=0 && gap>foot*4 && gap<=foot*20)
                    {
                        int hits=0;
                        for(int j=last+1;j<x;j++)
                        {
                            for(int t=Math.Max(0,row-4);t<=Math.Min(rows-1,row+4);t++)
                                if(Dark(t*step+j*stride)) { hits++; break; }
                        }
                        if(hits>gap*.74)
                            for(int j=last+1;j<x;j++) mask[origin+j*stride]|=4;
                    }
                    last=x;
                }
            }
        }
        Windows(w,h,1,w,17);
        Windows(h,w,w,1,34);
        if (diagonals) DiagonalScan.Mark(r,mask,foot,token);
        var raw=strokes;
        Array.Copy(mask,raw,mask.Length);
        for(int i=w+1;i<raw.Length-w-1;i++)
        {
            if(raw[i]==0 || i%w==0 || i%w==w-1) continue;
            if(mask[i-1]==0) mask[i-1]=4;
            if(mask[i+1]==0) mask[i+1]=4;
            if(mask[i-w]==0) mask[i-w]=4;
            if(mask[i+w]==0) mask[i+w]=4;
        }
        // Stretches without ink along the sides of an outline in pixels, and how much of it has ink.
        (List<Gap> Gaps, int Total, int Supported) Sides(Pt[] corners)
        {
            var gaps = new List<Gap>();
            int total=0, supported=0;
            for(int i=0;i<corners.Length;i++)
            {
                var a=corners[i]; var b=corners[(i+1)%corners.Length];
                double length=a.Distance(b);
                double dx=(b.X-a.X)/length, dy=(b.Y-a.Y)/length;
                int bit=Math.Abs(dx)<.2 ? 2 : Math.Abs(dy)<.2 ? 1 : 64;
                int len=(int)a.Distance(b), start=-1;
                for(int j=0;j<len;j++)
                {
                    double x=a.X+dx*j,y=a.Y+dy*j;
                    bool ink=false;
                    for(int k=-5;k<=5;k++)
                    {
                        int u=(int)Math.Round(x+dy*k),v=(int)Math.Round(y-dx*k);
                        if(u>=0 && u<w && v>=0 && v<h && (mask[v*w+u] & bit)!=0) { ink=true; break; }
                    }
                    total++;
                    if(ink) supported++;
                    if(!ink && start<0) start=j;
                    if(start>=0 && (ink || j==len-1))
                    {
                        int end=ink?j:j+1;
                        if(end-start>=foot*1.5 && end-start<=foot*18)
                            gaps.Add(new Gap(i,decimal.Round((decimal)(start/foot),2),decimal.Round((decimal)((end-start)/foot),2)));
                        start=-1;
                    }
                }
            }
            return (gaps, total, supported);
        }
        // The openings that still fit once the corners have moved to the walls.
        Gap[] Fitting(List<Gap> gaps, Pt[] normalized)
        {
            var valid = new List<Gap>();
            foreach (var gap in gaps)
            {
                var a = normalized[gap.Edge];
                var b = normalized[(gap.Edge+1)%normalized.Length];
                decimal length = decimal.Floor((decimal)a.Distance(b)*scale.Factor*100)/100;
                decimal span = Math.Min(length-gap.Offset, gap.Width);
                if (span >= 1.5m) valid.Add(gap with { Width = span });
            }
            return valid.ToArray();
        }
        openings = corners => Fitting(Sides(corners.Select(p=>new Pt(p.X*w/1000,p.Y*h/(1000*r.Ratio))).ToArray()).Gaps,corners);
        var rooms = new List<Space>();
        var queue = new int[w*h];
        for (int seed=0; seed<mask.Length; seed++)
        {
            if (mask[seed]!=0) continue;
            int tail=0, left=w, right=0, top=h, bottom=0;
            void Visit(int n)
            {
                if (mask[n]!=0) return;
                mask[n]=8;
                queue[tail++]=n;
            }
            Visit(seed);
            for (int i=0; i<tail; i++)
            {
                if ((i & 65535)==0) token.ThrowIfCancellationRequested();
                int n=queue[i], x=n%w, y=n/w;
                left=Math.Min(left,x); right=Math.Max(right,x);
                top=Math.Min(top,y); bottom=Math.Max(bottom,y);
                if (x>0) Visit(n-1);
                if (x<w-1) Visit(n+1);
                if (y>0) Visit(n-w);
                if (y<h-1) Visit(n+w);
            }
            if (left==0 || right==w-1 || top==0 || bottom==h-1 || tail<foot*foot*18 || tail>foot*foot*3000 ||
                right-left < foot*2.5 || bottom-top < foot*2.5) continue;
            var corners = Outline(queue,tail,w,foot,diagonals ? mask : null);
            if (corners.Length < 3) continue;
            Pt[] normalized = corners.Select(p=>new Pt(p.X*1000/w,p.Y*1000*r.Ratio/h)).ToArray();
            decimal area;
            try { area = Geometry.Measure(normalized,true,scale); }
            catch (ArgumentException) { continue; }
            if (Math.Abs((double)area - tail/(foot*foot)) > (double)area*.14) continue;
            var (gaps, total, supported) = Sides(corners);
            if (supported < total*.48 || area < 18) continue;
            // Return to the original ink after the flood-fill mask expansion.
            try
            {
                var fit = AngledRoom.NeedsAngles(normalized) ? AngledRoom.Fit(r,normalized,scale) : GuidedRoom.Fit(r,normalized,scale);
                var revised = Geometry.Measure(fit.Corners,true,scale);
                if (Math.Abs(revised-area) < area*.08m)
                {
                    normalized = fit.Corners;
                    area = revised;
                }
            }
            catch (ArgumentException) { /* Keep the enclosed component when ink is ambiguous. */ }
            rooms.Add(new(normalized,area,Fitting(gaps,normalized)));
        }
        // Suppress detached small title lettering on otherwise large plans.
        bool Neighbor(Space a, Space b)
        {
            double margin = 2 / (double)scale.Factor;
            return a != b && a.Corners.Min(p=>p.X) <= b.Corners.Max(p=>p.X) + margin &&
                b.Corners.Min(p=>p.X) <= a.Corners.Max(p=>p.X) + margin &&
                a.Corners.Min(p=>p.Y) <= b.Corners.Max(p=>p.Y) + margin &&
                b.Corners.Min(p=>p.Y) <= a.Corners.Max(p=>p.Y) + margin;
        }
        rooms=Alcoves.Join(rooms,r,scale,token);
        bool hasLarge=rooms.Any(room=>room.Area>100);
        return rooms.Where(room=>!hasLarge || room.Area>=60 || rooms.Any(other=>Neighbor(room,other)))
            .OrderByDescending(x=>x.Area).ToList();
    }

    // Trace the outside of the component. Ignore interior ink islands and
    // coalesce small steps introduced by door symbols and drafting ticks.
    static Pt[] Outline(int[] queue,int count,int width,double foot,byte[]? diagonalMask)
    {
        var cells = new HashSet<int>(queue.Take(count));
        int first=queue[0], x=first%width,y=first/width,dir=0;
        int[] dx=[1,0,-1,0],dy=[0,1,0,-1];
        var turns=new List<Pt>();
        int steps=0;
        int[] offsets=[0,-1,-width-1,-width];
        do
        {
            int n=y*width+x;
            int next=dir;
            if(cells.Contains(n+offsets[(dir+3)%4])) next=(dir+3)%4;
            else if(!cells.Contains(n+offsets[dir])) next=(dir+1)%4;
            if(next!=dir || turns.Count==0) turns.Add(new(x,y));
            dir=next;
            x+=dx[dir];y+=dy[dir];
            if(++steps>4L*count || turns.Count>4000) return [];
        } while(x!=first%width || y!=first/width);
        if (diagonalMask!=null && DiagonalScan.Simplify(turns,diagonalMask,width,foot) is Pt[] fitted) return fitted;
        bool changed=true;
        while(changed && turns.Count>4)
        {
            changed=false;
            for(int i=0;i<turns.Count;i++)
            {
                int size=turns.Count;
                Pt a=turns[(i+size-1)%size], b=turns[i], c=turns[(i+1)%size], d=turns[(i+2)%size];
                if(b.Distance(c)>Math.Max(3,foot*.55)) continue;
                bool horizontal=a.Y==b.Y;
                var anchor=a.Distance(b)>=c.Distance(d)?a:d;
                turns[(i+size-1)%size]=horizontal?new(a.X,anchor.Y):new(anchor.X,a.Y);
                turns[(i+2)%size]=horizontal?new(d.X,anchor.Y):new(anchor.X,d.Y);
                turns.RemoveAt((i+1)%size);
                turns.RemoveAt(i==size-1?i-1:i);
                changed=true;
                break;
            }
        }
        return turns.Count<=64?turns.ToArray():[];
    }
}
