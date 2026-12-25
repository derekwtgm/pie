using Drywall;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using Trace = Drywall.Trace;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-CA");
if(args is ["--release-csv",var releaseFolder,var fixtureDb]) {await ReleaseCsv.Write(releaseFolder,fixtureDb);return;}
if(args is ["--dims-debug",var dbgFile,var dbgPage]) {await DimensionChecks.Debug(dbgFile,int.Parse(dbgPage));return;}
if(args is ["--quality",..var qFiles]) {await QualityChecks.Dump(qFiles);return;}
if(args is ["--refs",..var rFiles]) {await ReferenceChecks.Dump(rFiles);return;}
if(args is ["--dims",..var dimFiles]) {await DimensionChecks.Dump(dimFiles);return;}
if (Environment.GetEnvironmentVariable("DEP_WORKERS") is string dw) Blueprint.Workers = int.Parse(dw);
if(args is ["--takeoff",var takeoffRef,var takeoffOut]) { await TakeoffField.Run(takeoffRef,takeoffOut); return; }
if(args is ["--takeoff",var framedRef,var framedOut,"framed"]) { await TakeoffField.Run(framedRef,framedOut,true); return; }
if(args is ["--clicks",var clicksJson,var clicksOut]) { await ClickField.Run(clicksJson,clicksOut); return; }
if(args is ["--room-heights",var roomRef,var roomOut]) { await RoomHeightField.Run(roomRef,roomOut); return; }
if(args is ["--performance",var perfOut,..var perfSizes])
{
    var sizes=perfSizes.Length>0?perfSizes.Select(int.Parse).ToArray():Performance.Sizes;
    var perfRows=await Performance.Run(sizes,new Progress<string>(m=>Console.Error.WriteLine(m)),default,Path.Combine(Path.GetTempPath(),"dep-performance"));
    File.WriteAllText(perfOut,Performance.Csv(perfRows,Environment.GetEnvironmentVariable("DEP_PERF_SOURCE")??"command line"));
    foreach(var r in perfRows) Console.WriteLine($"{r.Test} • {r.Pages} pages • {r.Items} items • {r.Workers} threads • {r.Seconds:0.000} s");
    return;
}
if(args is ["--height-dump",..var dumpFiles]) {await HeightField.Dump(dumpFiles);return;}
if(args is ["--heights",var planDir,var heightManifest]) {await HeightField.Score(planDir,heightManifest);return;}
if(args is ["--irregular",var drawings]) {await IrregularPlans.Check(drawings);return;}
if(args is ["--reserved",var reserved]) {await Reserved.Score(reserved); return;}
if(args is ["--ventura",var venturaFile]) {await Ventura.Score(venturaFile); return;}
if(args is ["--salinas",var salinasFile]) {await Salinas.Score(salinasFile); return;}
if (args is ["--corpus", var corpusDir, var manifest]) { await CorpusChecks.Run(corpusDir,manifest); return; }
if (args is ["--placements", var placementDir]) { await PlacementField.Run(placementDir); return; }
if (args is ["--schedules", var scheduleDirectory]) { await ScheduleChecks.Run(scheduleDirectory); return; }
if (args is ["--scan", var scanDirectory]) { await ScanChecks.Run(scanDirectory); return; }
if (args is ["--field", var referenceDirectory]) { await FieldChecks.Run(referenceDirectory); return; }
var clock = Stopwatch.StartNew();
int count = 0;
void Test(string label, bool valid)
{
    if (!valid) { if (Environment.GetEnvironmentVariable("DEP_ALL")=="1") { Console.WriteLine("FAIL  " + label); return; } throw new Exception("FAIL " + label); }
    Console.WriteLine($"PASS  {label}"); count++;
}
void Eq(string label, decimal? actual, decimal expected) => Test($"{label} = {actual:G29}", actual == expected);
void Reject(string label, Action action)
{
    try { action(); } catch (ArgumentException) { Test("Reject " + label, true); return; }
    Test(label, false);
}
var folder = Path.Combine(Path.GetTempPath(), "dep-tests-" + Guid.NewGuid());
Directory.CreateDirectory(folder);
ScheduleChecks.Unit(Test);
PlacementChecks.Run(Test);
InventoryChecks.Run(Test,Reject);
VerticalChecks.Run(Test,Reject);
HeightChecks.Run(Test,Reject);
await ReliabilityChecks.Run(Test,folder);
await ExportChecks.Run(Test,Reject,folder);
await ReadinessChecks.Run(Test,Reject,folder);
await MetricChecks.Run(Test,folder);
await OcrChecks.Run(Test);
CorrectionChecks.Run(Test,Reject);
await EdgeChecks.Run(Test,Reject);
DefectChecks.Run(Test,Reject);
DimensionChecks.Run(Test);
QualityChecks.Run(Test);
ReadingChecks.Run(Test);
ReferenceChecks.Run(Test);
GeometryChecks.Run(Test,Reject);
RoomDetectionChecks.Run(Test);
SceneChecks.Run(Test);
ReviewChecks.Run(Test);
FloorHeightChecks.Run(Test,Reject,folder);
ScanFrameChecks.Run(Test);
HierarchyChecks.Run(Test,folder);
OcrCandidateChecks.Run(Test);
await HeightWindowChecks.Run(Test,Reject);
await ClickedHeightChecks.Run(Test,Reject,folder);
TableChecks.Run(Test);
ReadingTableChecks.Run(Test);
await RoomLinkChecks.Run(Test);
JoinChecks.Run(Test);
await JoinChecks.Pages(Test,folder);
await PerformanceChecks.Run(Test,folder);
var pageIndex=SheetIndex.Read(2,"LEVEL 02 FLOOR PLAN 1:50 1/4\" = 1'-0\"");
Test("mixed scale references",pageIndex.Scales.Contains("1:50") && pageIndex.Scales.Contains("1/4"));
Test("floor index",pageIndex.Levels=="LEVEL 02" && pageIndex.Types=="FLOOR PLAN");
var expenses=new JobCosts{Expenses=[new("Delivery",100),new("Insulation",123)]};
Eq("itemized expenses",expenses.Additional(0,0),223);
Reject("negative expense",()=>(expenses with {Expenses=[new("Delivery",-1)]}).Additional(0,0));
var edits=new History();
var before=new Project{Name="Before"};
var after=before with {Name="After"};
edits.Save(before,after,_=>{});
Eq("history undo",edits.Move(after,false,_=>{}).Name=="Before"?1:0,1);
Test("history redo",edits.Move(before,true,_=>{})==after);
var issued=after with {Revisions=new Revision[1]};
edits.Save(after,issued,_=>{});
Reject("revision history barrier",()=>edits.Move(issued,false,_=>{}));
Board[] alternatives=[new("Short",4,8,10),new("Long",4,12,16)];
SheetChoice Best(Objective mode)=>SheetOptions.Rank(12,8,alternatives,mode,16,16,0,5,1)[0];
Test("cheapest wall sheets",Best(Objective.Material).Material==30);
Test("least excess",Best(Objective.Waste).WasteArea==0);
Test("installed cost includes seams",Best(Objective.Installed).Board.Name=="Long");
Test("access and framing exclusions",SheetOptions.Rank(20,9,alternatives,Objective.Waste,20,9,0,0,0).Length==0);
var specs=Specification.Read(1,"W1 2 LAYERS 5/8\" TYPE X GWB UL U419\nW1 ONE LAYER 12.7 MM REGULAR GYPSUM BOARD\nP2 ½″ MOISTURE-RESISTANT DRYWALL").ToArray();
Test("assembly number and listing",specs[0] is {Assembly:"W1",Reference:"UL U419",Layers:2,Product:"Type X"});
Test("competing assemblies",Specification.Review(specs)[0].Contains("competing"));
Test("unicode product",specs[2].Product=="Moisture resistant" && specs[2].Thickness=="1/2\"");
var notes=PlanEvidence.Read(3,"BEDROOM 2 CLG HT 2438 MM\nBEDROOM 2 WALL HEIGHT 9'-0\"\nOFFICE ACT").ToArray();
Test("metric height",notes[0].Height==7.99869m);
Test("conflicting heights",PlanEvidence.Advice(notes,"Bedroom 2")[0].StartsWith("Conflicting"));
Test("acoustic reference",PlanEvidence.Advice(notes,"Office")[0].Contains("acoustic"));
var pitch=new Trace(Guid.NewGuid(),1,true,[new(0,0),new(10,0),new(10,10),new(0,10)],0,1,[]){RisePer12=9};
Eq("9 in 12 ceiling",pitch.Quantify(new(new(0,0),new(10,0),10)).Ceiling,125);
try
{
    string path = Path.Combine(folder, "test.db"), copy = path + ".backup", pdf = Path.Combine(folder, "Practice.pdf");
    Documents.WriteSample(pdf);
    if (args.Contains("--sample")) File.Copy(pdf, "Samples/Practice.pdf", true);
    var p = Documents.Sample(true);
    Eq("feet and fractional inches", Feet.Parse("5' - 2 1/2\""), 5m + 2.5m / 12);
    Eq("inch fraction", Feet.Parse("1/2\""), .5m / 12);
    Eq("decimal feet", Feet.Parse("8.5"), 8.5m);
    Reject("invalid inches", () => Feet.Parse("2' 12\""));
    Reject("invalid denominator", () => Feet.Parse("1/0\""));
    var e = p.Calculate();
    var layered = p with {
        Catalogue = [new Board("Type X", 4, 12, 20)],
        Terms = new Terms(SheetCost: 10, LabourCost: 0.4m, Supply: true, Method: Pricing.Markup),
        Traces = [p.Traces[0] with { FaceA = [1, 0] }, p.Traces[1]]
    };
    var expanded = layered with { Extras = new JobCosts(.30m, 50, 2, 782, 7) { Supplies = [new Supply("Tape", 200, 5)] } };
    Eq("hanging all layers plus three packages", expanded.Calculate().Direct, 800m);
    Eq("sequenced crews", expanded.Calculate().FastWeeks, 2m + 451m / 18000 / 2);
    Reject("fixed rate extras", () => (p with { Extras = expanded.Extras }).Calculate());
    var review = expanded with { Address = "Test site", Customer = "<script>", Terms = expanded.Terms with { Tax = 5 } };
    var snapshot = Revision.Create(review, "Quotation", "A101", "July", "On completion", "Scope", "Test", 0);
    snapshot.Verify();
    Test("escape customer text", snapshot.Html.Contains("&lt;script&gt;") && !snapshot.Html.Contains("<script>"));
    Reject("altered snapshot", () => (snapshot with { Html = "other" }).Verify());
    Reject("change without reference", () => Revision.Create(review, "Change order", "A101", "July", "Due", "Scope", "Test", 0));
    var shortRun = p.Traces[0] with { Points = [new Pt(0, 0), new Pt(120, 0)], Height = 4, Openings = [] };
    var shortRuns = p with { Traces = [shortRun, shortRun with { Id = Guid.NewGuid(), Points = [new Pt(0, 100), new Pt(120, 100)] }] };
    var pooled = WallOrder.Plan(shortRuns).Single();
    Eq("separate short walls", pooled.Separate, 2);
    Eq("pool cuts across walls", pooled.Pooled, 1);
    var cut = Layout.Compare(12, 8, new Board("Regular", 4, 8, 10));
    Eq("reuse two four-foot tails", cut.Horizontal, 3);
    Eq("full height boards", cut.Vertical, 3);
    var layersQuote = layered.Calculate();
    Eq("finish only exposed faces", layersQuote.Area.Installed, 451);
    Eq("net area across all layers", layersQuote.Materials.Sum(x => x.Area), 782);
    Eq("round by product", layersQuote.Sheets, 24);
    Eq("mixed board costs", layersQuote.Boards, 320);
    Eq("cost with finishing once", layersQuote.Subtotal, 500.40m);
    Eq("asymmetric faces", (layered with { Traces = [layered.Traces[0] with { Sides = 2, FaceB = [1] }] }).Calculate().Materials.Sum(x => x.Area), 993);
    Reject("bad catalogue reference", () => (layered with { Catalogue = [] }).Calculate());
    Reject("empty layer stack", () => (p with { Traces = [p.Traces[0] with { FaceA = [] }] }).Calculate());
    Test("missing supplier price", (layered with { Catalogue = [new Board("Type X", 4, 12, null)] }).Calculate().Total == null);
    var door = new Opening(3, 7, 1) { Segment = 0, Offset = 9 };
    Trace WithLocations(params Opening[] items) => p.Traces[0] with { Openings = items };
    Eq("door flush with corner", WithLocations(door).Quantify(p.Scales[1]).Net, 331);
    Reject("past corner", () => WithLocations(door with { Offset = 10 }).Quantify(p.Scales[1]));
    Reject("overlap", () => WithLocations(door, door).Quantify(p.Scales[1]));
    Reject("above wall", () => WithLocations(door with { Sill = 2 }).Quantify(p.Scales[1]));
    Reject("shortened scale", () => WithLocations(door).Quantify(p.Scales[1] with { Feet = 11 }));
    Eq("stacked transom", WithLocations(door, door with { Sill = 7, Height = 1 }).Quantify(p.Scales[1]).Deduction, 24);
    Eq("adjacent doors", WithLocations(door, door with { Offset = 6 }).Quantify(p.Scales[1]).Deduction, 42);
    var legacy = System.Text.Json.JsonSerializer.Deserialize<Opening>("""{"Width":3,"Height":7,"Count":1}""");
    Test("old opening retains deduction", legacy == new Opening(3, 7, 1));
    Eq("feet per drawing unit", p.Scales[1].Factor, .025m);
    Eq("wall perimeter ft", e.Area.Length, 44);
    Eq("gross wall sq ft", e.Area.Gross, 352);
    Eq("door deduction sq ft", e.Area.Deduction, 21);
    Eq("net walls sq ft", e.Area.Net, 331);
    Eq("ceiling sq ft", e.Area.Ceiling, 120);
    Eq("installed sq ft", e.Area.Installed, 451);
    Eq("Level 4 labour sale CAD", e.FinishSale, 383.35m);
    Eq("selling subtotal", e.Subtotal, 383.35m);
    Test("unentered costs stay unknown", e.Labour == null && e.Profit == null && e.Boards == null);
    Test("unset tax blocks total", e.Total == null);
    Eq("4x8 with 10% preliminary", e.Sheets, 16);
    Eq("purchasable area", e.Purchase, 512);
    Eq("4x12 at 0%", (p with { Terms = new(4, 12, 0) }).Calculate().Sheets, 10);
    Eq("exact sheet multiple", Estimate.For(new(0, 0, 0, 96), new(Waste: 0), new()).Sheets, 3);
    var wall = p.Traces[0];
    var two = (wall with { Sides = 2 }).Quantify(p.Scales[1]);
    Eq("two faces opening", two.Deduction, 42);
    Eq("two faces net", two.Net, 662);
    Eq("wall height", (wall with { Height = 9 }).Quantify(p.Scales[1]).Gross, 396);
    Eq("recalibrated ceiling", p.Calibrate(2, p.Scales[2] with { Feet = 6 }).Calculate().Area.Ceiling, 30);
    Calibration one = new(new(0, 0), new(1, 0), 1);
    Eq("diagonal", Geometry.Measure([new(0, 0), new(3, 4)], false, one), 5);
    Eq("concave polygon", Geometry.Measure([new(0, 0), new(2, 0), new(2, 1), new(1, 1), new(1, 2), new(0, 2)], true, one), 3);
    Reject("crossing polygon", () => Geometry.Measure([new(0, 0), new(2, 2), new(0, 2), new(2, 0)], true, one));
    Reject("zero calibration", () => { _ = new Calibration(new(), new(), 12).Factor; });
    Reject("missing scale", () => (p with { Scales = [] }).Calculate());
    Reject("reversed duplicate", () => p.Add(wall with { Id = Guid.NewGuid(), Points = wall.Points.Reverse().ToArray() }).Calculate());
    Reject("oversized door", () => (wall with { Openings = [new(3, 9, 1)] }).Quantify(one));
    Reject("excessive area", () => (wall with { Openings = [new(4, 8, 12)] }).Quantify(p.Scales[1]));
    Reject("three faces", () => (wall with { Sides = 3 }).Quantify(one));
    Reject("negative price", () => new Terms(SheetCost: -1).Validate());
    Reject("100% margin", () => new Terms(Profit: 100, Method: Pricing.TargetMargin).Validate());
    Reject("rate plus material", () => new Terms(Supply: true).Validate());
    Reject("export without tax", () => Documents.Export(p, path + ".pdf"));
    var t = new Terms(4, 8, 10, 10, .40m, 10, 20, 5, Pricing.TargetMargin, true);
    var q = p with { Terms = t };
    var m = q.Calculate();
    Eq("labour cost", m.Labour, 180.40m);
    Eq("board cost", m.Boards, 160);
    Eq("direct cost", m.Direct, 340.40m);
    Eq("overhead", m.Overhead, 34.04m);
    Eq("cost", m.Cost, 374.44m);
    Eq("target margin sale", m.Subtotal, 468.05m);
    Eq("profit", m.Profit, 93.61m);
    Eq("actual margin", m.Margin, 20);
    Eq("equivalent markup", m.Markup, 25);
    Eq("tax", m.Tax, 23.40m);
    Eq("customer total", m.Total, 491.45m);
    Eq("markup sale", (q with { Terms = t with { Method = Pricing.Markup } }).Calculate().Subtotal, 449.33m);
    Eq("round half up", Estimate.Money(1.005m), 1.01m);
    var store = new Store(path);
    using (var stream = File.OpenRead(pdf)) store.Save(q, stream);
    var reopened = new Store(path);
    Test("reopen project and recalculate", reopened.Load(p.Id).Calculate() == m);
    Test("customer index", reopened.List().Single().Customer == p.Customer);
    using var memory = new MemoryStream(); reopened.Extract(p.Id, memory);
    Test("original PDF identical", File.ReadAllBytes(pdf).SequenceEqual(memory.ToArray()));
    store.Backup(copy);
    store.Save(q with { Name = "Changed" });
    Test("edit persists", store.Load(p.Id).Name == "Changed");
    var rollback = Store.Restore(copy, path);
    Test("restore project", store.Load(p.Id).Name == p.Name);
    Test("pre-restore safety copy", new Store(rollback).Load(q.Id).Name == "Changed");
    Reject("inconsistent save", () => store.Save(q with { Name = "Not saved", Pages = 0, Scales = [], Drawing = null, Traces = [] }));
    Test("transaction rolled back", store.Load(p.Id).Name == p.Name);
    var badBackup = path + ".broken";
    File.Copy(copy, badBackup);
    using (var db = new Microsoft.Data.Sqlite.SqliteConnection("Data Source="+badBackup+";Pooling=False"))
    {
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = "UPDATE drawing SET sha='broken'";
        command.ExecuteNonQuery();
    }
    Reject("changed backup drawing", () => Store.Restore(badBackup, path));
    Test("damaged backup leaves projects intact", store.Load(p.Id).Calculate() == m);
    var fixedPrice = p with { Terms = new(SheetCost: 19, LabourCost: .33m, Overhead: 15, Tax: 0) };
    Eq("fixed selling rate unaffected by expense", fixedPrice.Calculate().Subtotal, 383.35m);
    Eq("labour-only excludes boards", fixedPrice.Calculate().Direct, 148.83m);
    Eq("custom 54 inch sheets", (p with { Terms = new(4.5m, 12, 10) }).Calculate().Sheets, 10);
    Eq("custom selling rate", (p with { Profile = new(FinishRate: .90m) }).Calculate().FinishSale, 405.90m);
    Test("missing board price blocks supply sale", (q with { Terms = t with { SheetCost = null } }).Calculate().Total == null);
    Test("missing labour blocks margin sale", (q with { Terms = t with { LabourCost = null } }).Calculate().Total == null);
    var sampleSale = path + ".sample.pdf";
    Documents.Export(fixedPrice, sampleSale);
    if (args.Contains("--sample")) File.Copy(sampleSale, "Samples/Level4-Example.pdf", true);
    var estimate = path + ".pdf";
    Documents.Export(q, estimate);
    Test("PDF output", File.ReadAllBytes(estimate).AsSpan(0, 5).SequenceEqual("%PDF-"u8));
    using (var doc = await Blueprint.Open(s => { using var file = File.OpenRead(pdf); file.CopyTo(s); }))
    {
        Test("PDFium sees two pages", doc.Count == 2);
        Test("index D1 once per sheet", (await doc.Tags(CancellationToken.None)).Count(x => x.Context.StartsWith("D1 ")) == 1);
        Test("search door reference", (await doc.Search("d1", CancellationToken.None)).Single().Page == 1);
        Test("search room across pages", (await doc.Search("Room 01", CancellationToken.None)).Count == 2);
        var endpoints = await doc.Vertices(1);
        Test("vector corner on plan", endpoints.Any(point => point.Distance(new Pt(250, 180)) < .1));
        var plan = await doc.Render(1);
        var ceiling = await doc.Render(2);
        var scanned = BuildingScan.Detect(plan, p.Scales[1]);
        Test("one automatic room", scanned.Count == 1 && Math.Abs(scanned[0].Area-120)<2);
        Test("doorway detected", scanned.Single().Gaps.Any(g => Math.Abs(g.Width-3) < .25m));
        var blank = new Raster(Enumerable.Repeat((byte)255, 40000).ToArray(),100,100,1);
        Test("blank sheet",BuildingScan.Detect(blank,new Calibration(new(0,0),new(100,0),1)).Count==0);
        var rectangle = new Space([new(0,0),new(400,0),new(400,400),new(0,400)],100,[]);
        var neighbor = new Space([new(420,0),new(820,0),new(820,400),new(420,400)],100,[]);
        var empty = p with { Traces = [], Catalogue = [new Board("Moisture resistant",4,8,18)] };
        var rooms = new RoomSelection[] {
            new(1,"Bath",rectangle,8,1,0,[new Opening(3,7,1){Segment=1,Offset=2}]),
            new(1,"Hall",neighbor,8,0,0,[]) };
        Eq("opposite shared faces",BuildingTakeoff.Shared([rectangle,neighbor],p.Scales[1]).Single().Length,10);
        var paired = BuildingTakeoff.Mirror(rooms,p.Scales[1]);
        Eq("opposite offset",paired[1].Openings.Single().Offset,5);
        Test("mirror is idempotent",BuildingTakeoff.Mirror(paired,p.Scales[1])[1].Openings.Length==1);
        var takeoff = BuildingTakeoff.Apply(empty,paired);
        Eq("both sides of through door",takeoff.Calculate().Area.Deduction,42);
        Eq("two rooms exposed finish",takeoff.Calculate().Area.Installed,798);
        var finish=FinishTakeoff.Measure(takeoff,new(){FastenersPerFoot=1,ExtraBead=5});
        Eq("closed inside angles",finish.Inside,64);
        Eq("matching ceiling angles",finish.CeilingAngles,80);
        Eq("extra bead",finish.Bead,5);
        var scenario=finish.For(new(5,1.2m,.4m,400),[new("Skim coating",5,100)]);
        Eq("skim hours",scenario.Hours["Skim coating"],7.98m);
        Eq("level packages",scenario.CompoundPackages,2);
        Eq("level five skim",scenario.Skim,798);
        Eq("level zero skim",finish.For(new(0,0,0,null),[]).Skim,0);
        Eq("bathroom wall product",takeoff.Calculate().Materials.Single(x=>x.Product.Name=="Moisture resistant").Area,299);
        Test("rescan replaces generated measurements",BuildingTakeoff.Apply(takeoff,paired).Traces.Length==4);
        Reject("protect existing manual traces",()=>BuildingTakeoff.Apply(p,paired));
        var combined = BuildingTakeoff.Apply(empty,[..paired,rooms[0] with { Page=2,WallBoard=-1 }]);
        Eq("two floors and ceiling only",combined.Calculate().Area.Installed,898);
        Test("rescan preserves other floors",BuildingTakeoff.Apply(combined,paired).Traces.Length==5);
        var guided = GuidedRoom.Fit(plan, wall.Points[..4], p.Scales[1], endpoints);
        Test("guided practice perimeter", Math.Abs(Geometry.Measure([.. guided.Corners, guided.Corners[0]], false, p.Scales[1]) - 44) < .1m);
        var corrected = GuidedRoom.Resize(guided.Corners, p.Scales[1], 12, 10, plan.Ratio);
        Eq("printed area", Geometry.Measure(corrected, true, p.Scales[1]), 120);
        Reject("off-page resize", () => GuidedRoom.Resize(corrected, p.Scales[1], 200, 10, plan.Ratio));
        Reject("blank guided room", () => GuidedRoom.Fit(new Raster(new byte[40000], 100, 100, 1), wall.Points[..4], p.Scales[1]));
        var found = RoomFinder.Find(plan, new Pt(350, 290));
        Test("room with doorway", found.Corners.Zip(wall.Points).All(pair => pair.First.Distance(pair.Second) < 1));
        var flat = RoomFinder.Find(ceiling, new Pt(350, 290));
        Test("ceiling area within one percent", Math.Abs(Geometry.Measure(flat.Corners, true, p.Scales[2]) - 120) < 1.2m);
        Reject("seed on wall", () => RoomFinder.Find(plan, new Pt(250, 290)));
        Test("4:3 aspect ratio", plan.Ratio == 0.75 && ceiling.Ratio == 0.75);
        Test("raster budget", plan.Width * plan.Height <= 14000000 && plan.Width <= 4800 && plan.Height <= 4800);
        bool Dark(Raster r, int x, int y)
        {
            int i = ((int)Math.Round(y * r.Height / 750.0) * r.Width + (int)Math.Round(x * r.Width / 1000.0)) * 4;
            return r.Pixels[i + 2] < 70 && r.Pixels[i + 1] < 160;
        }
        Test("pixel locations of four reference dots", wall.Points.Take(4).All(v => Dark(plan, (int)v.X, (int)v.Y)));
        Test("door gap on floor plan only", !Dark(plan, 490, 580) && Dark(ceiling, 490, 580));
        Test("interior blank", !Dark(plan, 350, 290));
        bool rejected = false;
        try { await doc.Render(3); } catch (ArgumentException) { rejected = true; }
        Test("out of range page blocked", rejected);
    }
    bool corrupt = false;
    try { using var invalid = await Blueprint.Open(s => s.Write("invalid bytes"u8)); }
    catch (ArgumentException) { corrupt = true; }
    Test("corrupt PDF blocked", corrupt);
    using (var bid = await Blueprint.Open(s => { using var file = File.OpenRead(estimate); file.CopyTo(s); }))
    {
        Test("PDF estimate reopens as one page", bid.Count == 1 && (await bid.Render(1)).Height > 0);
    }
    if (args.Contains("--sample")) File.Copy(estimate, "Results/TestEstimate.pdf", true);
    Console.WriteLine($"{count} checks passed | {clock.ElapsedMilliseconds} ms | process peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / 1048576.0:F1} MiB");
    Console.WriteLine($"{System.Runtime.InteropServices.RuntimeInformation.OSDescription} | .NET {Environment.Version} | synthetic fixture only");
}
finally { Directory.Delete(folder, true); }
