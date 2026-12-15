namespace Drywall;

internal static class Alcoves
{
    // A closet beside an entry can produce a false rectangular room.
    // Look for a blank threshold followed by a solid return and a long
    // partition inside the smaller rectangle. Leave uncertain pairs alone.
    public static List<Space> Join(List<Space> rooms, Raster image, Calibration scale, CancellationToken token)
    {
        double f=(double)scale.Factor;
        double pixel=1000d/image.Width;
        bool Ink(double x,double y)
        {
            int i=(int)(x/pixel), j=(int)(y*image.Height/(1000*image.Ratio));
            return i>=0 && i<image.Width && j>=0 && j<image.Height && image.Pixels[4*(j*image.Width+i)]<128;
        }
        var output=rooms.ToList();
        foreach(var big in rooms.Where(r=>r.Corners.Length==4 && r.Area>=80))
        {
            token.ThrowIfCancellationRequested();
            Pt a=big.Corners[0], b=big.Corners[1];
            if(a.Y!=b.Y || a.X>=b.X || big.Corners[2].Y<=a.Y) continue;
            foreach(var small in rooms.Where(r=>r.Area is >=18 and <45 && r.Corners.Length==4))
            {
                if(!output.Contains(small)) continue;
                var c=small.Corners[0]; var d=small.Corners[2];
                if(Math.Abs(c.X-a.X)*f>.2 || (a.Y-d.Y)*f is <.12 or >.75 ||
                    (d.Y-c.Y)*f is <3 or >8 || (d.X-c.X)*f is <4 or >8 || d.X>=b.X) continue;
                int Vertical(double x)=>Enumerable.Range(1,24).Count(k=>Ink(x,c.Y+(d.Y-c.Y)*k/25));
                int Across(double start,double end)=>Enumerable.Range(1,24).Count(k=>
                    Enumerable.Range(1,5).Any(j=>Ink(start+(end-start)*k/25,d.Y+(a.Y-d.Y)*j/6)));
                for(double x=c.X+2.4/f;x<d.X-1.25/f;x+=pixel)
                {
                    if(Vertical(x)<20 || Across(c.X,x)>3 || Across(x,d.X)<19) continue;
                    Pt[] outline=[new(a.X,c.Y),new(x,c.Y),new(x,a.Y),b,big.Corners[2],big.Corners[3]];
                    try { outline=GuidedRoom.Fit(image,outline,scale).Corners; }
                    catch(ArgumentException) { break; }
                    decimal area=Geometry.Measure(outline,true,scale);
                    if(area<=big.Area || area>big.Area+small.Area*1.1m) break;
                    var gaps=new List<Gap>();
                    foreach(var gap in big.Gaps)
                    {
                        var offset=gap.Edge==0?gap.Offset-(decimal)((outline[2].X-a.X)*f):gap.Offset;
                        if(offset>=0 && offset+gap.Width<=(decimal)(outline[gap.Edge+2].Distance(outline[(gap.Edge+3)%6])*f))
                            gaps.Add(gap with {Edge=gap.Edge+2,Offset=offset});
                    }
                    foreach(var gap in small.Gaps.Where(g=>g.Edge==0))
                        if(gap.Offset+gap.Width<=(decimal)(outline[0].Distance(outline[1])*f)) gaps.Add(gap);
                    output[output.IndexOf(big)]=new(outline,area,gaps.ToArray());
                    output.Remove(small);
                    break;
                }
                if(!output.Contains(big)) break;
            }
        }
        return output;
    }
}
