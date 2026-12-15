namespace Drywall;

// Undo edits within a single open drawing. Clearing on document issuance
// prevents history from removing or rewriting approvals or revisions.
public sealed class History
{
    readonly List<Project> undo=[], redo=[];
    public void Clear() { undo.Clear(); redo.Clear(); }
    public void Save(Project current,Project next,Action<Project> persist)
    {
        persist(next);
        if(current.Id!=next.Id || current.Drawing!=next.Drawing || current.Revisions!=next.Revisions ||
            current.Approvals!=next.Approvals) { Clear(); return; }
        redo.Clear();
        if(undo.Count==40) undo.RemoveAt(0);
        undo.Add(current);
    }
    public Project Move(Project current,bool forward,Action<Project> persist)
    {
        var source=forward?redo:undo;
        Rules.Require(source.Count>0,forward?"No edit to redo.":"No edit to undo.");
        var target=source[^1];
        Rules.Require(target.Id==current.Id && target.Drawing==current.Drawing && target.Revisions==current.Revisions &&
            target.Approvals==current.Approvals,"History belongs to a different document.");
        persist(target);
        source.RemoveAt(source.Count-1);
        (forward?undo:redo).Add(current);
        return target;
    }
}
