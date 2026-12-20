namespace Drywall;

// Physical inventory is separate from the faces that receive board.
// A symbol without a measured host wall cannot reduce the takeoff.
public record OpeningFace(int Room,int Edge,Placement Match);
public record OpeningSurvey(Placement[] Physical,OpeningFace[] Faces,Placement[] Unhosted)
{
    public OpeningFinding[] Findings(int page)=>Physical.Select(p=>
    {
        var s=p.Size!;
        return new OpeningFinding(page,p.Center,p.TagPoint!.Value,s.Page,s.Kind,s.Tag,s.Style,s.WidthInches/12,
            s.HeightInches/12,s.Kind=="Door"?0:s.SillInches/12,p.Strong,Unhosted.Contains(p),p.Evidence);
    }).ToArray();

    public static OpeningSurvey Inspect(IReadOnlyList<Space> rooms, Calibration scale, decimal height,
        PlanMark[] marks,ScheduleSize[] sizes,Raster image,CancellationToken token=default)
    {
        var faces=new List<OpeningFace>();
        var physical=new List<Placement>();
        var detached=new List<Placement>();
        var byMark=new Dictionary<Pt,List<OpeningFace>>();
        double f=(double)scale.Factor;
        for(int i=0;i<rooms.Count;i++)
        foreach(var gap in rooms[i].Gaps)
        {
            token.ThrowIfCancellationRequested();
            var p=OpeningPlacement.Match(rooms[i],gap,scale,height,marks,sizes,image);
            if(p.Size==null || p.TagPoint is not Pt mark) continue;
            var face=new OpeningFace(i,gap.Edge,p);
            faces.Add(face);
            if(!byMark.TryGetValue(mark,out var found)) byMark[mark]=found=[];
            found.Add(face);
        }
        foreach(var group in byMark.Values)
        {
            if(group.Count==2)
            {
                var a=group[0]; var b=group[1];
                if(a.Room!=b.Room && a.Match.Size==b.Match.Size &&
                    a.Match.Center.Distance(b.Match.Center)*f<=1.35 &&
                    BuildingTakeoff.Shared([rooms[a.Room],rooms[b.Room]],scale)
                        .Any(p=>p.EdgeA==a.Edge && p.EdgeB==b.Edge))
                {
                    var x=a.Match.Center;var y=b.Match.Center;
                    physical.Add(a.Match with {Center=new((x.X+y.X)/2,(x.Y+y.Y)/2),
                        Strong=a.Match.Strong && b.Match.Strong,Evidence="Shared • "+a.Match.Evidence});
                    continue;
                }
            }
            physical.AddRange(group.Select(g=>g.Match));
        }
        var unique=sizes.GroupBy(s=>s.Tag).Where(g=>g.Count()==1 && !g.First().Optional)
            .ToDictionary(g=>g.Key,g=>g.First());
        foreach(var mark in marks)
        {
            token.ThrowIfCancellationRequested();
            if(byMark.ContainsKey(mark.Point) || !unique.TryGetValue(mark.Text,out var size) ||
                size.HeightInches>height*12) continue;
            Placement? match=null;
            if(size.Kind=="Door" && rooms.Any(r=>r.Contains(mark.Point)))
            {
                if(size.Style is "Bifold" or "Sliding" or "Closet")
                    match=InteriorSymbol(image,f,mark,size);
                else if(size.Style is null or "Single" &&
                    OpeningPlacement.NearbySwing(image,mark.Point,f,size.WidthInches/12,token) is Pt center)
                    match=new(center,size,$"Possible swing • {size} • confirm missing partition",false){TagPoint=mark.Point};
            }
            if(match==null)
            {
                // Schedule and measured span disagree. A mark aligned with
                // an incomplete gap may identify a split or oversized gap.
                var conflicts=new List<Pt>();
                foreach(var r in rooms)
                foreach(var g in r.Gaps)
                {
                    if(g.ProjectedTag!=null) continue;
                    var a=r.Corners[g.Edge]; var b=r.Corners[(g.Edge+1)%r.Corners.Length];
                    double len=a.Distance(b),dx=(b.X-a.X)/len,dy=(b.Y-a.Y)/len;
                    double x=mark.Point.X-a.X,y=mark.Point.Y-a.Y;
                    double along=x*dx+y*dy;
                    if(Math.Abs(x*dy-y*dx)*f>1.2 || Math.Abs(along*f-(double)(g.Offset+g.Width/2))>.8 ||
                        g.Width*12<size.WidthInches*.45m || g.Width*12>size.WidthInches*1.5m) continue;
                    conflicts.Add(new(a.X+along*dx,a.Y+along*dy));
                }
                if(conflicts.Count==1)
                    match=new(conflicts[0],size,$"Check span • {size} • resolve tag or wall conflict",false){TagPoint=mark.Point};
            }
            if(match==null || physical.Any(p=>p.Size==size && p.Center.Distance(match.Center)*f<1)) continue;
            detached.Add(match);
            physical.Add(match);
        }
        return new(physical.ToArray(),faces.ToArray(),detached.ToArray());
    }

    // Search near a scheduled mark for two diagonal leaves or two
    // offset parallel panels. Both halves need ink and clear space.
    static Placement? InteriorSymbol(Raster image,double scale,PlanMark mark,ScheduleSize size)
    {
        double half=(double)size.WidthInches/24;
        if(half<.9 || half>9 || image.Width/(1000*scale)<8) return null;
        bool fold=size.Style=="Bifold";
        int best=0;
        Pt result=default;
        foreach(bool vertical in new[]{true,false})
        {
            Pt At(double u,double v)=>new(mark.Point.X+(vertical?v:u)/scale,mark.Point.Y+(vertical?u:v)/scale);
            bool Ink(double u,double v)
            {
                Pt p=At(u,v);
                int x=(int)Math.Round(p.X*image.Width/1000),y=(int)Math.Round(p.Y*image.Height/(1000*image.Ratio));
                if(x<1 || y<1 || x>=image.Width-1 || y>=image.Height-1) return false;
                for(int j=y-1;j<=y+1;j++)
                for(int i=x-1;i<=x+1;i++)
                {
                    int n=4*(j*image.Width+i);
                    if(image.Pixels[n]+image.Pixels[n+1]+image.Pixels[n+2]<580) return true;
                }
                return false;
            }
            for(int shift=-32;shift<=32;shift++)
            foreach(int sign in new[]{-1,1})
            {
                double axis=shift/20d;
                if(!fold && Math.Abs(axis)<.55) continue;
                int left=0,right=0,noise=0;
                for(int i=1;i<=20;i++)
                {
                    double t=i/21d;
                    double v=fold?axis+sign*half*(1-t):axis;
                    double a=fold?v:v-sign*.08,b=fold?v:v+sign*.08;
                    if(Ink(-half*t,a)) left++;
                    if(Ink(half*t,b)) right++;
                    if(Ink(-half*t,a+.32)) noise++;
                    if(Ink(half*t,b-.32)) noise++;
                }
                int score=left+right-noise/2;
                if(left>=15 && right>=15 && score>best && noise<=14)
                {
                    best=score;
                    result=At(0,axis);
                }
            }
        }
        return best==0?null:new Placement(result,size,(fold?"Folded leaves":"Panel lines")+
            $" • {size} • trace partition before deducting",false){TagPoint=mark.Point};
    }
}
