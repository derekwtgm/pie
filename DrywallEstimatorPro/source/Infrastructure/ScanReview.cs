namespace Drywall;

// What the user set for one outline in the review of a page. Checked is the tick of its red line, null where it has none.
// Seen says that its gaps were confirmed.
public sealed record RoomEdit(bool Take, string Name, int Wall, int Ceiling, string Height, bool? Checked, bool Seen, Opening[] Openings)
{
    public bool Same(RoomEdit other) => this with { Openings = other.Openings } == other && Openings.SequenceEqual(other.Openings);
}
// The review of one page as the user left it. Row and Place, the room shown and how far the window was scrolled, are kept but are no work.
public sealed record PageEdits(RoomEdit[] Rooms, bool Mirror)
{
    public int Row { get; init; } = -1;
    public double Place { get; init; }
    public bool Same(PageEdits other) => Mirror == other.Mirror && Rooms.Length == other.Rooms.Length && Rooms.Zip(other.Rooms).All(p => p.First.Same(p.Second));
}

public enum ScanWay { Stay, Save, Drop }
// A question before a scan ends. The first answer loses nothing: Enter, Esc and the X give it.
// Main is the answer most people want: its button is green. Enter, Esc and the X always give the first answer.
public sealed record ScanQuestion(string Title, string Text, (string Label, ScanWay Way)[] Answers, int Main = 0);

// The pages of one scan while they are reviewed: what the user set on each, what is ready to be saved, and what to ask before any of it would be lost.
// Replaced are the pages with an earlier scan, which saving takes away.
public sealed class ScanReview(int[] pages, IEnumerable<int> replaced)
{
    sealed class Kept
    {
        // As the scan offers the page, as it was when Continue was pressed, and as it was left last.
        public PageEdits? First, Done, Now;
        public RoomSelection[]? Taken;
        // Nothing to review: no rooms were found, or the page could not be scanned.
        public bool Empty;
    }
    readonly Dictionary<int, Kept> kept = pages.ToDictionary(p => p, _ => new Kept());
    readonly HashSet<int> replaced = [.. replaced];

    public void Open(int page, PageEdits first) => (kept[page].First, kept[page].Empty) = (kept[page].First ?? first, false);
    public void Leave(int page, PageEdits now) => kept[page].Now = now;
    public void Accept(int page, PageEdits now, IEnumerable<RoomSelection> taken) => (kept[page].Done, kept[page].Now, kept[page].Taken) = (now, now, [.. taken]);
    public void Skip(int page) => kept[page].Empty = true;

    public PageEdits? Edits(int page) => kept[page].Now;
    // The page reviewed before this one, or null.
    public int? Before(int page) => pages.TakeWhile(p => p != page).Where(p => kept[p].First != null).Select(p => (int?)p).LastOrDefault();
    // Where the review goes on from the last question.
    public int Last => pages.Last(p => kept[p].First != null);

    public RoomSelection[] Selected => [.. pages.SelectMany(p => kept[p].Taken ?? [])];
    // Reviewed pages with rooms to save.
    public int[] Ready => [.. pages.Where(p => kept[p].Taken is { Length: > 0 })];
    bool Changed(int page) => kept[page] is { First: { } first, Now: { } now } && !now.Same(first);
    int[] Work => [.. pages.Where(p => Changed(p) || kept[p].Taken is { Length: > 0 })];
    bool Later(int page) => kept[page] is { Done: { } done, Now: { } now, Taken.Length: > 0 } && !now.Same(done);
    // Continue was pressed without a room, and the page was changed after that.
    bool Without(int page) => kept[page] is { Done: { } done, Now: { } now, Taken.Length: 0 } && !now.Same(done);
    // Pages of this scan that saving now would leave out.
    public int[] Unfinished => [.. pages.Where(p => kept[p] is { Taken: null, Empty: false })];
    // Pages of which saving now saves nothing, although something was left open or changed there. The status line names them.
    public int[] LeftOut => [.. pages.Where(p => Unfinished.Contains(p) || Without(p))];

    public static string Name(IReadOnlyList<int> list) => list.Count == 1 ? $"page {list[0]}" : $"pages {string.Join(", ", list.Take(list.Count - 1))} and {list[^1]}";
    static string Upper(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    // The review of a page is about to be closed without Continue. Null when nothing would be lost.
    public ScanQuestion? Leaving(int page) => Ask("Leave the review?", "", "Back to the review");
    // Esc while a page is scanned.
    public ScanQuestion? Stopping(int page) => Ask("Stop the scan?", $"The scan of page {page} was stopped.", "Go on scanning");
    // A page could not be scanned, or shown again. The pages before it are still there.
    public ScanQuestion? Failed(int page, string why) => kept[page].First != null
        ? Ask("Please check", $"Page {page} could not be shown: {why}", $"Try page {page} again") : Ask("Please check", $"Page {page} could not be scanned: {why}", $"Go on without page {page}");

    ScanQuestion? Ask(string title, string before, string stay)
    {
        if (Work.Length == 0) return null;
        var text = new List<string>();
        if (before != "") text.Add(before);
        if (Ready.Length == 0) text.Add($"You changed {Name(Work)}. Nothing of it is saved yet.");
        else
        {
            text.Add($"{Upper(Name(Ready))} {(Ready.Length == 1 ? "is" : "are")} reviewed, with {Selected.Length} {(Selected.Length == 1 ? "room" : "rooms")} selected. Nothing of it is saved yet.");
            // A page without a review of its own was named nowhere yet.
            var empty = pages.Where(p => kept[p].Empty).ToArray();
            text.Add(string.Join("\n", Limits().Prepend(empty.Length == 0 ? "" : $"{Upper(Name(empty))} {(empty.Length == 1 ? "has" : "have")} no room to save: none was found there, or the page could not be scanned.").Where(l => l != "")));
        }
        return new(title, string.Join("\n\n", text.Where(t => t != "")), Answers(stay, "Throw everything away"));
    }
    // What saving now does and leaves out.
    IEnumerable<string> Limits()
    {
        if (Unfinished is { Length: > 0 } open) yield return $"Saving now leaves out {Name(open)}: Continue was not pressed there.";
        if (pages.Where(Without).ToArray() is { Length: > 0 } without) yield return $"Saving now leaves out {Name(without)}: no room was selected there when you pressed Continue.";
        if (pages.Where(Later).ToArray() is { Length: > 0 } later) yield return $"{Upper(Name(later))} would be saved as {(later.Length == 1 ? "it was" : "they were")} when you pressed Continue, without your later changes.";
        if (Ready.Any(replaced.Contains)) yield return "Saving replaces every earlier scan of the reviewed pages, with everything you changed in it.";
    }
    (string, ScanWay)[] Answers(string stay, string drop) => Ready.Length == 0 ? [(stay, ScanWay.Stay), (drop, ScanWay.Drop)] :
        [(stay, ScanWay.Stay), (Ready.Length == 1 ? "Save the reviewed page" : $"Save the {Ready.Length} reviewed pages", ScanWay.Save), (drop, ScanWay.Drop)];

    // After the last page, or when saving failed. Null when no room is selected and nothing was changed.
    public ScanQuestion? Finish(string summary, string totals) => Work.Length == 0 ? null
        : Ready.Length == 0 ? new("No measurements selected", $"{summary}\n\nNo room is selected, so there is nothing to save. What you changed is lost if you end the scan.", Answers("Back to the review", "End without saving"))
        : new("Save the scan?", string.Join("\n\n", new[] { summary, string.Join("\n", Limits()), totals }.Where(t => t != "")), Answers("Back to the review", "Throw everything away"), Main: 1);
}
