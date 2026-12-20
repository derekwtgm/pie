namespace Drywall;

internal static class DiagonalScan
{
    // Optional pass for continuous 45-degree runs. A nearby parallel dark
    // pixel must support the stroke. No bridging across a missing diagonal.
    public static void Mark(Raster image,byte[] mask,double foot,CancellationToken token)
    {
        int w=image.Width,h=image.Height;
        int minimum=Math.Max(14,(int)Math.Ceiling(1.5*foot));
        bool Ink(int n)
        {
            var data=image.Pixels;
            return data[n*4]+data[n*4+1]+data[n*4+2]<430;
        }
        foreach (int sign in new[]{1,-1})
        {
            for (int origin=1-h;origin<w;origin++)
            {
                token.ThrowIfCancellationRequested();
                int length=0;
                int start=Math.Max(0,-origin+1),end=Math.Min(h,w-1-origin);
                for (int row=start;row<=end;row++)
                {
                    int n=(sign==1 ? row : h-1-row)*w+origin+row;
                    if (row<end && Ink(n) && Ink(n-1) && Ink(n+1)) { length++; continue; }
                    if (length>=minimum)
                        for (int j=1;j<=length;j++) mask[n-j*(sign*w+1)]|=64;
                    length=0;
                }
            }
        }
    }

    // Collapse the pixel staircase only when it follows measured diagonal
    // ink. Preserve the original right-angle routine on all other outlines.
    public static Pt[]? Simplify(List<Pt> turns,byte[] mask,int width,double foot)
    {
        if (turns.Count<12) return null;
        bool Supported(Pt p)
        {
            int n=(int)p.Y*width+(int)p.X;
            for (int y=-3;y<=3;y++)
            for (int x=-3;x<=3;x++)
            {
                int pos=n+y*width+x;
                if (pos>=0 && pos<mask.Length && (mask[pos]&64)!=0) return true;
            }
            return false;
        }
        if (!turns.Any(Supported)) return null;
        var pts=new List<Pt>(turns){turns[0]};
        var chosen=new SortedSet<int>{0,turns.Count};
        var pending=new Stack<(int First,int Last)>();
        pending.Push((0,turns.Count));
        while (pending.TryPop(out var span))
        {
            Pt a=pts[span.First],b=pts[span.Last];
            double length=a.Distance(b);
            double max=2.5;
            int split=-1;
            for (int j=span.First+1;j<span.Last;j++)
            {
                var p=pts[j];
                double distance=length==0 ? a.Distance(p) :
                    Math.Abs((p.X-a.X)*(b.Y-a.Y)-(p.Y-a.Y)*(b.X-a.X))/length;
                if (distance>max) {max=distance;split=j;}
            }
            if (split<0) continue;
            chosen.Add(split);
            if (chosen.Count>65) return null;
            pending.Push((span.First,split));
            pending.Push((split,span.Last));
        }
        var corners=chosen.SkipLast(1).Select(i=>pts[i]).ToArray();
        bool found=false;
        for (int i=0;i<corners.Length;i++)
        {
            var a=corners[i]; var b=corners[(i+1)%corners.Length];
            double dx=Math.Abs(b.X-a.X),dy=Math.Abs(b.Y-a.Y);
            if (Math.Min(dx,dy)<=3) continue;
            if (Math.Abs(dx-dy)>4 || a.Distance(b)<foot) return null;
            for (int k=1;k<10;k++)
                if (!Supported(new(a.X+(b.X-a.X)*k/10,a.Y+(b.Y-a.Y)*k/10))) return null;
            found=true;
        }
        return found ? corners : null;
    }
}
