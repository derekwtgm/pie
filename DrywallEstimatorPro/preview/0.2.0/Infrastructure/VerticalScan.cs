namespace Drywall;

public sealed partial class Blueprint
{
    public Task<(List<HeightNote> Notes,List<int> Skipped)> Heights(IProgress<int>? progress,CancellationToken token)
        => Task.Run(() =>
        {
            List<HeightNote> notes=[];
            List<int> skipped=[];
            for(int p=1;p<=Count;p++)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var text=ReadText(p);
                    if(string.IsNullOrWhiteSpace(text)) skipped.Add(p);
                    else notes.AddRange(Vertical.Read(p,text));
                }
                catch(ArgumentException){skipped.Add(p);}
                progress?.Report(p);
                Rules.Require(notes.Count<=20000,"Too many annotations. Split this PDF by building.");
            }
            return (notes,skipped);
        },token);
}
