namespace Drywall;
public enum Objective { Material, Waste, Installed }
public record SheetChoice(Board Board,bool Vertical,decimal Sheets,decimal WasteArea,decimal Seams,
    decimal? Material,decimal? Installed);

public static class SheetOptions
{
    // Gross rectangular segment, edge studs at both ends. Only long-edge
    // courses or full sheet widths ending on the framing grid are admitted.
    public static SheetChoice[] Rank(decimal run, decimal height, IEnumerable<Board> products, Objective mode,
        decimal studs,decimal access,decimal waste,decimal handling,decimal jointRate,int direction=0)
    {
        Rules.Require(studs is >0 and <=48 && access>0 && waste is >=0 and <=100 &&
            handling>=0 && jointRate>=0 && direction is >=0 and <=2,"Check layout limits and prices.");
        var choices=new List<SheetChoice>();
        foreach(var board in products.Distinct())
        {
            board.Validate();
            if(board.Length>access) continue;
            var layout=Layout.Compare(run,height,board);
            foreach(bool vertical in new[]{false,true})
            {
                if((direction==1 && vertical) || (direction==2 && !vertical)) continue;
                decimal across=vertical?board.Width:board.Length;
                if(run>across && across*12%studs!=0) continue;
                decimal up=vertical?board.Length:board.Width;
                decimal seams=(decimal.Ceiling(run/across)-1)*height+(decimal.Ceiling(height/up)-1)*run;
                decimal sheets=decimal.Ceiling((vertical?layout.Vertical:layout.Horizontal)*(1+waste/100));
                decimal? material=sheets*board.Price;
                if(mode!=Objective.Waste && material==null) continue;
                choices.Add(new(board,vertical,sheets,sheets*board.Width*board.Length-run*height,seams,
                    material,material+handling*(vertical?layout.Vertical:layout.Horizontal)+jointRate*seams));
            }
        }
        return choices.OrderBy(x=>mode switch
        {Objective.Material=>x.Material,Objective.Waste=>x.WasteArea,Objective.Installed=>x.Installed,_=>throw new ArgumentException("Choose objective.")})
            .ThenBy(x=>x.WasteArea).ThenBy(x=>x.Seams).ToArray();
    }
}
