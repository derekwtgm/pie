# Known limitations — Drywall Estimator Pro

Read this before using automatic heights on a real job. Newest version first; earlier limits still apply unless a later section says otherwise.

## 0.2.3.6

**How well it works on drawings it has never seen.** 39 projects (Canada 26, US 13) were held back until the code was locked, then scored once. Answer keys and room measurements are Level C: prepared by AI and checked by a second AI pass, not verified by an estimator. 15 of the projects are from Winnipeg and none are from Alberta.

**Heights: enter wall heights by hand**
- Of 383 heights printed as text with a value, it found 111 (29.0%). 0.2.3.5 found 79 (20.6%). Nothing 0.2.3.5 found was lost.
- **The gain is smaller than it looks.** Of the 32 extra finds, 14 are roof slopes, 1 is a ceiling elevation, and 17 are room heights: 15 ceilings and 2 bulkheads. 8 of the 15 ceilings are the same existing plaster height on one library job.
- **It found no printed wall or plate height.** The five finds counted under walls are deck elevations.
- 33 of the 49 ceiling and bulkhead finds are on one medical office ceiling plan. Most other sets gain little or nothing.
- Levels did not improve: 43 of 123, the same as 0.2.3.5.
- Two kinds of wrong ceiling height were seen. The sample tag in a ceiling-plan legend (ACT 8'-0") was read as a room height, and so was a 6'-8" stair headroom line. Check each ceiling height against its room. (Both are refused since 0.2.3.7.)
- Ceiling tags in inches or written "E =" (ACT @ 96"), and bare metric numbers such as 2800, are not read. Ceiling tags are not read from scanned pages. (Since 0.2.3.7 heights in inches or written "E =" are read when the same line names the ceiling, such as ACT @ 96". A bare number alone is still not read.)
- A ceiling tag with no finish named is reported as a drywall ceiling even where the plan shows a tile grid. (Since 0.2.3.7 such a row is Low, starts unticked and says that the finish is not known.)
- A tag that gives only a type code (C1, C2) is shown but never applied by itself, because the app does not read what C1 means from the legend. Check the ceiling legend and enter the height. (Since 0.2.3.7 it is used when the set prints a list of ceiling types that explains the code.)

**Find room: no warning does not mean it is right**
- On 91 rooms from the new drawings it gave 79 outlines and refused 12. 37 rooms were within 5% of the area (0.2.3.5: 33) and 47 within 10% (45).
- It warned about 34 outlines (0.2.3.5: 44). 15 of those were within 10%.
- **Seven of the 45 outlines with no warning were more than 25% off (0.2.3.5: 6 of 34).** Six more were 10 to 25% off (0.2.3.5: 3).
- Four of the seven are washrooms or bathrooms: tub edges, a shower opening and floor tile lines were taken for walls. In the others, a wide closet was included, the outline landed on the room next door, or existing walls drawn in pale grey were missed.
- Two of the seven (a bathroom and a bedroom in one renovation) carried a warning in 0.2.3.5 and no longer do. The bedroom is 82% too large.
- Look hardest at bathrooms, tiled rooms, rooms with wide closets, and renovation plans with existing walls in grey.

**Scan building: safer, not more accurate**
- Its outlines have not changed. It found 55 of the 91 rooms, 23 within 5% of the area and 22 more than 25% off.
- It now marks 35 of the 55 as doubtful, including 21 of the 22 bad ones. The one it missed is a bathroom cut short at the tub. Three more unmarked rooms were 10 to 25% off.
- 10 of the 35 doubtful rooms were within 10%. On whole development pages about two in three outlines were marked, so expect many ticks.
- The scan warnings were measured with the default scan settings only, not with Fine lines or 45 degree walls. Slanted sides are not checked against walls.

**Testing**
- The Windows build runs the checks and an automatic test of the installed app, including both warning windows. Nobody has worked through these changes by hand on Windows.
- About 15 smaller rules and limits in the new room and height code have no check that fails when they are changed.
- One height scan stopped unexpectedly once on an early development build while the machine was overloaded. The cause was not found. It has not happened since. (Likely cause, found and fixed in 0.2.3.7: a text search was cut off after a quarter of a second, and on a busy computer that ends Auto heights with an error. 0.2.3.6 has this fault; if you see it, close other programs and try again.)

## 0.2.3.5

**How well it works on drawings it has never seen.** 40 projects (Canada 31, US 9) were held back until the code was locked, then scored once. Answer keys and room measurements are Level C: prepared by AI and checked by a second AI pass, not verified by an estimator. One AI reviewer of the new code opened the room reference list by mistake before the code was locked and saw one room record. Its log shows no use of it. Leaving out that drawing changes little (Find room within 5%: 34 of 76 rooms).

**Heights: enter most of them by hand**
- Of 286 heights printed as text with a value, it found 57 (19.9%). 0.2.3.4 found 36 (12.6%). Nothing 0.2.3.4 found was lost.
  - Ceilings: 11 of 106. Eight are ceiling elevations on one apartment section, which are shown as evidence and are not room heights.
  - Walls: 4 of 81. Levels: 42 of 99.
- 12 of the 21 new finds are on one drawing. On most sets nothing changed.
- 33.5% of its readings matched the key (0.2.3.4: 21.3%). Most of the rest repeat a height already counted on the same page.
- **It can read a window height as a wall height. (Fixed in 0.2.3.6 for dimensions lettered as windows.)** On one elevation, "8'-0" window height" and "9'-0" window sill height" were read as main floor plate heights. The real plate is 9'-1 1/8". 0.2.3.4 did the same. Check every plate height taken from an elevation.
- Room names over a pair of dimensions, or four-figure room numbers in one column, can still be listed as levels. They are never used as a height by themselves.
- The new level rules also run on OCR text, but that was not measured. (Measured since: on 32 scanned pages they left 4 of 15 level suggestions. This also affects 0.2.3.6 and is corrected in 0.2.3.7.)

**Find room**
- On 80 rooms from the new drawings it gave 75 outlines and refused 5. 36 rooms were within 5% of the area and 44 within 10%.
- It warned about 36 outlines. 14 of those were within 10%, so a warning does not mean the outline is wrong.
- **No warning does not mean it is right.** Of 39 outlines without a warning, 6 were 10 to 25% off and 3 were more than 25% off: two bathrooms at about half size, and one where a click was refused and the test's second click, 2 to 3 ft away, outlined a small shaft beside the room.
- Seven outlines still came out at 3.3 to 16 times the real area. All seven carry a warning.
- It can miss a partition drawn as one heavy line or a very light grey fill, and it does not recognise double-line walls 1 ft thick or more (it then warns or refuses). (Partly fixed in 0.2.3.6: double-line walls up to about 1.35 ft thick and partitions drawn as one heavy line are recognised, and a partition drawn as a pale fill gives a warning.)
- An L-shaped room can come out as its full rectangle. Use Guide room for shapes that are not rectangles.
- A wrong page calibration weakens these checks. Each click now takes about a second, longer on large sheets, and the window waits.

**Scan building gives no warnings (it does since 0.2.3.6)**
- It found 46 of the 80 rooms (0.2.3.4: 49). 19 were within 5% (0.2.3.4: 19), so it did not improve on new drawings.
- 16 of the 46 were more than 25% off, the worst 16 times too large, and nothing on screen says so. Check every scanned room against the plan.

**Testing**
- The Windows build runs the checks and an automatic test of the installed app, including the new warning window. Nobody has worked through these changes by hand on Windows.
- A few exact limits in the room and level rules have no check that fails when they are changed, such as the 15% disagreement limit when it is tightened and the largest roof pitch accepted (24:12).

## 0.2.3.4

**No fresh test.** Every 0.2.3.4 figure comes from drawings that were looked at while the changes were made. The last figures on drawings the app had never seen are the 0.2.3.3 ones below. All answer keys are Level C: prepared by AI, checked by a second AI pass, not verified by an estimator.

**Find room can be far too large**
- Find room now gives an outline in many places where it used to refuse. It is not given the drawing scale, so it cannot tell when an outline is too big. (Since 0.2.3.5 it is, and it warns.) **Read the area in the review window every time before accepting.**
- On 54 reference rooms it gave 53 results (0.2.3.3: 21). The median area error is 7.1% (0.2.3.3: 52.2%), and 24 are within 5% (0.2.3.3: none).
- Seven of the 53 came out at about twice the real area or more: two rooms on faint hotel plans at 14 and 16 times, a classroom at 4 times, a small room at 2.9 times, a mechanical room at 2.4 times and two bathrooms at about 2 times.
- It always draws a rectangle. Use Guide room for other shapes. (Since 0.2.3.5 it can leave out walled-off corners. An L-shaped room can still come out as its full rectangle.)

**Scan building**
- It found 39 of the 54 rooms (0.2.3.3: 33). The median area error is 3.4% (0.2.3.3: 2.8%), and 24 are within 5% (0.2.3.3: 20).
- Tub rims, toilet-stall partitions and counters drawn as double lines can now be taken for walls and cut a room short: a rear bath by 52% and a women's washroom by 66%, both right in 0.2.3.3. One mechanical room is no longer found.
- Two small rooms still come out merged with a neighbour or too large (+164% and +85%).
- Room detection was tuned and measured on the same 54 rooms.

**Reading heights**
- The new note forms raised heights found from 29.2% to 37.2% on the 0.2.3.3 test drawings, which they were written from (ceilings 12.6% to 39.5%). On 48 other drawing files they changed nothing.
- On a new answer key for those 48 files (287 pages), 0.2.3.3 found 10.7% of the heights printed as text with a value, and 9.2% of its readings matched the key. 0.2.3.4 finds 20.1%, and 17.2% match. The whole gain is on one metric set, the one that exposed the door-size mistake. On the other 47 files nothing improved.
- When a set does not clearly show metric or feet, a bare level such as 13.81 is shown as metres and marked "m or ft unconfirmed". An imperial set whose only feet-and-inch text is door sizes now falls in this group too. Check the unit.
- An approximate (+/-) height is never rated above Medium. An acoustic ceiling note printed over two lines can be read as an ordinary ceiling.
- Most readings that do not match the key are bare spot elevations on one site plan (EL. 44.0'). The key counts a few of these as real floor levels, so they are not filtered out.

**Testing**
- The Windows build runs the checks and an automatic smoke test of the installed app. Nobody has worked through these changes by hand on Windows.
- (Fixed in 0.2.3.5.) Five parts of the new room detection have no check that fails when they are removed: ink measured against the paper colour, the light-line fallback, moving a click off a hairline, the 2 ft minimum for thin walls, and the exact cost of passing over a wall line.

## 0.2.3.3

**How well it works on drawings it has never seen.** The test used 32 Canadian projects (40 drawing sets, 337 keyed pages) held back from development, scored with the recognizer frozen. The answer key and the room takeoffs were prepared by AI readers and checked by a second AI pass (Level C). No estimator or design professional has verified them, so treat the percentages as approximate. Full detail is in Blueprint-Validation-Report.pdf.

- Heights printed as text with a value: Auto heights found 237 of 812 (29.2%). 0.2.3.2 found 20.8% on the same pages.
  - Ceilings: 27 of 215 (12.6%). 21 of the 27 are on one vaulted home.
  - Walls: 11 of 128 (8.6%).
  - Level markers: 199 of 469 (42.4%).
- 62.0% of its readings on those pages matched the key. The rest are mostly repeated level markers and spot elevations, shown as evidence.
- Most ceiling and wall heights on a new drawing set will still be Missing and must be entered by hand.
- On the 20 projects of the 0.2.3.2 test, 0.2.3.3 keeps every height 0.2.3.2 found and adds 19.
- Missed targets: wall 80%, ceiling 85%, OCR 75%, F1 85%, area error 5%, material error 5%. Met: geometry 0.1% on test shapes, and regression.

**Reading**
- Ceiling tags written with a tolerance, such as CH: 12'-0"+/-, are not read. (Read since 0.2.3.4.)
- Wall heights printed as plain section dimensions, with no level or plate words at either end, are not read.
- Dimension lines pair a dimension with the words at its ends by position. On busy sections the wrong words can be picked. One validation set paired 6'-10 1/2" with two levels 15.84 ft apart. Check every dimension-line reading against the section.
- The reading classes did not remove anything on the validation drawings. Site grades and spot elevations are classed Contextual, so they stay in the evidence list.
- Sheet numbers were read on about 4 in 10 pages, and about 6 in 10 printed references were found. References are shown as evidence only. A height on a section is not carried to the rooms on the plan.

**Scanned drawings (OCR)**
- On 32 real scanned pages, Windows OCR found 8 of 72 heights (11.1%), all through the new correction suggestions, and all level markers. Expect to enter most heights from scanned sheets by hand.
- Correction suggestions are never applied by themselves. Each keeps the raw OCR text, and you confirm it in Heights › Scan embedded text across sheets. A ceiling or wall height picked there from OCR is saved as Low confidence, or as Confirmed if you lock it. (Before 0.2.3.7 it was saved as Medium, or High when picked on two sheets.) Plate, joist and EL. suggestions cannot be picked as a height: type it yourself.
- Only Windows OCR is used. Tesseract and RapidOCR were benchmarked but are not part of the app. No machine-learning model is part of the app.

**Rooms and takeoffs**
- On 54 real rooms, Scan building found 33. The median area error of those it found was 2.8%, and 20 were within 5%.
- Scan building can merge a room with its neighbours: one 149 sq ft room came out at 1,353 sq ft. Check every scanned room against the plan.
- Find room stops at furniture, hatching and other ink inside the room. On the rooms Scan building missed, it was 52% off at the median. Trace those rooms by hand or use Guide room. (Improved since 0.2.3.4: furniture, dimension strings and labels are passed over. See the 0.2.3.6 section for what still stops it.)
- No new wall or room detection was added in 0.2.3.3.

**3D model and dashboard**
- The 3D model is drawn from your measurements, not from the drawing. Openings without a position are listed as "deducted, no position to draw". Returns are added to the area and listed as "counted, not drawn".
- Where a sloped ceiling has no shared ridge, the slope direction is inferred from its longest edge, and the panel says so.
- The dashboard's correction preview uses your own rate and crew settings, and saves nothing until you apply the correction.

**Speed and testing**
- Performance was measured in a Linux container and on a GitHub Windows build machine only. It was not measured on your Windows 11 PC (i7 13th gen, RTX 4060 Ti, 16 GB). Use Run Performance Test on the toolbar to measure it.
- PDF text extraction still reads one page at a time inside the PDF library. It is about 60% of scan time.
- Windows UI testing is a smoke run with screenshots. Mouse and keyboard editing is not driven automatically.
- One of 23 deliberate faults was not caught by the checks: it sits behind a guard that no input reaches.
- Unsigned development preview. Back up your projects before opening them.

## 0.2.3.2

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
- Heights printed as outlined text (letters drawn as lines), on pages that carry any real text, are not read. OCR only runs on pages with no text at all. (Since 0.2.3.3 pages with an unreadable or very small text layer are also sent to OCR, and since 0.2.3.7 scans whose text was added invisibly by a scanner.)
  - In the held-back set, one retail package had 45 heights drawn this way (38 with a value). Across the 20 sets, 522 key heights were not in the page text at all.
  - A scanned Winnipeg set for two infill houses had a small text layer on every scanned sheet, so its 65 scanned heights and slopes were never sent to OCR.
- **OCR on real scans did not produce usable heights.** On a GitHub Windows build machine, Windows OCR was forced on 32 real pages from two held-back sets (17 scanned pages and 15 outlined-text pages, 4 of which have no text layer; 100 heights and 3 roof slopes with a value in the key). It read 6,036 lines in 55 seconds. Not one height or slope was recognised. Typical misreadings were EL. 124-0' for EL. 124'-0", TIO ROOF for T/O ROOF, and IJ/S OF TRUSS. On these drawings, expect OCR to give you nothing, and enter heights from scanned sheets by hand.
- OCR readings are Low and start unticked. A second OCR sheet never raises confidence. OCR uses the Windows OCR languages installed for your Windows account. Each page is read in tiles and can take several seconds.
- Wall heights given only as dimension strings on sections are rarely read (the wall result above).
- A storey name next to a door height on elevations (SECOND FLOOR beside 6'-8") can still be read as a level marker. It is never used as a height.
- Finish tags such as GWB-1 2700 are used only when the set's own legend says what the tag means. Without a legend they are listed as "tag not in legend" and never applied. The height of an acoustic tile ceiling is never used for drywall.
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

## 0.2.3.1 automatic heights

- Auto heights reads vector text only. Scanned pages and outlined text are not read. Heights printed without a recognised label are not read either, even when they are text: bare numbers on section and elevation dimension strings, and level or elevation tags whose label or unit is not recognised (LEVEL 1 85000, T/O SLAB 100.000, MAIN FLOOR LEVEL 49.50'). (Changed since: 0.2.3.2 reads scanned pages with OCR and these three level markers, as evidence only, and 0.2.3.3 reads some vertical dimension strings.)
- A note is tied to a trace only when the note sits inside that room's outline on the same page, carries the same room name on the same storey, or is a "typical" note on the same page. Notes on a different sheet are matched only by room name. (Since 0.2.3.7 the area number that Scan building puts in front of a room name is left out when names are compared; before that, notes naming a room did not reach scanned rooms. Only measured rooms are counted, so a second room of the same name that is not measured does not make the row Ambiguous.) Grid lines, callout bubbles and detail references are not followed.
- "High confidence" means two or more different sheets agree. It does not prove the height is right for the whole room, for every face or for every revision. Always review before quoting.
- Bare numbers with two or three decimals (for example 3.050) are treated as metres. On level, floor, plate, top-of-wall and structure notes they are flagged "m assumed" and shown as context only. On ceiling and wall notes they are not read at all. (Since 0.2.3.2, on a set that is clearly metric or imperial, a bare plate, top-of-wall or structure value with two decimals can be proposed as a Low wall height: check that it is a height above this floor.) Apart from that, none of these, nor EL elevations, geodetic or level datums, ever become wall or ceiling heights. Auto heights does not subtract a floor elevation from a structure or top-of-wall elevation. In Height review you can select one top-of-wall note and one floor note to calculate the difference yourself. (Since 0.2.3.7 both must be on the same sheet and in the same unit system, and Auto heights itself subtracts the floor marker from a structure, plate, ceiling or bulkhead elevation printed above it in the same column. Those heights are Low and start unticked.)
- A note joins the smallest traced outline around it. If only an outer perimeter is traced, every note inside it is compared, and disagreements become Conflicts.
- Plan titles give a page its storey. Pages without a recognised plan title (for example sections and schedules) give none, so room-name notes there match only on their own page.
- Plate, top of wall (without AFF) and structure notes can only give a Low confidence wall height, and only for values from 3 to 40 ft written in feet-inches, with a printed unit, or as a bare number when the set is clearly metric or imperial. A top-of-wall note marked AFF is used directly. Bulkheads, acoustic ceilings, open-to-below and vault notes produce warnings, not heights.
- The resolver never fills in a height that the drawings do not state. Traces with no evidence keep their current height and are marked Missing only if they have no recorded source.
- Conflicts are not applied. Locked and sloped-profile traces are never changed by Auto heights.
- The gable tool needs a rectangular vault outline with equal eaves. Hips, dormers, unequal eaves and clipped gables must be drawn by hand.
- The 3D preview is a simple isometric sketch for checking. It does not show openings, layers or finishes, and you cannot edit in it. (Since 0.2.3.3 this is the Sketch tab. The 3D model tab beside it shows openings cut out.)
- The high-work allowance is off until you enter both a rate and a height. No rate is supplied. It is charged per sq ft of finished surface, not per board layer. It applies to the whole net face (after openings) of a wall whose highest point is above the height, and to the whole ceiling above it, not just the part above that height. A sloped ceiling's ridge is not stored, so sloped ceilings with the eave below the height, and ceilings with no level, are counted as "not checked" for you to add by hand.
- Scan building refuses to save over pages that hold locked heights.
- On nine Canadian drawing files held back for testing, Auto heights found 44 of 564 printed height statements (7.8%): 10% of ceiling notes, 9% of level markers and 2% of wall, plate and structure notes. On the drawings used during development it found 44%. Expect most heights on a new drawing set to be Missing and entered by hand. See Blueprint-Validation-Report.pdf and Height-Recognition-Results.csv.
- Ceiling tags that give a ceiling type and a metric height (ACT-1 2800, GWB-1 2800, SWC-1 3200) are not read. In the held-back test they made up 77 of the 81 ceiling heights printed with a value in one office set. The rest were dimension strings, which are not read either.
- The storey line of a unit or room label (SECOND FLOOR, THIRD FLOOR) next to a door size (6'-8", 2'-6") or another value can be misread as a floor level. Level markers are never used as heights, so no quantity changes, but these readings clutter the evidence list.
- Inch fractions printed as small raised text can be dropped (19'-1 1/2" read as 19'-1"). Check plate heights against the drawing.

## 0.2.3 height preview

- Contractors select applicable notes and verify scope, revisions, datum and finish. No automatic building or room matching, callout resolution, scan OCR integration into Heights, complete RCP segmentation or guaranteed conflict detection. (Changed since: Heights can read scanned pages with OCR.) Page type is a keyword hint. Confidence describes selected text agreement only.
- Ceiling level is descriptive. Enter pitch separately. Vault splitting requires a rectangle, square to within one degree, and equal eave heights. Check moved edges, discontinuities, ridge lines and slopes manually. Planes and soffit sides become independent traces. No linked editing or automatic holes. (Changed since: there is a 3D model, and Vault / soffit can add the two gable faces.)
- Use a single profile for both faces. Split opposing finishes into distinct face paths where required. Openings need positions and conservative rectangular clearance. Layout and seam allowances use segment peak heights. Inspect them manually. No automatic access premiums.
- Source notes can be replaced by explicit edits. (Changed since: heights can be locked, and an open conflict is kept with its measurement.) A review flag does not certify completeness. Keep a backup and avoid opening these projects in older builds.


# Development build limitations

## 0.2.2 geometry

- Fine lines and 45° detection are optional on the selected pages. Light fixtures, drawing borders, hatching and title blocks can appear as rooms. Door gaps can break angled walls. Entry repair looks for a single rectangular recess next to a return. If two repairs compete, measure manually. Check the shape and all openings after any repair.
- A guided fit follows visible ink and may choose the wrong wall face. Shift-click Guide room for shallow angles. Use Wall and Ceiling for manual correction. Corners and slopes on paired traces remain independently editable.
- Scan review checks same-page footprints with at least 0.01 sq ft of overlap and the same selected scope. Saved project checks are advisory. They do not detect duplicate views across pages, every omitted partition, arc overlaps or all near-parallel strokes. Recheck shafts, stairs, voids and stacked ceilings separately.
- Curved wall measures one face of a constant-radius arc. Measure the other face separately. Follow the curve for opening widths and offsets. Automated opening projection does not apply to arcs. Layout estimates developed length only. Verify material suitability, allowable bend radius and joints manually. Curved ceiling outlines and variable-radius walls need separate measurements.
- Use 0.2.2 or later with curved projects. Older versions may use the shorter straight distance between endpoints. Keep a backup.

All takeoffs need drawing review. No project-level accuracy target is established.

- Missing vector text, outlined digits, rotation or unusual schedules can leave doors untagged. Pocket, bifold, sliding, double, garage and full-height openings and archways need manual confirmation. Swing evidence is experimental. Window projections can mistake grid bubbles for tags. Sill inference requires a recognized head-height table. Confirm elevations and all opening styles. Round heads assume a semicircle. Full-height openings omit the head return.
- Inventory groups matching tags on confirmed opposing geometry. Face counts can exceed physical counts. Fragmented walls and adjacent repeated tags can still cause duplicate or missed findings. Mirroring assumes aligned opposing segments. Confirm return depths only once, including across separately edited faces. Gap review can skip unknowns. Recheck before quoting.
- The new manifest inventories source files and byte revisions. Null revisions mean no verified drawing revision. S1/S2 are filename submission identifiers. Modification dates are document metadata. Planning drawings and addenda do not demonstrate complete construction scope. Municipal links may expire. Do not redistribute source drawings.
- Category targets remain open, particularly basement developments, industrial, hospitality, commercial office, retail and restaurant. No verified Alberta addition. One reserved rotated residential page has tagged-opening references only. Six reserved files remain unscored.
- Windows-hosted smoke tests do not exercise interactive editing or confirm performance on the specified Windows 11 GPU hardware. Unsigned preview. Contracts require qualified review.
