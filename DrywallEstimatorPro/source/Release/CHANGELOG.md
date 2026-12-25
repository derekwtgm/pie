## 0.2.3.9 development preview • 25 December 2026

**Pick height (new, on the toolbar)**
- Click a height that is printed on the drawing and use it for walls and ceilings on any page. The window shows the place enlarged, what is printed there and what was read, and the area, sheets and price before and after. Nothing is ticked but the measurement you had selected.
- It reads feet and inches, inches, feet with decimals, millimetres and metres, upright or turned, also when a number is split over several pieces of text. Where no unit is printed it says what it took for granted, or lets you choose. Where several numbers stand together, at a size such as 10'x12', and at four digits that may be a room or door number, it lets you choose. A spacing, a width or a length is named and not filled in when the drawing says so right behind the number (4'-0" O.C., 3'-0" WIDE). Without that it is filled in like a height.
- What is printed as a level (T.O. PLATE 109'-1 1/8", LEVEL 2, EL.) is not filled in as a height. "Click the mark of the floor below" takes a second mark on the same page and works out the difference.
- The saved height counts as set by hand and keeps the page, the place and the words of the drawing. Undo edit takes it back.
- On a page without text, Windows text recognition reads the clicked place. Esc stops it, and after a minute it gives up. How often it is right on real scans was not measured.

**Ceiling heights from other sheets**
- Auto heights brings a ceiling height from a room finish schedule or a ceiling plan to the room with the same number and name, or to the room at the same place on the ceiling plan. The row names the sheet, and the room when it was found by number or name. It starts unticked and asks you to check that it is this room. As before, a note on another sheet that names the room together with its height can start ticked.
- Nothing is offered when the number belongs to more than one room, the names differ, the sheet shows another storey, a demolition or the existing building, or the sheets do not agree. Acoustic tile is named and not offered where the app recognises it. Often it does not: in the test most of the new heights were for tile ceilings.
- The row also says when a tile grid is clearly drawn there, when a bulkhead is printed there, when the height may be for only one part of the ceiling, and when only one of the two sheets names its storey (not for a height found by room number: check the storey yourself).
- A height printed in the room starts unticked when the schedule gives this room number another height or a tile ceiling.
- Read now: finish schedules with two rows of headings or without a column for the material, heights in a box, under a room number or beside the round quartered level mark on a ceiling plan, and ALL CEILINGS 9'-0" UON.
- Only within one PDF. A plan and a schedule in separate files are not brought together.

**Scan building**
- New window Frame the floor plans, between the plan settings and the scan. Drag a frame around each floor plan and only what is inside is scanned. Without a frame the whole page is scanned, as before. The main button of the plan settings is now called Continue.
- A reviewed page can be opened again with "Back to page …", as you left it.
- Esc, Cancel or the X in the review, and Esc during a scan, ask before reviewed pages are lost. The questions have buttons with names: go back, save the reviewed pages, or throw everything away. They name the pages that saving would leave out. Before, all pages were dropped without a question.
- When a page cannot be scanned, the reviewed pages before it are kept and you choose how to go on. Before, the scan ended and they were lost.
- A room that Find room has only with a warning is now shown as doubtful and unticked, with the reason, when its name is printed in it. Before, only the name was listed.
- When the outline of Find room is smaller than the scanned one and the rest is in no outline, the outline is marked as doubtful. Before, a grey line said so and the select button took it.

**Find room and Scan building**
- More bathrooms that end at the tub or the shower come with a warning.
- New warnings: a closet and a bedroom or living space named in one outline, a room far too large for its printed name, a side that runs through the room name, and 3 ft or more beside a corner where no wall was found.
- Coolers, linen stores, coat rooms and the like are not judged by the size of a closet.
- More outlines are marked now, also some that are right.

**Smaller things**
- The two lines under a room in the review no longer run out of the list at the right.
- Esc and the X stop Auto heights, as Cancel does. Before, the X closed the small progress window and the reading went on with no way to stop it.

**Saved jobs**
- Nothing changes in saved jobs: 213 test jobs (200 written by 0.2.3.8 and 13 from the sample databases of older versions) gave the same area, sheets, price and quotation in both versions. 202 jobs saved by 0.2.3.9 open in 0.2.3.8 with the same results.
- The database layout is unchanged (version 3). The worked example still gives 451 sq ft, 16 sheets and $383.35.

**Test on new drawings** (35 projects, scored once with the code locked)
- Ceiling heights: 29 of 165 rooms with a printed one got it (0.2.3.8: 16), 3 got a wrong one, and 2 got one although none is printed for them. All the new ones start unticked. 11 of the 18 are for tile ceilings, 4 for drywall.
- Pick height: 61 of 71 clicks on ceiling heights, 8 of 11 on bulkheads and 6 of 8 on wall heights filled in the right one. The 6 are low walls of 3.6 to 6.6 ft: no full wall height was in the test. No misread number was filled in. Of the 103 values it filled in 16 are elevations or storey heights and 2 are plain lengths.
- Find room: 48 of 87 rooms within 5% of the area and 62 within 10%, the same as 0.2.3.8. More than 25% off with no warning: 3 (3).
- Scan building: 43 within 5% (43) and 52 within 10% (51), and an outline for 63 (61).
- Bathrooms: 8 of 33 were cut off in Find room, 2 of them with no warning, the same as 0.2.3.8.
- Frames: on 8 plans they took away 115 of 263 outlines. None of the 115 was a room of the framed plan.
- Heights printed as text: 160 of 379 found (155). None of the 8 printed wall heights (low walls and a detail).
- Changed after the test: Pick height puts most fractions together that the PDF stores in pieces (7'-1 1 2" for 7'-1 1/2" and 8'-03 4" for 8'-0 3/4"). Most numbers that the PDF library tears apart (25'-8" came out as 5'-8") are repaired for Pick height, Auto heights, dimension lines, room names and the tags of doors and windows. Not every case is: see Known-Limitations.md. Of two numbers in a line that is read from the top down or upside down Pick height takes the one you click. The angles of a survey (24° 21' 09") are no longer taken for feet and inches. Of a size without spaces (10'6X5'0) the app no longer fills in the feet alone: it fills in nothing. When the size has its inch marks (3'-0"x6'-8") both numbers can be chosen. A row with a height from another sheet says when it comes from a note about gypsum board ceilings, and when the app read only the number of the room there. The window for the frames says to frame only one plan when a page shows the same floor more than once.
- Checks: 3,146, up from 2,747.
- Scanned pages were not measured again.

## 0.2.3.8 development preview • 24 December 2026

**Rooms**
- Scan building now also measures each room the way Find room does. It uses Find room's outline when that one has nothing to warn about and two more clicks in the same room give the same area. The room list says where the outline comes from and what the scan had there.
- Scan building adds rooms it used to miss. An added room can also be a balcony, a stair, a window on an elevation or a room cut through in a section, so the select button never takes one: you tick it yourself.
- Some of the room names that stand between walls but in no outline are listed in brown, at the top of the review and on the plan. The list is not complete.
- The name of a bathroom printed in one outline with a bedroom, kitchen, hall or other living space marks it as doubtful in Scan building. So do two bedrooms. Other pairs, such as KITCHEN and GARAGE or two offices, do not. Find room warns about the bathroom pairs only.
- An outline of Find room that takes in two or more outlines of the scan is marked as doubtful, with their sizes.
- Boxes of the title block at the right or lower edge of a sheet with a drawn frame are marked as doubtful, so the select button no longer takes them. On 98 development plans the button of 0.2.3.7 took 25 such boxes, 13% of the floor area it selected.
- **Fixed:** a doubtful room needs two ticks in the review, its red line and the box beside its area. With the red line alone the room was left out of the takeoff without a word (since 0.2.3.6). Now a message says so before you go on.
- **Fixed:** in the review, Enter after a typed wall height was the same as Continue. Every room not ticked yet was left out, and there is no way back to a page. Enter after a typed value no longer presses the main button in the three windows of Scan building.
- A click anywhere in a row of the room list shows that room on the plan. Before, only a click on the empty part of the row or on Gaps did. The list also stays in place while you press a tick, a box or a button in a row. Before, the first click on a tick or on Gaps did nothing when the row was cut off at the edge of the list.
- The mouse wheel no longer changes a choice by itself, in any window. When a closed list, for example of boards, was the last thing used, the wheel over it changed the choice without a word. Now it scrolls the window or list around it, where there is something to scroll.
- Esc during a scan ends it without an error message, and the status line says how the scan ended.
- Find room and Scan building leave out dimension lines whose printed size is true at the page scale, and most single coloured lines marked over a black or grey plan (navy and dark red still count as black). This needs a PDF with drawn lines and text, not a scan.
- Find room follows the open passage from a bedroom to its door.
- The button is now called "Select all rooms except red, gold, unticked doubtful and added ones".
- Scanning a page takes about one and a half times as long (typically 2.1 seconds on 98 development plans, before 1.3), and the largest plan needs 1.6 GB of memory (before 0.7 GB).

**Heights**
- GWB with a height on one line (2750 mm GWB) is offered as a drywall ceiling height on a sheet titled as a ceiling plan. On other sheets the row names it as not used.
- The high or low point of a ceiling (CEILING HEIGHT = 9'-7" UNDER RIDGE BEAM, CEILING HEIGHT (LOW END)) is named in the row and never offered as a flat height.
- These ceiling heights now start unticked: 7'-0" (2150 mm) or less, a ceiling with both a height and a slope, a height with no finish where the drawings name acoustic tile (on the same page, or in three places or more on other pages), and a drywall ceiling in a room where an acoustic or suspended ceiling is noted too, at another height or with none.
- A ceiling plan tag whose line ends in a round dot at another place is treated like one with an arrow: unticked, with the reason. More kinds of arrowheads are recognised.
- **Reading corrections:** when you correct the same reading twice, the newest correction counts. Until now the first one went on counting and the second did nothing. Where both were saved by an older version the first still counts, until you remove it or correct the reading again. A finish tag meaning and a corrected height for the same tag now both count.
- A height you corrected on a note about the high or low point of a ceiling is used. A height corrected on the elevation of an acoustic or suspended ceiling is no longer offered for a drywall ceiling.
- The list in Floor heights says when a ceiling is low and when a height was worked out from two elevations.
- When notes disagree about a ceiling, the row says that the lower one may be only a bulkhead or a lowered strip over cabinets.
- Read now: lengths in two units on dimension lines (8'-1" [2.46M]), the top of a wall minus its floor (always unticked), KNEE WALL HEIGHT = 5'-2", GWB BULKHEAD @ 2100mm TO U.S., VAULTED or CATHEDRAL alone, and SLOPED over CEILING on two lines.
- Elevations with no unit: the distances between the floors on the sheet decide between feet and metres, and the row says so.
- A height that names another storey than the sheet shows (LEVEL 2 CEILING 9'-0" on a main floor sheet) is not used. When the app does not know the storey of the sheet, the row starts unticked.
- A plate measured from a lower floor (TOP OF PLATE 19'-0" over a second floor at 11'-0") is no longer offered as the wall height. The 8'-0" above its own floor is offered instead, unticked.

**Saved jobs**
- Nothing changes in saved jobs: 213 test jobs (200 written by 0.2.3.7 and 13 from the sample databases of older versions) gave the same area, sheets, price and quotation in both versions.
- The database layout is unchanged (version 3). The worked example still gives 451 sq ft, 16 sheets and $383.35.

**Test on new drawings** (39 projects, 100 rooms from 30 of them, scored once with the code locked)
- Scan building: 43 of 100 rooms within 5% of the area (0.2.3.7: 23), and an outline for 74 (60).
- Find room: 52 within 5% (51), and more than 25% off with no warning on 3 (8). Two rooms of one apartment that 0.2.3.7 had within 10% are refused now.
- Heights: 268 of 677 printed heights found, exactly the same ones as 0.2.3.7. The new forms are hardly ever printed on these drawings. None of the 36 printed wall heights was found.
- Ticks: 5 heights started ticked on 30 plans (0.2.3.7: 9). 3 were right (6) and 2 were wrong, the same 2 as before.
- Checks: 2,747, up from 2,441.
- Scanned pages were not measured again. The automatic Windows test used to download two plan sets, one from Winnipeg and one from Somerville, Massachusetts, to try Windows text recognition on them. It no longer does, because the Winnipeg plan may not be reproduced without permission.

## 0.2.3.7 development preview • 23 December 2026

**New**
- Floor heights: type the wall and ceiling height of a drawing page once. It changes every measurement on the page that still needs a height, says what stays and why, and shows the area, sheets and price before and after. Locked, sloped, vaulted and bulkhead measurements, and those that Auto heights marked as Conflict or Ambiguous, are never changed. One Undo reverses it.
- Scan review: a button that selects every room except the red, gold and doubtful ones you have not ticked. A bathroom board chosen before the scan goes to all rooms with a bathroom name printed in them as text, and the window lists them.

**Rooms**
- Find room chooses between three readings of the same room (heavy lines, heavy and pale lines, and the page scan) by how much of each outline follows walls. It counts tubs, counters and shelves along a wall as part of the room, leaves built-in closets out of bedrooms (the window reminds you to measure closets separately, but does not say which one was left out), and no longer takes floor tile, boards or stair treads for walls.
- It asks about outlines under 15 sq ft and refuses anything under 4 sq ft or narrower than 1.5 ft.
- Scan building's outlines have not changed. Its reasons name what is left out or included, with the size.

**Heights**
- Elevations and sections: more names are read, such as T/O STEEL, U/S SOFFIT, and plates and floors with names of their own. A ceiling, plate, soffit or underside above a floor line also gives the height between them. That height is always Low and starts unticked.
- Low walls: notes such as 42" HIGH PONY WALL are listed as short walls to trace separately. They never become a room's wall height.
- Dimension lines: metres and feet with decimals (2.46 m) and fractions lettered apart (10'-1 5/8") are read. A line is left out when the elevations printed at its ends give another height.
- Scanned pages: level names with their elevations are listed as suggestions again. Since 0.2.3.5 most of them were dropped.
- Ceiling heights: more notes on ceiling plans, heights over or under their label, lists of ceiling types, room schedules, and heights in inches (ACT @ 96").
- A bare height on a ceiling plan (9'-0" AFF alone), or a ceiling named as concrete, wood or metal, is Low and starts unticked. It was taken for drywall before. A note such as 9'-0" CLG names no finish either, but it is still taken for drywall and starts ticked.
- One height in a room that the drawing marks OPEN TO ABOVE, C.H. VARIES, or vaulted with no slope printed, is Low and starts unticked. So is a ceiling plan tag with an arrow to another place, such as a beam. With a slope printed (6:12 VAULTED CLG) the height can start ticked: check that it is the low side and not the peak.
- A label and a number lettered at a right angle to each other are no longer read as one note.
- Refused now: heights that run past a whole storey, tops of site walls, limits (PROVIDE MIN. 7'-0" CLG), clearances (STAIR HEADROOM 6'-8" CLEAR), legend samples, and flat heights for vaulted ceilings.
- SUSPENDED CEILING with no tile named can be tile or drywall. Its height is not used, and the row says so.
- Notes that name a room now reach rooms from Scan building.
- Fixed: Auto heights could stop with an error on a busy computer, because a text search was cut off after a quarter of a second. This is the likely cause of the unexplained stop listed under 0.2.3.6. One page that cannot be read is now skipped instead of ending the reading.

**Checked against the manual**
- The manual, help texts and messages were compared with what the app does. 78 places did not match, and each was corrected in the app or in the text. The ones that matter most:
  - The 3D model was drawn mirrored. Areas and prices were not affected.
  - The customer PDF and the quotation name the supplies, expenses and other job items that are in the price. A high work allowance is not named.
  - The readiness check counts, for each page, the rooms that still use the wall height typed for the scan. It also lists bulkhead sides that are not in the high work allowance.
  - The Heights window refuses notes that cannot give a height, and says why.
  - Text that a scanner added to a page counts as OCR: Low and unticked.

**Saved jobs**
- Fixed: in a job with bulkheads and rooms of several heights, a change could be refused with "Surface types do not add up to the installed area", more often with metric heights. The areas were right: a check on them was too strict about the last of 28 digits. 0.2.3.2 to 0.2.3.6 have this fault.
- Project files of the test builds 0.2.1, 0.3.0 and 0.4.0 of 11 December can now be opened. Their jobs keep their areas, sheets and prices, except for a job with several PDFs. It becomes one job per PDF with the sheets rounded up in each, so together they can need more sheets and cost more. A job this version cannot calculate, such as one with a separate scale for a part of a page, is not converted: the app names it and keeps it in an untouched copy of the file.
- Area, sheets, tax and price of jobs saved with 0.2.0 to 0.2.3.6 do not change. This was compared on 200 random jobs and on databases from 0.2.0, 0.2.3 and 0.2.3.2.
- The readiness check can list more open items on an old job, and an item you accepted earlier can come back.
- The database layout is unchanged (version 3). The worked example still gives 451 sq ft, 16 sheets and $383.35.

**Test on new drawings** (39 projects, 91 rooms, scored once with the code locked)
- Printed heights found: 190 of 462 (0.2.3.6: 162). Most of the gain is levels and structure. Only 3 more ceiling heights were found, and wall heights stay at 2 of 35.
- Find room within 5%: 47 rooms (40). More than 25% off with no warning: 2 (6). Two rooms that 0.2.3.6 had right, with a needless warning, are now 12% and 38% too small with none.
- Scan building: the same outlines, 27 within 5%. One area more than 25% off has no mark (2).
- Checks: 2,441, up from 1,567.

## 0.2.3.6 development preview • 23 December 2026

- Scan building now warns. An outline is marked doubtful when a wall runs across it, a side has no wall, much of it does not follow walls, a small corner is left out, or Find room gives a different answer. Doubtful outlines are dashed and labelled "check" in red, the reason is in the room list, and each needs its own tick before it can be saved.
- Find room gives fewer warnings on good outlines, cuts walled-off corners and closets out of a room, and recognises double-line walls up to 1.35 ft thick and partitions drawn as one heavy line. If it cuts a corner of about 10 to 25 sq ft out of a room, it warns that this could be a tub or shower. It can still stop at a tub edge or miss a shower with no warning, so check every bathroom.
- Auto heights no longer reads a vertical dimension lettered as a window, sill, door, guard, counter, parapet or similar as a wall or plate height. The check of a dimension against the elevations at its ends now also works when the elevation is lettered apart from the level name, and a dimension that disagrees is refused. Two different values between the same two labels are refused too. This fixes the window heights that 0.2.3.5 read as main floor plate heights.
- Auto heights reads ceiling-plan tags (a finish such as GWB or ACT over a height, or a height marked AFF, @ or +/-; a type code such as C1 is shown but not applied by itself), notes in brackets, room heights dimensioned storey over storey on sections, more level names, and roof pitches on roof sheets.
- Tested once on 39 new projects held back until the code was locked (Level C references). Heights printed as text with a value: 111 of 383 found, 29.0% (0.2.3.5: 79, 20.6%). 14 of the 32 extra finds are roof slopes. Find room within 5% of the area: 37 of 91 rooms (0.2.3.5: 33). Find room more than 25% off with no warning: 7 (0.2.3.5: 6). Scan building more than 25% off with no warning: 1 (0.2.3.5: 22). See Blueprint-Validation-Report.pdf.
- The Windows test now opens the scan review, tries to save a doubtful room without its tick, and confirms that it is refused.
- Checks: 1,567, up from 1,387. The database is unchanged (version 3). The worked example still gives 451 sq ft, 16 sheets and $383.35.

## 0.2.3.5 development preview • 22 December 2026

- Find room now uses the drawing scale. It checks whether walls run across an outline, whether each side follows a wall, and whether a scan of the page agrees. A doubtful outline shows a red warning, orange weak edges, and a box to tick before it can be saved. Plans drawn too small to judge (under 5 pixels per foot) are refused. If no rectangle fits, the scanned outline is offered with a warning.
- Scan building no longer takes a dimension line beside a tub or toilet stall for a wall. The women's washroom that 0.2.3.4 cut 66% short is right again; the rear bath it cut 52% short is now 10% short.
- Auto heights reads level markers whose name and value are separate texts (L1, B1, GARAGE, ROOF, 2ND FLOOR, LVL 1 (EXG)), values printed in feet and metres together (read once, only when the two agree), and feet and inches lettered as two texts. A marker is accepted only with proof: an elevation word, two agreeing units, or a second level in the same column at a believable distance. A marker is evidence and is never used by itself as a wall or ceiling height.
- Dimensions between two levels: a difference of up to 1/4 inch is allowed between named levels, because levels are often rounded. Two levels from different drawings on one sheet are no longer paired.
- Tested on 40 new projects held back until the code was locked (Level C references). Heights printed as text with a value: 19.9% found (0.2.3.4: 12.6%). Find room within 5% of the area: 36 of 80 rooms (0.2.3.4: 20). Rooms more than 25% off with no warning: 3 (0.2.3.4: 33). See Blueprint-Validation-Report.pdf.
- The Windows test now opens the warning window, tries to save without the tick, and confirms that it is refused. It also checks that the tick box is on screen and the doubtful edge is marked in orange.
- Checks: 1,387, up from 1,266. The database is unchanged (version 3). The worked example still gives 451 sq ft, 16 sheets and $383.35.

## 0.2.3.4 development preview • 22 December 2026

Every figure for these changes is development data: the drawings used to measure each change were looked at while making it. No fresh held-back drawings were tested.

- Height notes with a tolerance ("CH: 12'-0\" +/-", "±") are now read. The drawing calls the value approximate, so the proposal is capped at Medium and the explanation says to measure on site before ordering.
- More printed forms: a room or storey name in front of the label (P2 LIVING CEILING 9'-0", MAIN CEILING 109'-1"), "C.H : 9'-0\" F.F", "@ F.F", "AT 2743mm AFF", LEVEL 2 CEILING and T.O. MAIN TOP PLATE. Notes such as MIN CEILING HEIGHT, SEE CLG and NOT CH are still refused.
- Dimension lines: where both end labels print an elevation and their difference does not agree with the dimension, the labels are not used, and the note says why.
- Metric drawing sets that print door and window sizes in feet and inches (3'0"x6'8") are no longer treated as imperial sets. Before this fix, "LEVEL 2 13.81" on such a set was shown as 13.81 ft; it is now shown as 13.81 m (45.31 ft) with the unit marked unconfirmed for you to check.
- Scan building keeps thin double-line walls (two 2-pixel lines a wall thickness apart), so rooms no longer leak into their neighbours through them. Find room now looks past furniture, dimension strings, labels and fixtures inside the room, counts grey-filled walls as walls, and measures to the inside face of most walls (solid black walls are still measured to their centre). It also gives an outline in places where it used to refuse, and some of those are far too large: check the area every time.
- Checks: 1,266 local checks, up from 1,227. The database is unchanged (version 3). The worked example still gives 451 sq ft, 16 sheets and $383.35.

## 0.2.3.3 development preview • 20 December 2026

- Fixed (5.1): high work on gable-end walls is measured from the eave you entered, whatever ceiling height was stored on the gable, so the same gable always costs the same ($18 in the defect example). Raised faces, windows, sloped walls and two board layers are measured from their own geometry. (Corrected in 0.2.3.7: soffit sides made with the app's own tool have no recorded level and are not in the allowance, unless the drop itself is more than the height entered.) Gables saved by an earlier version are listed for review and never altered.
- Fixed (5.2): an approval (acceptance with a note) records the drawing file, scale, geometry, readings, interpretation and status it was made on. It lapses, with the old and new values in the history, when the drawing, scale or wall changes or a correction recorded after it changes the readings. Approvals made by 0.2.3.2 hold until a later correction.
- Fixed (5.3): repeated room names in different suites (Suite A and Suite B Bedroom 2). A note naming the suite sets only that room; a note naming only "Bedroom 2" sets neither and is shown as ambiguous. The same name on another storey is not ambiguous, and one room drawn on two aligned sheets stays one room.
- Database version 3 for the fixes above. The first open keeps an untouched copy; a real 0.2.0 database and a real 0.2.3.2 database are upgraded on every build and must keep 451 sq ft, 16 sheets and $383.35.
- Recognition in six timed stages (text, page quality, height notes, dimension lines, OCR, association and filtering), each reporting its own counts and time.
- Vertical dimension lines on sections and elevations are read from the vector linework: end marks, extension lines, the lettered length, and the datum words at each end. A dimension whose length disagrees with the drawing scale is not used.
- Page quality: corrupted text layers, scans with a text overlay and outlined lettering are detected and also sent to OCR. The embedded text is kept.
- OCR correction candidates (TIO → T/O, IJ/S → U/S, missing foot and inch marks, letter O for zero). The raw OCR text is kept beside each one, and none is applied until you confirm it.
- Every reading is put in one class: Applicable, Contextual, Duplicate, Unrelated, Ambiguous or Rejected. Unrelated and Rejected readings are left out.
- Cross-sheet references: each page's sheet number and its callouts (1/A401, SECTION A-A, SEE A3.2) are read and joined to the page that carries that sheet.
- Project hierarchy: project, building, floor, suite, room, wall, face, layer and opening; ceilings, planes, bulkheads and soffits. IDs stay the same between sessions.
- 3D model: sloped and vaulted ceiling planes, openings cut from walls, curved walls, rotate, zoom, pan, isolate a room or a measurement, click a face to select it and show it on the drawing. Drawn areas are compared with the estimate for every measurement.
- Review dashboard: counts by height status, filters by state, page, surface and text, and a live preview of what a corrected height would change in area, sheets, price and crew weeks before anything is saved. Uses your Level 4 rate and crew settings; computed on your computer.
- Run Performance Test: times synthetic 10, 25, 50, 100 and 250 page sets on your computer and saves a CSV.
- Faster scans: pages are read in parallel and extracted text is cached for the session. Results are the same with any number of workers.
- Source: one complete source tree (DrywallEstimatorPro/source), checked on every Windows build against the older reconstruction. README no longer says 0.2.2.
- Measured (Blueprint-Validation-Report.pdf; Level C answer key, not estimator-verified): on 32 held-back projects, heights in the text with a value found 29.2% (0.2.3.2: 20.8%); ceilings 12.6%, walls 8.6%; 62.0% of readings matched. OCR with correction suggestions found 11.1% on 32 scanned pages (0.2.3.2: 0%). Scan building found 33 of 54 real rooms, median area error 2.8%. The regression benchmark lost nothing. The wall, ceiling, OCR, F1, area and material targets were missed. Speed was not measured on your own PC.

## 0.2.3.2 development preview • 19 December 2026

- Fixed (5.1): two different slopes for one ceiling are a Conflict whatever order the drawing stores them in. Never applied.
- Fixed (5.2): a note naming a room that appears more than once on its storey is marked Ambiguous, not guessed.
- Fixed (5.3): exports check readiness first (conflicts, ambiguous rooms, missing or unconfirmed heights, duplicates, assembly references, unplaced openings, scale differences, unmeasured pages, unchecked high work). Items can be fixed, accepted with a note (the acceptance lapses if the measurement changes) or sent to an internal preliminary PDF marked NOT FOR CUSTOMER.
- Fixed (5.4): finish area by surface type (walls, gable-end walls, bulkhead sides, flat, sloped, vaulted, cathedral ceilings, bulkhead undersides, soffits, other) always adds up exactly to the total.
- Canadian drawings: metric level markers, metric ceiling tags read through the drawing set's own legend, units inferred only from the set's own evidence, differences between compatible elevations, dimensions printed between two level markers, raised and stacked fractions at full precision.
- OCR in Auto heights: pages with no text are read by Windows OCR in tiles with positions. OCR readings are marked, never above Low, and never count as independent confirmation.
- Evidence: applied heights record file, page, position, reading method, confidence and note text. The Review queue can open the page and ring the note.
- High work: whole surface, area above the height (from each wall's geometry), fixed amount or percentage. One method per job; nothing is assumed.
- Reading corrections per project: ignore a reading, correct a value, or set a finish tag's meaning, each with a reason. Never shared between projects.
- The header now shows the real build version (0.2.3.1 showed 0.2.3).
- Database version 2: the first open keeps an untouched copy, checks every project loads, and refuses to continue otherwise. A real 0.2.0 database is upgraded on every build and must keep 451 sq ft, 16 sheets and $383.35.
- Fixed after validation: an elevation printed without a unit (Top Plate EL 230.59) on an imperial set was shown as metres. It now stays "unit unconfirmed" until the set settles it.
- Checks: 825 local checks (564 in 0.2.3.1), also run on Windows. The fixes for 5.1 to 5.4, the database upgrade, the OCR rules, the high-work methods, the correction rules, evidence and the post-freeze unit fix were each re-broken on purpose, and at least one check failed every time. The new metric-tag, dimension-string and fraction reading was not re-broken this way.
- Tested on 20 held-back projects (359 pages), scored with the recognizer frozen, against an AI-prepared answer key that has not been verified by an estimator:
  - Auto heights found 15.6% of heights printed as ordinary text with a value (7.7% of every height in the key); 0.2.3.1 found 9.9%;
  - precision fell from 55.1% to 32.3%;
  - OCR forced on 32 real scanned or outlined pages read no usable height.
  The recognition and precision targets were missed. Area error and cross-sheet were not measured on real drawings. The regression target was met. See Blueprint-Validation-Report.pdf.

## 0.2.3.1 development preview • 19 December 2026

- Auto heights: reads every page in the background (with progress and cancel), proposes a wall height or ceiling level for each measurement, shows the reason and every source note, and applies only the rows you keep ticked. One Undo reverses it.
- Recognition reads many more printed forms: value-first notes (9'-0" CLG), room tags with sizes, CLG @, plate heights, underside of structure and joists, bulkheads, soffits, dropped and suspended ceilings, slopes in x:12, x/12, x IN 12 and degrees, vault and open-to-below notes, level markers with metric or imperial elevations, typical notes (TYP, U.N.O.), Unicode fractions and quote marks. Labels and values printed as separate pieces are joined by position. Overprinted duplicates are removed.
- Notes are matched to measurements by position inside the room, by room name on the same storey, or as a typical note on the same page. Statuses: Confirmed, High, Medium, Low, Conflict, Missing. Conflicts and missing heights are recorded on the measurement and never filled in. Acoustic ceilings never set a wall height.
- Lock a confirmed height in Heights. Locked heights are never changed automatically.
- Vault / soffit adds triangular gable faces above the eave.
- Colour-coded height labels, height status in the review queue (conflicts and missing first), and a simple 3D preview of the current page.
- Optional high work allowance per sq ft above a chosen height, blank by default.
- An independent code review of the first draft reported 32 findings; 31 were confirmed, two pairs were the same problem, leaving 29 distinct problems. All were addressed before release. 17 of the 19 reading, matching and costing fixes have a check that fails on the draft code; of the other two, the allowance unit was a screen label change with no check, and ceilings with no level have a check on the released code only; 10 screen, packaging and Scan building fixes were checked by reading the code only. One is partial: sloped ceilings below the allowance height are counted as "not checked" rather than measured. Fixes include: elevations (EL) and unit-guessed values are never proposed as heights, "1'-6\" TO WALL" clearances and code minimums are ignored, CLG (ACT) is acoustic, roof pitches never slope a ceiling, stacked tags pair correctly, bulkhead sides and vault planes are never overwritten, a note counts for the smallest room around it, acoustic rooms never give walls a ceiling height, hand-entered and 0.2.3 heights start unticked, Scan building will not overwrite locked heights, and gable faces count for the high work allowance from their eave.
- More printed forms: C.H.7'7" room tags with sizes, several notes on one line, floor-to-ceiling height, 8'-6" CLEAR, pony and foundation walls, RL and FL levels, voids, SLOPE CEILING, U/S BEAMS.
- Tested on real drawings: 29 GitHub PDF files with answer keys and 35 Canadian municipal and tender PDF files. On nine Canadian files held back for testing, Auto heights found 44 of 564 printed heights, levels and related notes (7.8%), against 44% on development drawings. See Blueprint-Validation-Report.pdf.
- Checks: 564 local checks, up from 391, including a database written by the 0.2.3 build that must open with identical quantities.

## 0.2.3 development preview

Added contractor-selected height evidence, linear wall profiles, vertex labels, vault splitting and soffit sides. Updated opening clearance, layout and review. Added 116 checks and 35 field PDFs to the manifest. Read Known-Limitations.md before use.

# Drywall Estimator Pro

## 0.2.2 • 15 December 2026

- Scan building now checks for recessed entries on all four walls and either end. Gold outlines identify reconstructed entries. Verify their doorways and returns.
- Try the optional fine-line and 45-degree passes for thin walls and bay windows. Guide room handles nonrectangular sketches. Shift-click the button to keep shallow angles.
- Select Curved wall to measure a circular face with three clicks. The wall length, deductions, material area and layout use arc length.
- Check overlaps before accepting rooms. Review queue identifies overlapping ceilings, repeated straight runs, nearly closed paths and scanned wall/ceiling pairs that no longer align. PDF export warns if issues remain.
- Added 74 local regression checks and two Oakville field cases. The development report explains the expanded B.C. bedroom reference.
- Back up first. Older builds can treat a curve as a straight wall and lose its bend on save.

## 0.2.1 • 15 December 2026

- Added an opening inventory and drawing navigation for accepted scans. Shared walls can have two measured faces for one physical opening. Verify the listed spans before deducting them.
- Read combined imperial size cells and retry rotated schedule rows. Show inferred sills and optional rows when the table provides supporting evidence.
- Added swing and panel evidence, editable round heads, full-height returns and checks for unresolved partitions.
- Added two marked regression drawings and one reserved evaluation. See Opening-Benchmark.csv for misses and extra proposals. Recognition still requires manual review.

## 0.2.1-dev.1 • 15 December 2026

Development snapshot on top of 0.2.0 Preview E. All automatic suggestions need review. Back up existing projects before opening this unsigned preview. New fields default to no added return, no pitch and no reviewed status. Older builds do not understand the new fields. Avoid saving a new project with an older build.

- Connect schedule tags to wall gaps, detect possible swing arcs and project exterior window marks. Add return depths and deduction thresholds.
- Reconcile some closet entries and measure shared angled walls by projection.
- Index page types, scales, heights and board specifications. Add searchable evidence, assembly references and ceiling pitch.
- Compare sheet options by cost, waste or installed cost. Export supply allowances. Compare finishing levels and crew operations separately from quote pricing.
- Locate a trace from the review queue and control overlay visibility. Undo and redo saved edits in the open drawing.
- Itemize additional trades and costs. Expand draft document choices.
- Add a 42-file source inventory, 9 reserved cases, automatic area comparisons and field checks. See the validation report for coverage limits.
