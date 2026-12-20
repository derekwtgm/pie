using System.Text.RegularExpressions;

namespace Drywall;

public record PlanMark(string Text, Pt Point);
public sealed partial class Blueprint
{
    public PlanMark[] OpeningMarks(int number, double ratio, ScheduleSize[] sizes, CancellationToken token)
    {
        var tags = sizes.Select(s=>s.Tag).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (tags.Count==0) return [];
        lock (Gate)
        {
            Rules.Require(doc!=0 && number>0 && number<=Count,"Invalid drawing page.");
            var page=FPDF_LoadPage(doc,number-1);
            Rules.Require(page!=0,"Unable to load opening tags.");
            nint text=0;
            try
            {
                text=FPDFText_LoadPage(page);
                int n=text==0?0:FPDFText_CountChars(text);
                if (n<=0 || n>250000) return [];
                var chars=new char[n];
                for(int i=0;i<n;i++)
                {
                    if(i%512==0) token.ThrowIfCancellationRequested();
                    uint code=FPDFText_GetUnicode(text,i);
                    chars[i]=code<=65535?(char)code:' ';
                }
                var result=new HashSet<PlanMark>();
                foreach(Match m in Regex.Matches(new string(chars),"""(?<![\w.'"/-])[A-Za-z0-9][-A-Za-z0-9]{0,4}(?![\w.'"/-])"""))
                {
                    token.ThrowIfCancellationRequested();
                    if(!tags.Contains(m.Value)) continue;
                    int i=m.Index+m.Length/2;
                    if(FPDFText_GetCharBox(text,i,out var l,out var r,out var b,out var t)==0) continue;
                    if(FPDF_PageToDevice(page,0,0,100000,(int)Math.Round(100000*ratio),0,(l+r)/2,(b+t)/2,out int x,out int y)!=0)
                        result.Add(new(m.Value.ToUpperInvariant(),new(x/100d,y/100d)));
                }
                return result.ToArray();
            }
            finally
            {
                if(text!=0) FPDFText_ClosePage(text);
                FPDF_ClosePage(page);
            }
        }
    }
}

public record Placement(Pt Center, ScheduleSize? Size, string Evidence, bool Strong)
{
    public Pt? TagPoint { get; init; }
}
public static class OpeningPlacement
{
    // Continuous window linework may never create a raster gap. Project
    // exterior marks only onto a unique nearest edge, never over another gap.
    public static List<Space> ProjectWindows(List<Space> rooms, Calibration scale,
        PlanMark[] marks, ScheduleSize[] sizes, CancellationToken token=default)
    {
        var windows=sizes.GroupBy(s=>s.Tag).Where(g=>g.Count()==1 && g.First().Kind=="Window")
            .ToDictionary(g=>g.Key,g=>g.First().WidthInches/12);
        var result=rooms.ToList();
        double f=(double)scale.Factor;
        foreach(var mark in marks)
        {
            token.ThrowIfCancellationRequested();
            if(!windows.TryGetValue(mark.Text,out decimal width)) continue;
            var hits=new List<(int Room,Gap Gap,double Distance)>();
            for(int i=0;i<rooms.Count;i++)
            {
                var points=rooms[i].Corners;
                for(int j=0;j<points.Length;j++)
                {
                    Pt a=points[j], b=points[(j+1)%points.Length];
                    double length=a.Distance(b),dx=(b.X-a.X)/length,dy=(b.Y-a.Y)/length;
                    double x=mark.Point.X-a.X,y=mark.Point.Y-a.Y;
                    double distance=Math.Abs(x*dy-y*dx)*f;
                    if(distance<.25 || distance>(rooms[i].Contains(mark.Point)?1:2)) continue;
                    decimal offset=decimal.Round((decimal)((x*dx+y*dy)*f)-width/2,4);
                    if(offset<0 || offset+width>(decimal)(length*f)) continue;
                    hits.Add((i,new(j,offset,width){ProjectedTag=mark.Text},distance));
                }
            }
            if(hits.Count==0) continue;
            var best=hits.MinBy(h=>h.Distance);
            if(hits.Count(h=>h.Distance<best.Distance+.4)>1) continue;
            var room=result[best.Room];
            var gap=best.Gap;
            if(room.Gaps.Any(g=>g.Edge==gap.Edge && g.Offset<gap.Offset+width && gap.Offset<g.Offset+g.Width)) continue;
            result[best.Room]=room with { Gaps=[..room.Gaps,gap] };
        }
        return result;
    }

    public static Placement Match(Space room, Gap gap, Calibration scale, decimal height,
        PlanMark[] marks, ScheduleSize[] sizes, Raster? image=null)
    {
        Pt a=room.Corners[gap.Edge], b=room.Corners[(gap.Edge+1)%room.Corners.Length];
        double length=a.Distance(b), factor=(double)scale.Factor;
        double dx=(b.X-a.X)/length, dy=(b.Y-a.Y)/length;
        double mid=(double)(gap.Offset+gap.Width/2)/factor;
        Pt center=new(a.X+dx*mid,a.Y+dy*mid);
        double radius=(double)gap.Width/(2*factor);
        var local=marks.Where(m=>m.Point.Distance(center)*factor<=3 &&
            Math.Abs((m.Point.X-center.X)*dx+(m.Point.Y-center.Y)*dy)*factor<=1.25).ToArray();
        var rows=sizes.Where(s=>local.Any(m=>m.Text==s.Tag)).Distinct().Take(2).ToArray();
        bool swing=image!=null && gap.Width is >=1.75m and <=4.5m && Swing(image,center,dx,dy,radius);
        bool pair=image!=null && gap.Width is >=3.5m and <=9 &&
            Swing(image,new(center.X-dx*radius/2,center.Y-dy*radius/2),dx,dy,radius/2,-1) &&
            Swing(image,new(center.X+dx*radius/2,center.Y+dy*radius/2),dx,dy,radius/2,1);
        string cue=pair?"Possible double swing. ":swing?"Possible swing. ":"";
        Placement Review(string reason)=>new(center,null,cue+reason,false);
        if(rows.Length==0) return Review("No nearby schedule tag");
        if(rows.Length!=1 || local.Length!=1) return Review("Competing marks or schedule rows");
        var size=rows[0];
        if(Math.Abs(size.WidthInches-gap.Width*12)>3 || size.HeightInches>height*12 ||
            gap.Offset+size.WidthInches/12>(decimal)length*scale.Factor || ((swing || pair) && size.Kind!="Door"))
            return Review($"Check size or symbol against {size}");
        if(gap.ProjectedTag!=null && gap.ProjectedTag!=size.Tag) return Review("Projection tag conflict");
        if(gap.ProjectedTag!=null || size.Optional || size.Style is "Full height" or "Archway" ||
            (pair && size.Style!="Double") || (swing && size.Style is "Sliding" or "Pocket" or "Overhead"))
            return new(center,size,cue+$"Verify on plan • {size}",false){TagPoint=local[0].Point};
        bool strong=center.Distance(local[0].Point)*factor<=2 && Math.Abs(size.WidthInches-gap.Width*12)<=1.5m;
        return new(center,size,cue+size,strong){TagPoint=local[0].Point};
    }

    // Search around a door mark when a room outline omitted a partition.
    // Prefer the nearest supported leaf and arc. The mark itself is not
    // treated as the opening centre, nor as evidence of a measured wall.
    public static Pt? NearbySwing(Raster image,Pt point,double factor, decimal width,CancellationToken token)
    {
        if(width is <1.5m or >4.5m || image.Width/(1000*factor)<10) return null;
        double radius=(double)width/(2*factor);
        Pt? best=null;
        int min=145;
        for(int i=-12;i<=12;i++)
        {
            token.ThrowIfCancellationRequested();
            for(int j=-12;j<=12;j++)
            {
                int distance=i*i+j*j;
                if(distance>=min) continue;
                Pt centre=new(point.X+i/(10*factor),point.Y+j/(10*factor));
                if(Swing(image,centre,1,0,radius) || Swing(image,centre,0,1,radius))
                {
                    min=distance;
                    best=centre;
                }
            }
        }
        return best;
    }

    // Require both an open leaf and a quarter arc with clear space inside.
    static bool Swing(Raster r, Pt center, double dx, double dy, double radius,int requiredHinge=0)
    {
        bool Ink(double u,double v)
        {
            int x=(int)Math.Round((center.X+dx*u-dy*v)*r.Width/1000);
            int y=(int)Math.Round((center.Y+dy*u+dx*v)*r.Height/(1000*r.Ratio));
            for(int i=x-1;i<=x+1;i++)
            for(int j=y-1;j<=y+1;j++)
                if(i>=0 && j>=0 && i<r.Width && j<r.Height && r.Pixels[4*(j*r.Width+i)]<125) return true;
            return false;
        }
        foreach(int hinge in new[]{-1,1})
        foreach(int side in new[]{-1,1})
        {
            if(requiredHinge!=0 && requiredHinge!=hinge) continue;
            int arc=0,leaf=0,inside=0;
            for(int k=1;k<=16;k++)
            {
                double angle=Math.PI*k/34;
                bool Hit(double f)=>Ink(hinge*radius*(1-2*f*Math.Cos(angle)),side*2*radius*f*Math.Sin(angle));
                if(Hit(1)) arc++;
                if(Hit(.7)) inside++;
                if(Ink(hinge*radius,side*2*radius*k/17)) leaf++;
            }
            if(arc>=12 && leaf>=12 && inside<=4) return true;
        }
        return false;
    }
}
