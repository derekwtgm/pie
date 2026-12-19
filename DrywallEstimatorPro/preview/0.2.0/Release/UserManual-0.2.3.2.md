# Drywall Estimator Pro 0.2.3.2 — User Manual

Development preview for Windows 11 x64. Unsigned. Back up your projects before installing. Every automatic result needs your review before you quote.

The pictures in this manual are real: the window pictures were taken by the app's own Windows test on the build machine, and the PDF pages are exports from that run. They show the test project after the test's edits, not the worked example totals.

## 1. Install and check

- **Installer:** double-click DrywallEstimatorPro-0.2.3.2-Setup.exe. Start the app from the Start menu.
- **Portable:** right-click the Portable ZIP, choose Extract All, then double-click DrywallEstimatorPro.exe.
- No other software is needed: no .NET, PDF reader, Python or account. Everything stays on your computer.
- 60-second check: choose **Open worked example**. The total must read 451.00 sq ft installed, 16 preliminary sheets and $383.35 before tax at the Level 4 rate of $0.85 per sq ft. If it does not, stop and report it. The header must read 0.2.3.2.

![The worked example in 0.2.3.2: 451.00 sq ft and 16 sheets (window picture from the Windows test run).](manual-img/01-worked-example.png)

## 2. What is new in 0.2.3.2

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

The Windows test reads a synthetic wide sheet with real Windows OCR and, through the same note reader Auto heights uses, checks that "CLG HT 9'-0"" comes back as a 9 ft ceiling at the right position. On 32 real held-back pages (a scanned Winnipeg set for two infill houses, and a retail set drawn with outlined text), OCR read the text but misread inch marks and slashes (EL. 124-0' for EL. 124'-0", TIO ROOF for T/O ROOF). No usable height was found. Pages that carry a text layer from the scanner are not sent to OCR at all.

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

## 8. 3D preview

**3D preview** draws the current page: walls rise to their recorded heights and profiles, gable faces sit on their eave, ceilings are drawn flat at their level. It is for spotting wrong geometry only. It was not improved in 0.2.3.2.

![3D preview of the test project's first page (window picture from the Windows test run).](manual-img/03-3d-preview.png)

## 9. Canadian and metric drawings

- A bare number is read as millimetres or metres only when the drawing set itself is clearly metric (scales like 1:100, values like 2400 MM or grouped digits like 10 000). Otherwise it is labelled "unit not printed" and never used as a height.
- Elevations such as T/O SLAB 100.000 and T/O WALL 103.050 are datums. A difference between two of them (3.050 m = 10.007 ft) is worked out only when both are on the same sheet in the same unit system, and an absolute elevation is never used as a wall height.
- Ceiling tags (GWB-1 2700) take their meaning from the legend on that page, or from a code defined the same way everywhere in the set. A code is never assumed to mean the same thing in another package. A tag with no legend is listed as "tag not in legend"; use a Finish tag meaning correction if you know what it is.
- Acoustic tile ceilings are never counted as drywall and never set a wall height.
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
| 9'-0" CLG, CLG HT 8'-0", CEILING: 2700 MM, BEDROOM 2 9'-0" CLG, BATH 7'10"x4'4" C.H.7'7", floor-to-ceiling height 8'-0", 8'-6" CLEAR | Ceiling height (room name kept) |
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

- Projects saved by 0.2.0 and 0.2.3 open with their quantities unchanged. This is checked on every build with a real 0.2.0 database and a 0.2.3 database. 0.2.1 to 0.2.3.1 use the same database layout but were not tested separately.
- 0.2.3.2 upgrades the project database once and keeps an untouched copy first. If the upgrade finds a project it cannot read, it stops and leaves your database as it was.
- Older builds do not know the new fields (acceptances, surface types, evidence, corrections, high work method). Do not go back to an older build after using them.

## 14. Limits you must know

**How well automatic heights work on drawings it has never seen.** The test used 20 Canadian and US drawing sets (359 pages) held back from development. The answer key was prepared by AI readers and checked by a second AI pass. No estimator has verified it yet, so treat the percentages as approximate.

- Overall, Auto heights found 119 of 761 heights printed as ordinary text with a value (15.6%). 0.2.3.1 found 75 (9.9%). Counting every height in the answer key, including those drawn as outlines, scanned, or only partly in the text, it found 119 of 1,546 (7.7%).
  - Ceilings: 54 of 171 (31.6%), the same as 0.2.3.1.
  - Level markers: 64 of 477 (13.4%), up from 4.4%.
  - Wall, plate and structure notes: 1 of 113 (0.9%).
- Most heights on a new drawing set will still be Missing and must be entered by hand.
- Of the 368 readings it produced on those pages, 119 matched the key (32.3%). 0.2.3.1: 55.1%.
  - Setting aside readings that repeat a value already matched on the same page (the key lists a note once even when the drawing prints it four times), the figure is 42.0%. 0.2.3.1: 61.0%.
  - The extra readings are mostly site spot elevations and repeated level markers. These are shown as evidence and never become a height by themselves, but they make the evidence list longer. About 20 were ceiling or top-of-wall readings that did not match the key, and those can be proposed as heights: check them.
  - Before one project (s1-007) was moved to development, the same frozen build found 17.5% and 28.5% of its readings matched, on all 21 held-back projects.
- On the 9 drawing sets that were held back for 0.2.3.1 and then used to develop 0.2.3.2, it found 33.5% of heights printed as text with a value. On the same sets 0.2.3.1 found 8.4% (the 0.2.3.1 section below gives 7.8%, counting every key statement). The gap between 33.5% and 15.6% shows how much of the improvement was specific to the development drawings.
- Section 16 targets:
  - **Measured and missed:** wall 80%, ceiling 85%, elevation 85% and overall 80% recall, and 95% precision.
  - **Not measured on real drawings:** area error (≤5%) and cross-sheet (90%). Cross-Sheet-Validation-Results.csv gives a stand-in figure instead: how often a height printed on several sheets was found on all of them (12.7% of 126).
  - **Zero applied contradictory slopes:** enforced by regression checks, not measured on real drawings.
  - **Regression 100%:** met, 825 of 825 checks pass.

**Reading**
- Heights printed as outlined text (letters drawn as lines), on pages that carry any real text, are not read. OCR only runs on pages with no text at all.
  - In the held-back set, one retail package had 45 heights drawn this way (38 with a value). Across the 20 sets, 522 key heights were not in the page text at all.
  - A scanned Winnipeg set for two infill houses had a small text layer on every scanned sheet, so its 65 scanned heights and slopes were never sent to OCR.
- **OCR on real scans did not produce usable heights.** On a GitHub Windows build machine, Windows OCR was forced on 32 real pages from two held-back sets (17 scanned pages and 15 outlined-text pages, 4 of which have no text layer; 100 heights and 3 roof slopes with a value in the key). It read 6,036 lines in 55 seconds. Not one height or slope was recognised. Typical misreadings were EL. 124-0' for EL. 124'-0", TIO ROOF for T/O ROOF, and IJ/S OF TRUSS. On these drawings, expect OCR to give you nothing, and enter heights from scanned sheets by hand.
- OCR readings are Low and start unticked. A second OCR sheet never raises confidence. OCR uses the Windows OCR languages installed for your Windows account. Each page is read in tiles and can take several seconds.
- Wall heights given only as dimension strings on sections are rarely read (the wall result above).
- A storey name next to a door height on elevations (SECOND FLOOR beside 6'-8") can still be read as a level marker. It is never used as a height.
- Finish tags such as GWB-1 2700 are used only when the set's own legend says what the tag means. Without a legend they are listed as "meaning unknown" and never applied. Acoustic tiles are never counted as drywall.
- An elevation printed without a unit (Top Plate EL 230.59) stays "unit unconfirmed" until the drawing set's own dimensions settle it as metric or imperial. Elevations are never used as wall or ceiling heights. This was found while scoring the held-back set and fixed afterwards. The project that showed it is counted as development, not as part of the independent result.

**Using the results**
- Click-to-source works for heights applied in 0.2.3.2. Heights from older versions have no stored source position.
- Reading corrections stay in one project. They match a reading by its exact text (and page and position if you set them). A reworded note on a new revision is not matched.
- High work: one method per job, and every amount starts blank. "Area above the height" is calculated from each wall's own geometry. Ceilings with no recorded level, and sloped ceilings whose eave is below the height, are listed as "not checked" for you to add by hand.
- The 3D preview was not improved in 0.2.3.2. It is still a simple sketch of one page.
- Speed: tested on a Linux development machine and a GitHub Windows Server build machine only. Not tested on a Windows 11 PC with an i7 13th gen, RTX 4060 Ti and 16 GB.
- Only one interactive smoke test runs on Windows (window drawing, saving, export, screenshots). Mouse and keyboard editing is not driven automatically.
- Unsigned development preview. Back up your projects before opening them.

**Earlier limitations that 0.2.3.2 changes**
- Metric ceiling tags with a legend (ACT-1, GWB-1, SWC-1) are now read. Raised and stacked fractions are kept at full precision.
- Scanned pages are read by OCR when they have no text layer.
- Differences between compatible elevations (100.000 m to 103.050 m = 10.007 ft) and dimensions printed between two level markers are now calculated. An absolute elevation is never used as a wall height.
- High work is no longer whole-face only.

Known-Limitations.md lists the limits of earlier versions that still apply.
