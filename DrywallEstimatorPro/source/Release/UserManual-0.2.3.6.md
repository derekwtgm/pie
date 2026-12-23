# Drywall Estimator Pro 0.2.3.6 — User Manual

Development preview for Windows 11 x64. Unsigned. Back up your projects before installing. Every automatic result needs your review before you quote.

The pictures in this manual are real: the window pictures were taken by the app's own Windows test on the build machine, and the PDF pages are exports from that run. They show the test project after the test's edits, not the worked example totals.

## 1. Install and check

- **Installer:** double-click DrywallEstimatorPro-0.2.3.6-Setup.exe. Start the app from the Start menu.
- **Portable:** right-click the Portable ZIP, choose Extract All, then double-click DrywallEstimatorPro.exe.
- No other software is needed: no .NET, PDF reader, Python or account. Everything stays on your computer.
- 60-second check: choose **Open worked example**. The total must read 451.00 sq ft installed, 16 preliminary sheets and $383.35 before tax at the Level 4 rate of $0.85 per sq ft. If it does not, stop and report it. The header must read 0.2.3.6.

![The worked example in 0.2.3.6: 451.00 sq ft and 16 sheets (window picture from the Windows test run).](manual-img/01-worked-example.png)

## 2. What is new in 0.2.3.6

- **Scan building warns you.** Doubtful outlines are dashed and carry a red **check** label. Scroll down to the room list for the reason. Each doubtful room needs its own tick before it can be saved. Rooms you leave out need nothing.
- **Find room** cuts walled-off corners and closets out of a room, and gives fewer warnings on good outlines.
- **No warning is not a guarantee.** On new drawings, 7 of 45 Find room outlines without a warning were more than 25% off, mostly bathrooms (section 14). Compare the area with the plan every time.
- **Ceiling plans.** On sheets titled as a ceiling plan, Auto heights reads tags with the finish on one line and the height on the line below (GWB with 9'-0" under it), and heights marked AFF, @ or +/-. GWB 9'-0" written on a single line is not used as a height. Check that a height is not the sample in the legend.
- **Window and door heights.** A dimension lettered as a window, sill, door, guard or counter is no longer read as a wall height.
- **Wall heights must still be entered by hand.** The app found none of the printed ones on the new drawings.
- The project database is the same as in 0.2.3.3 to 0.2.3.5.

![Scan building review: a sound room and a doubtful one with a wall inside. The page is a drawn test room layout (window picture from the Windows test run).](manual-img/12-scan-review.png)

![The room list further down the same window: the reason in red, and the tick the doubtful room needs (window picture from the Windows test run).](manual-img/13-scan-review-list.png)

### What was new in 0.2.3.5 (still current)

- **Find room warns you.** It now uses the drawing scale and compares its outline with a scan of the page. If something does not add up, the review window says so in red, weak edges are drawn in orange, and you must tick **I checked this outline and its area against the plan** before you can save. If a plan is too small or unclear, it refuses.
- **Scan building** no longer takes a dimension line beside a tub or stall for a wall.
- **More level markers** are read: L1, B1, GARAGE, ROOF, 2ND FLOOR, names and values printed as separate texts, and values in feet and metres together. Levels are evidence only and never become a wall or ceiling height by themselves.
- **Check plate heights taken from elevations** against the drawing.
- The project database is the same as in 0.2.3.3 and 0.2.3.4.

![The Find room warning: the reason in red, and the box to tick before saving (window picture from the Windows test run).](manual-img/10-room-warning.png)

![The same warning on the plan: the outline is purple and the edge that does not follow a wall is orange. The page is a drawn test room (window picture from the Windows test run).](manual-img/11-room-warning-plan.png)

### What was new in 0.2.3.4 (still current)

- **Ceiling tags with a tolerance** (CH: 12'-0" +/-, 9'-0" ± CLG) are read. The drawing itself calls the value approximate, so the row is never rated above Medium and the reason tells you to measure on site before ordering.
- **More ceiling and level notes**: a room or storey name in front (P2 LIVING CEILING 9'-0"), C.H : 9'-0" F.F, AT 2743mm AFF, and storey ceiling levels (LEVEL 2 CEILING), which are shown as evidence only.
- **Metric sets that print door sizes in feet** (3'0"x6'8") are no longer read as imperial. A bare level such as LEVEL 2 13.81 is shown as metres, marked "m or ft unconfirmed". Check the unit.
- **Dimension lines**: when the levels printed at both ends do not agree with the dimension, those end words are not used, and the note says why.
- **Scan building** keeps thin double-line walls, so fewer rooms run into their neighbours.
- **Find room** looks past beds, furniture, dimension strings and labels, and measures to the inside face of most walls. It can return an outline far too large. Read the area in the review window every time (section 14).
- The project database is the same as in 0.2.3.3.

### What was new in 0.2.3.3 (still current)

- **3D model** of each page, built from your measurements: walls with their openings cut out, sloped and vaulted ceilings as real planes, curved walls. Rotate, zoom, pan, isolate a room or one measurement, and click a face to find it on the drawing. Every face's area is compared with the estimate (section 8).
- **Review dashboard**: how many measurements are confirmed, not reviewed, missing a height or in conflict, with filters, and a live preview of what a corrected height would do to area, sheets, price and crew weeks before you save anything (section 15).
- **Project hierarchy**: project, building, floor, suite, room, wall, face, layer and opening, and ceilings with their planes, bulkheads and soffits (section 16).
- **Dimension lines**: vertical dimensions on sections and elevations (floor to ceiling, floor to plate, floor to floor) are now read from the drawing's linework, with the words at each end. A dimension that disagrees with the drawing scale is not used (section 17).
- **OCR suggestions**: when OCR reads TIO for T/O, IJ/S for U/S or drops a foot or inch mark, the app offers the corrected reading beside the raw text. A suggestion is never applied until you pick it (section 4).
- **Pages with a bad text layer** (scrambled fonts, a scan with a scanner text layer, lettering drawn as lines) are now also sent to OCR. The text layer is kept.
- **Run Performance Test** times your own computer on synthetic 10 to 250 page drawing sets and saves a CSV (section 18).
- **Fixes**: high work on gable-end walls is measured from the eave you entered (5.1); an accepted problem lapses when the drawing, scale, wall or a later correction changes what it was accepted on, and the history says why (5.2); rooms with the same name in different suites are told apart by the suite in the note, and a note that does not say which suite sets neither (5.3).
- Scans are faster on computers with several cores: pages are read in parallel, and a second scan of the same drawing reuses the text already read.
- The first time 0.2.3.3 opens your project database it upgrades it to version 3 and keeps an untouched copy beside it (projects.db.before-v3-….depbackup). A real 0.2.0 database and a real 0.2.3.2 database are upgraded on every build and must keep their quantities.

### What was new in 0.2.3.2 (still current)

- **Safer exports.** Before a customer PDF is made, the app lists every open problem: height conflicts, ambiguous room names, missing or unconfirmed heights, duplicate measurements, missing assembly references, unplaced openings, pages at different scales, unmeasured pages, and high work it could not judge. You can fix them, accept one with a written note, or make an **internal preliminary** PDF marked NOT FOR CUSTOMER.
- **Contradictory slopes are never applied.** Two different slopes for one ceiling make it a Conflict, whatever order they are stored in.
- **Rooms with the same name** (two BEDROOM 2s on one storey) are marked Ambiguous instead of guessed.
- **Surface types.** Finish area is split into walls, gable-end walls, bulkhead sides, flat, sloped and vaulted ceilings, bulkhead undersides, soffits and other surfaces. The split always adds up exactly to the total.
- **Canadian drawings.** Metric level markers (LEVEL 1 85000, 10 000 T/O LEVEL 1, T/O SLAB 100.000), metric ceiling tags read through the drawing's own legend (GWB-1 2700 = gypsum, ACT-1 = acoustic tile, never drywall), raised and stacked inch fractions, and vertical dimensions printed between two level markers on a section.
- **Scanned pages.** Auto heights now reads pages with no embedded text using Windows' built-in text recognition (OCR). These readings are marked OCR and never rated above Low. On the real scanned drawings tested so far it found no usable heights (section 14), so expect to enter heights from scans by hand.
- **Click to source.** Every applied height remembers the file, page and position of its note. The Review queue can open that page and ring the note.
- **High work methods.** Whole surface, area above the height, a fixed amount, or a percentage. One method per job, so the premium is never charged twice. Nothing is added until you enter an amount.
- **Reading corrections.** Tell the app a reading is wrong, give the right value, or say what a finish tag means. Corrections stay in that project only.
- Projects saved by 0.2.0 and 0.2.3 were tested and open with their quantities unchanged. 0.2.1 to 0.2.3.1 use the same database layout but were not tested separately. The first time 0.2.3.2 opens your project database it keeps an untouched copy beside it (projects.db.before-v2-….depbackup).

## 3. Before you export: the readiness check

Choose **Export PDF**. If anything is open, a list appears instead of the PDF:

| Item | What it means | What to do |
|---|---|---|
| Height conflict | Notes on the drawings disagree | Confirm the height in Heights, then lock it |
| Ambiguous room | Two rooms share the name the note uses | Confirm which room, or enter the height |
| Missing height | No height was found on the drawings | Enter it from the drawings in Heights and lock it |
| Unverified height | Read automatically and not yet confirmed | Check it against the drawing and lock it, or accept with a note |
| Duplicate measurement | Two traces cover the same area | Remove one, or accept with a note if both faces are real |
| Assembly reference | Some measurements have a wall or ceiling type and others don't | Add the type or accept |
| Unplaced opening | An opening from the inventory is not on a wall | Place it or accept |
| Pages at different scales | Calibrations differ by more than 1% | Recheck calibration |
| Unmeasured pages | Plan pages with nothing traced | Accept if the scope excludes them |
| High work not checked | Ceilings the allowance could not judge | Add them by hand |

- **Accept with a note** records your reason and the date. If the measurement changes later, the acceptance lapses and the item comes back.
- **Internal preliminary** makes a PDF with a red NOT FOR CUSTOMER band and a second page listing open and accepted items. Use it for your own review only.

![An internal preliminary export: the red band says it is not for a customer.](manual-img/internal-1.png)

![Page 2 of the internal preliminary lists the finish area by surface type and every open item.](manual-img/internal-2.png)

![A customer estimate once nothing is open.](manual-img/estimate-1.png)

## 4. Auto heights on scanned pages (OCR)

1. Choose **Auto heights** as before. Pages with text are read first.
2. Pages with no text are sent to Windows OCR one at a time ("Reading scanned page 7 with OCR…"). Cancel stops at any time.
3. The page is read in overlapping tiles so small notes on large sheets are not shrunk away. Each line keeps its position on the page.
4. OCR readings show "read by OCR". A height found only by OCR is **Low** and starts unticked: OCR can read 6 for 8. A second sheet read by OCR never raises a height to High.
5. If Windows OCR is not available (no OCR language installed, or PowerShell blocked by your IT policy), the status line says so and the scanned pages are skipped; nothing else changes. Windows OCR uses the languages installed under Settings > Time & language > Language & region.

6. **Suggestions.** OCR often reads TIO for T/O, IJ/S for U/S, 9-O for 9'-0", or drops the foot mark (EL. 124-0"). For these the app adds a suggested reading next to the raw one, for example "EL. 100'-0" [OCR read "EL 100-0""; missing foot mark]", marked "OCR correction candidate (unconfirmed)". Suggestions never appear in Auto heights. To use one, open **Heights** on the measurement, choose **Scan embedded text across sheets**, pick the suggestion and save: it is saved as Low with the raw text in its evidence.
7. Pages whose text layer cannot be trusted (scrambled font characters, a scan with a scanner text layer, or lettering drawn as lines with no text) are now read by OCR as well. The page's own text is kept.

The Windows test reads a synthetic wide sheet with real Windows OCR and, through the same note reader Auto heights uses, checks that "CLG HT 9'-0"" comes back as a 9 ft ceiling at the right position. On 32 real held-back pages (a scanned Winnipeg set for two infill houses, and a retail set drawn with outlined text), OCR read the text but misread inch marks and slashes (EL. 124-0' for EL. 124'-0", TIO ROOF for T/O ROOF). In 0.2.3.2 no usable height was found. In 0.2.3.3, on the same 32 pages, the suggestions found 8 of 72 heights with a value (11%), all of them level markers whose foot mark OCR had dropped; plain OCR readings still found none.

## 5. Where did this height come from? (click to source)

- Every height applied by Auto heights or picked in Heights records its sources: file, page, position on the page, how it was read (PDF text or OCR), confidence, and the note text.
- In **Review queue**, select a measurement: the evidence is listed under the list. Tick **Go to the drawing note the height came from** and choose Locate. The app opens that page, zooms to the note and draws a magenta ring around it.
- If you change the height by hand afterwards, the old evidence is no longer shown for it.

![Click to source: the app opened page 2 and ringed the note behind the ceiling height. The status line names the note, how it was read and its confidence.](manual-img/02-height-source.png)

## 6. High work allowance

Open **Labour, supplies & schedule**. Choose one method and enter the height above which it applies:

| Method | Charged | Enter |
|---|---|---|
| Whole surface | rate × whole net face of walls whose top is above the height, and whole ceilings above it | rate per sq ft |
| Area above the height | rate × only the part of each wall above the height, worked out from the wall's top line; openings deduct only their part above it; ceilings above the height count whole | rate per sq ft |
| Fixed amount | the amount once, if any surface is above the height | amount in CAD |
| Percentage | % of your own finishing rate (plus your hanging rate if entered) on the high area | percentage |

![The two area methods on one wall. The red line is the height you enter.](manual-img/high-work.png)

- Only one method can hold an amount. Entering a rate under the fixed method, for example, is refused, so the premium cannot be added twice.
- Every field is blank by default. The app never supplies a rate, amount or percentage.
- Use markup or margin pricing to include it in the price. The Level 4 rate stays $0.85 per sq ft and crew production stays 12,000 to 18,000 sq ft per week for a crew of 2 unless you change them.
- Sloped ceilings whose eave is below the height, and ceilings with no level, are counted as "not checked" so you can add them yourself.

## 7. Reading corrections

When Auto heights misreads something, correct it once for the whole project:

1. In **Auto heights**, choose **Correct a reading…**.
2. Pick the reading, then what to do: **Ignore this reading**, **Use a corrected value** (enter the height), or **Finish tag meaning** (gypsum board, acoustic tile or other finish).
3. Choose where: this reading only (same page and position) or every reading with the same text in this project.
4. Write why. The reason and date are kept with the rule.
5. Run Auto heights again. Each rule is listed at the top with the number of readings it changed.

- **Review corrections…** lists the rules and removes the ones you tick.
- Rules are saved inside the project. They never change another project. A corrected OCR reading is no longer held at Low, because you supplied the value.

## 8. 3D model

Choose **3D model** on the toolbar. The window has two tabs: **3D model** and **Sketch** (the simple drawing from earlier versions).

- **Walls** rise from the floor to their recorded height or profile, one face per segment. Doors and windows with a position are cut out (round heads as true arcs). Openings without a position are listed as "deducted, no position to draw".
- **Sloped and vaulted ceilings** are drawn as sloped planes. Where two sloped ceilings share an edge, that edge is the ridge. Otherwise the plane rises from its longest edge. The plan does not record which way a slope runs, so the model says "direction inferred": the area is the same either way, but check the picture against the sections.
- **Curved walls** are drawn as a curved strip.
- **Mouse:** left-drag to rotate, right-drag (or Shift-drag) to pan, wheel to zoom. **Reset view** goes back to the start.
- **Click a face** to select it: the panel shows its measurement, face area, openings cut, and the estimate's figure for it. **Isolate room** and **Isolate measurement** hide everything else; **Show all** brings it back. **Show on drawing** opens the drawing page with that measurement selected.
- **Walls and gables** and **Ceilings** tick boxes show or hide each kind.
- **Reconciliation:** the top of the panel gives the drawn total and the estimate total, and the list gives each measurement with its difference. A difference above 0.1% means the model and the estimate disagree: report it.

![3D model of a sloped ceiling on the test project. The panel shows drawn and estimate areas agreeing (0.000%) and that the slope direction was inferred (window picture from the Windows test run).](manual-img/04-3d-model.png)

![A vaulted room: two sloped planes meet at their shared ridge, with the gable-end walls below (window picture from the Windows test run).](manual-img/07-3d-vault.png)

## 9. Canadian and metric drawings

- A bare number is read as millimetres or metres only when the drawing set itself is clearly metric (scales like 1:100, values like 2400 MM or grouped digits like 10 000). Otherwise it is labelled "unit not printed" and never used as a height.
- Elevations such as T/O SLAB 100.000 and T/O WALL 103.050 are datums. A difference between two of them (3.050 m = 10.007 ft) is worked out only when both are on the same sheet in the same unit system, and an absolute elevation is never used as a wall height.
- Ceiling tags (GWB-1 2700) take their meaning from the legend on that page, or from a code defined the same way everywhere in the set. A code is never assumed to mean the same thing in another package. A tag with no legend is listed as "tag not in legend"; use a Finish tag meaning correction if you know what it is.
- A ceiling the app recognises as acoustic tile is never counted as drywall and never sets a wall height. Watch ceiling-plan tags with no finish named (9'-0" AFF alone): they are taken as drywall even where the plan shows a tile grid.
- Fractions are kept at full precision (9'-1 1/8" = 9.09375 ft), including small raised or stacked fractions.

## 10. Reference: automatic heights (from 0.2.3.1, still current)

### Step by step

1. Import the full drawing package. Calibrate each plan page and trace walls and ceilings as before (Scan building, Guide room, Wall, Ceiling).
2. Choose **Auto heights**. The app reads every page in the background. Choose Cancel to stop; nothing changes.
3. Read the list. Each row shows the measurement, its status, the current height, the proposed height, the reason and each source note with its page number.
4. High and Medium rows start ticked. Low rows, and measurements whose height you entered by hand (including heights confirmed in 0.2.3), start unticked. Conflict and Missing rows cannot be ticked.
   Bulkhead sides, gable and other profiled faces, and vault planes are not listed: change them with their own tools.
5. The bottom line shows installed area and sheets before and after the ticked changes.
6. Choose **Apply ticked**. One Undo reverses the whole change.
7. Use **Heights** on any measurement to check or change it, and tick **Lock** once you have confirmed it against the drawings.

### What the app reads

| Printed on the drawing | Read as |
|---|---|
| 9'-0" CLG, CLG HT 8'-0", CEILING: 2700 MM, BEDROOM 2 9'-0" CLG, BATH 7'10"x4'4" C.H.7'7", floor-to-ceiling height 8'-0", 8'-6" CLEAR | Ceiling height (room name kept; +/- marks it approximate) |
| WALL HT 16'-0", PARTITION HEIGHT 14'-0", T.O. WALL 12'-0" A.F.F. | Wall height |
| T.O. WALL 9'-1 1/8" (no A.F.F.), T.O. PLATE 9'-1 1/8", PLATE HT 8'-1" | Top of wall or plate (only a low-confidence wall height) |
| PONY WALL @2'7", KNEE WALL, FOUNDATION WALL @4'0" | Short wall (flagged; trace it separately) |
| U/S STRUCTURE, U/S JOISTS, U/S BEAMS, UNDERSIDE OF ROOF FRAMING | Underside of structure |
| BULKHEAD @ 6'9", B/H 7'-6" A.F.F., DROPPED CLG, SOFFIT | Bulkhead (flagged; trace it separately) |
| ACT CLG, SUSP. CLG, T-BAR, CLG (ACT) 9'-0", ACOUSTICAL CLG | Acoustic ceiling (flagged; never drywall and never a wall height) |
| 6:12 VAULTED CLG, SLOPED CLG 4 IN 12 | Ceiling slope |
| 6/12 ROOF PITCH, 10° roof (any line naming the roof) | Roof slope (never applied to a ceiling) |
| VAULTED / CATHEDRAL / SLOPE CEILING, OPEN TO BELOW, STAIRCASE VOID, VOID TO LOBBY BELOW | Flags for you to measure |
| OPEN TO ABOVE | Double-height space flagged (walls and ceiling are taller here) |
| LEVEL 2 24.866, MAIN FLOOR 100'-0", FIN. FLR. 0'-0", RL 22.000, FL 13.75 | Level markers (floor-to-floor shown for context only) |
| T.O. WALL EL. 112'-0", CLG EL. 109'-0" | Elevations from the project datum: shown, never used as a height |

Several notes printed on one line (BULKHEAD @6'9" BULKHEAD @6'10") are read one by one. Values that are limits rather than heights (MIN. 7'-0" CLG, MAX 12'-0" CLG) are ignored, and so are clearances such as 1'-6" TO WALL. A line that gives two different slopes is ignored as ambiguous.

A marker printed above or beside its value is joined to the nearest value within about three letter heights, preferring a value below or beside it. If a value sits equally close to two markers, neither takes it. Bare two- or three-decimal elevations such as 24.866 are taken as metres and labelled "m assumed"; such values, elevations and values outside 3 to 60 ft are listed in the explanation but never proposed as a wall or ceiling height.

### How a note is matched to a measurement

- A note printed **inside the room** on the same page applies to that room's ceiling and to walls that lie on the room outline or form a closed room. When outlines are nested, the note belongs to the smallest one around it.
- A closed wall run can enclose several rooms. If a note inside it disagrees with a typical note, the row is a Conflict: split the run by room or confirm the height.
- A note that **names the room** (for example a room tag or schedule line) applies on its own page, and on another sheet only when both pages are titled with the same single storey (for example "UPPER FLOOR PLAN"). Cross-references such as "SEE BASEMENT PLAN" do not count.
- A **typical note** (TYP, U.N.O.) applies to its own page only, with low confidence, and a room-specific note overrides it. A typical note that names a room (BEDROOMS 9'-0" CLG TYP) applies only to that room name. If a typical wall height differs from a ceiling note for the room, the row is a Conflict.
- A **drywall ceiling** height can suggest a wall height (low confidence). An acoustic ceiling never does, and once an acoustic ceiling is noted in a room no ceiling note is used for its walls.

### Statuses

| Status | Meaning | Applied? |
|---|---|---|
| Confirmed | You locked it | Never changed |
| High confidence | Two or more sheets agree | Ticked |
| Medium confidence | One clear note inside the room or naming it | Ticked |
| Low confidence | Typical note, or inferred from the ceiling, top of wall, plate or structure | Unticked |
| Conflict | Applicable notes disagree (including two different slopes); all values and pages listed | Never |
| Ambiguous | The note names a room that appears more than once on that storey | Never |
| Missing | No applicable note | Never |

The app never fills a height it cannot support from the drawings. Missing and Conflict rows also go to the top of the Review queue.

## 11. Vaults, gables and bulkheads

- Trace the room's ceiling as a rectangle, select it and choose **Vault / soffit**.
- Choose Split rectangular ceiling at ridge, select the edge that crosses the ridge, and enter the rise, the run from the edge start, and the eave height.
- Leave **add the two triangular gable faces** ticked to add the gable area above the eave on both end walls. Walls traced to the eave keep their own area.
- Example: a 12 × 16 ft room, 8 ft eaves, 6 in 12, ridge along the 16 ft direction: walls 448 sq ft, gables 36, ceiling planes 214.66, total 698.66.
- For a bulkhead, trace the underside as a ceiling, then add vertical sides with the drop.

## 12. Checking heights on the drawing

- Selected measurements show their height on each point. Colour: green locked, teal high or medium, gold low, magenta conflict, red missing, orange no source, steel blue manual. Bold means over 10 ft.
- **3D preview** draws the current page. Walls rise to their recorded heights and profiles; gable faces sit on their eave. Ceilings are drawn flat at their level. Drag the slider to rotate.
- Editing a height by hand clears its automatic status (it shows as manual). A locked height stays Confirmed.
- **Scan building** will not save over pages that hold locked heights. Unlock them first or use a separate project.

## 13. Saved jobs

- Projects saved by 0.2.0, 0.2.3 and 0.2.3.2 open with their quantities unchanged. This is checked on every build with a real 0.2.0 database, a 0.2.3 database and a 0.2.3.2 database. 0.2.1 to 0.2.3.1 use the same database layout as 0.2.0 to 0.2.3 but were not tested separately.
- 0.2.3.3 and later upgrade the project database to version 3 once and keeps an untouched copy first. If the upgrade finds a project it cannot read, it stops and leaves your database as it was.
- Older builds do not know the new fields (acceptance history and what an acceptance was made on, surface types, evidence, corrections, high work method). Do not go back to an older build after using them.

## 14. Limits you must know

These are the main limits. Known-Limitations.md lists them all.

- **Heights.** On 32 drawing sets it had never seen, 0.2.3.3 found about 3 in 10 of the heights printed as text, including:
  - about 1 in 8 ceiling heights;
  - about 1 in 12 wall heights.
  Most ceiling and wall heights must still be entered by hand. On 39 other projects it had never seen, 0.2.3.6 found about 3 in 10 (0.2.3.5: 2 in 10). None of those were printed wall heights, and most of the ceiling heights were on one drawing. These figures come from an answer key prepared and checked by AI, not by an estimator.
- **Tolerance tags.** A height marked +/- is approximate on the drawing itself. Measure it on site before ordering.
- **Section dimensions.** Wall heights printed as plain section dimensions are not read.
- **Dimension lines.** On busy sections a dimension can be paired with the wrong level words. Check each dimension-line reading against the section.
- **Scanned sheets.** OCR found about 1 in 9 heights, and only level markers. Correction suggestions are never applied until you confirm them.
- **Scan building.** It can merge a room with its neighbours, or cut one short at a tub, toilet stall or counter. On 91 rooms from new drawings it found 55, and 22 of those were more than 25% off. It marked 21 of the 22 as doubtful, along with 10 rooms that were fine. Check every scanned room against the plan.
- **Find room.** On the same 91 rooms, 37 were within 5% of the measured area. Seven were more than 25% off with no warning, mostly bathrooms where a tub edge, shower opening or floor tile was taken for a wall. Two came out more than 6 times too large, both with a warning. Compare the area shown with the plan before you choose Continue. If it is wrong, cancel and use Guide room or trace by hand.
- **3D model.** It shows your measurements, not the drawing.
- **Speed.** Speed was not measured on your own PC. Use Run Performance Test (section 18).
- **Check before quoting.** Check every proposed height and room against the drawing, and run the readiness check before a customer export.

## 15. Review dashboard

Choose **Dashboard** on the toolbar.

- The top line repeats your Level 4 rate and crew production (change them under Rates). Everything is computed on your computer from the saved project; nothing is uploaded.
- A count button appears for each state that has measurements (Confirmed, High, Medium or Low confidence, Ambiguous, Conflict, Missing, Checked, Not reviewed, No height source), with the number of measurements and their area. Conflicts and ambiguous rooms are shaded red. Click a button to filter.
- Filter by **State**, **Page** and **Surface**, search any text, or tick **Open items only**.
- Select a measurement to see its height, source and evidence.
- **Try a corrected height (nothing is saved):** type a height and the panel shows the change in installed area, sheets, subtotal, total and crew weeks. Nothing changes until you use **Edit height with its evidence…**.
- **Go to the height's drawing note** opens the page and rings the note; **Show page in 3D** opens the model; **Project hierarchy…** opens section 16.
- The Heights window also shows the effect of the height you type before you save.

![The review dashboard on the test project: counts, filters, one measurement selected, and the corrected-height preview box (window picture from the Windows test run).](manual-img/05-review-dashboard.png)

## 16. Project hierarchy

From the dashboard choose **Project hierarchy…**. The tree shows Project › Building › Floor › Suite › Room › Wall › Face › Layer or Opening, and Room › Ceiling › Plane, Bulkhead or Soffit, each with its area. Select a measurement and choose **Show selected measurement on the drawing**.

- One building per project and one floor per drawing page. A suite is shown only when the room name carries a unit or suite number; otherwise "No suite". Rooms without a name are "Unassigned".
- The names in the tree come from your saved measurements and stay the same each time you open the project. Nothing new is saved.

![The project hierarchy of the test project (window picture from the Windows test run).](manual-img/06-hierarchy.png)

## 17. Dimension lines on sections and elevations

Auto heights now looks for vertical dimension lines: a vertical line with tick marks, arrows or dots at both ends, and a length lettered beside it (8'-0", 9'-1 1/2", 2438). The words at each end say what it measures:

- floor to ceiling (U/S CEILING, CLG, FIN CLG) gives a ceiling height;
- floor to plate (T/O PLATE, TOP PLATE, BRG) gives a wall height;
- floor to floor (LEVEL 2, MAIN FLOOR, T/O SLAB) gives a storey height, used as evidence only.

The length is compared with the drawing's scale. A dimension that does not agree (marked not to scale, an overridden value, or a misread) is listed but never used. Dimensions with no recognisable end words are not used, with one exception: on a sheet titled as a section, room heights dimensioned one storey above another on the same line are read as ceiling heights when at least one starts at a named floor. A dimension lettered as a window, door, sill, guard, counter or similar is not used. Check every dimension-line reading against the section: the end words are matched by position, and on busy sections the wrong words can be picked (see section 14).

## 18. Run Performance Test

Choose **Performance test** on the toolbar, tick the sizes (10, 25, 50, 100 and 250 pages) and choose Run. The app writes synthetic drawing sets, scans each one with one thread and with every core, scans again from the cache, and times the estimate and the 3D model. Results are shown and saved to Documents\Drywall Estimator Pro\Performance-<date>.csv. Nothing is uploaded. Real drawings with dense linework take longer than these synthetic pages.

![Choosing the page counts for the performance test (window picture from the Windows test run).](manual-img/08-performance-test.png)

![Results of a 10-page run on the Windows test machine. Your own computer will give different times (window picture from the Windows test run).](manual-img/09-performance-results.png)
