# Drywall Estimator Pro 0.2.3.9 — User Manual

Development preview for Windows 11 x64. Unsigned. Back up your projects before installing. Every automatic result needs your review before you quote.

The pictures in this manual are real: the window pictures were taken by the app's own Windows test on the build machine, and the PDF pages are exports from that run. The first one shows the worked example. The others show the test project after the test's edits, or rooms drawn for the test, not the worked example totals. The picture of the two area methods in section 6 is a diagram.

## 1. Install and check

- **Installer:** double-click DrywallEstimatorPro-0.2.3.9-Setup.exe. Start the app from the Start menu.
- **Portable:** right-click the Portable ZIP, choose Extract All, then double-click DrywallEstimatorPro.exe.
- No other software is needed: no .NET, PDF reader, Python or account. Everything stays on your computer.
- 60-second check: choose **Open worked example**. The total must read 451.00 sq ft installed, 16 preliminary sheets and $383.35 before tax at the Level 4 rate of $0.85 per sq ft. If it does not, stop and report it. The header must read 0.2.3.9.

![The worked example in 0.2.3.9: 451.00 sq ft and 16 sheets (window picture from the Windows test run).](manual-img/01-worked-example.png)

## 2. What is new in 0.2.3.9

- **Pick height: use a height that is printed on the drawing.** Choose **Pick height** on the toolbar, turn to the section, elevation or ceiling plan, and click the number. A window shows the place enlarged and what was read there. Tick the walls and ceilings that get this height and choose **Save height**. The app does not know what the number measures: use it only if it is the height of that wall or ceiling. A plain width or spacing on a plan is filled in like a height. Only one marked right behind the number (4'-0" O.C., 3'-0" WIDE) or a size (10' x 12') is not, and at some room numbers the app asks. Section 21 goes through it step by step.
- **Two level marks give a height.** After a click on a mark such as T.O. PLATE 109'-1 1/8", choose **Click the mark of the floor below** and click that mark on the same page. The app takes one from the other.
- **Auto heights looks on the other sheets for ceiling heights.** A height in a room finish schedule or on a ceiling plan now goes to the room with the same number and name, or to the room at the same place. The row says where it comes from: "Ceiling height 9'-0" from the room finish schedule on page 2, room 203 WOMEN. Check that it is this room." These rows start unticked. Of the heights from other sheets only a note that names the room together with its height can start ticked (section 10, step 4). Acoustic tile is named and not offered where the app knows it, but in the test most of these heights still belonged to tile ceilings. Look at the ceiling plan before you tick a row. The row also says when a tile grid is clearly drawn there, or a bulkhead is printed there (section 10).
- **Frame the floor plans.** Between the plan settings and the scan there is a new window. Drag a frame around each floor plan, and only what is inside is scanned: title blocks, notes and drawings beside the plan stay out. When a page shows the same floor more than once, frame only one of the plans. Frames are optional. The outer walls have to be inside the frame. A room the frame cuts can be missing or wrong, and is not always marked.
- **You can go back to a page you reviewed.** The review window has a button for it, for example **Back to page 2**. The page is as you left it.
- **Reviewed pages are not lost without a question.** Esc, **Cancel** or the X in the review, and Esc during a scan, ask first when there is work to lose. You can go back, save the pages you finished with **Continue**, or throw everything away. The last message has buttons with names instead of Yes and No. The green one saves. Enter, Esc and the X go back to the review.
- **Bathrooms cut off at the tub or shower are marked more often.** Find room now also asks about a shower behind glass or a thin line, and says when Scan building has more for the bathroom: "Scan building has 18 sq ft more for this bathroom. If a tub, a shower or another part of the room is left out here, trace the room instead." A cut bathroom can still come without a warning. In the test on new drawings the new warnings found none that 0.2.3.8 had missed: 2 of the 8 cut bathrooms had no warning in both versions.
- **More doubtful outlines are marked:** a closet and a bedroom named in one outline, a room far too large for its name (a CLOSET of 160 sq ft), a side that runs through the room name, about 3 ft or more beside a corner where no wall was found, and a scanned outline of which a good part is in no outline any more. Some of the marks are not needed: of 81 new ones on development plans, 50 were right, 23 were not needed, 7 were on stairs and 1 stayed unclear. So the select button takes fewer rooms than before, and you tick more of them yourself. In the test on new drawings 24 of 40 new marks stood on a right outline. A mark means: look.
- **Fewer rooms are missing without a word.** Where Find room has an outline for a named room but warns about it, the scan now shows it as doubtful and unticked, with the reason. Before, only its name was listed.
- **Time.** Scanning takes about as long as with 0.2.3.8 and needs about the same memory. With frames around the plans it was quicker. **Auto heights** can take a few seconds longer on a large drawing set, because it compares your rooms with the other sheets. Measured on a test computer, not on yours.
- **Esc and the X now stop Auto heights** in its small progress window, as **Cancel** does.
- Your saved jobs do not change: area, sheets and price stay the same, and so does the project database (version 3).

![Pick height: the clicked place enlarged, the number that was read, and the walls and ceilings that can take it. In this test the number is the width of the practice room, not a height: do not save such a number (window picture from the Windows test run).](manual-img/15-pick-height.png)

![Frame the floor plans: only what is inside a frame is scanned. Frame 2 around the notes is only there for the test: draw frames around floor plans only (window picture from the Windows test run).](manual-img/16-scan-frames.png)

### What was new in 0.2.3.8 (still current)

- **Scan building uses Find room by itself.** Each room is also measured the way **Find room** does it. When Find room has nothing to warn about and two more clicks in the same room give the same area, its outline is used, and the room list says so (since 0.2.3.9 also when it only doubts a name or an open corner: then the outline is marked): "Outline from Find room. Scan building has 434 sq ft here." Otherwise the outline of the scan stays. If the line also says "About 60 sq ft of that is in no outline now", that part is not measured any more: look whether it is a closet or a part of the room, and trace it after saving. Section 20 goes through a scan step by step.
- **Scan building finds more rooms.** A room the scan missed can be added: "Added by Find room." Some of these are not rooms but balconies, parts of stairs, windows on an elevation or rooms cut through in a section. So an added room is never selected for you: tick it yourself after looking at the plan. Since 0.2.3.9 many of them are marked as doubtful too, and then the red line needs its tick as well.
- **Room names without an outline are listed** in brown at the top of the review and on the plan. The list is not complete. It knows common names such as BEDROOM, BATH, KITCHEN, LIVING, OFFICE, HALL, CLOSET and LAUNDRY, but not ENTRY, LOBBY, CORRIDOR, MUDROOM, GREAT ROOM, REC ROOM, LOFT, STAIR or BASEMENT. A room labelled only TOILET, SHOWER, LINEN or COATS is not in it either, nor one with walls on fewer than three sides. Look for missing rooms yourself.
- **More doubtful outlines are marked.** An outline is doubtful when the names of a bathroom and of a bedroom, kitchen, hall or other living space are printed inside it, or those of two bedrooms. Other pairs, such as KITCHEN and GARAGE, are not marked. Since 0.2.3.9 a closet with a bedroom or another living space is. It is also doubtful when the scan has two or more outlines where Find room has one: "Scan building has 2 outlines here, of 316 and 57 sq ft, so it may be more than one room."
- **Boxes of the title block are marked too.** On a sheet with a drawn frame, outlines in the strip beside or below the drawing say "it lies at the edge of the sheet, where the title block and the notes usually are", and the button no longer takes them. In 0.2.3.7 it did. Without a full frame line, on a crooked scan, or where the title block is not at the right or lower edge, such a box can still be selected: untick it. If a marked outline is a room after all, tick its red line and the box beside its area.
- **A doubtful room needs both ticks.** Until now a room with only its red line ticked was left out of the takeoff without a word. Now a message says so before you go on.
- **Enter no longer ends a page of the review.** Before, Enter after a typed wall height was the same as **Continue**: every room not ticked yet was left out. In the windows of Scan building, Enter after a typed value does nothing now. Use Tab to go to the next box. In the room list Tab goes through one row only. After that it leaves the list and comes to **Back to page …** (from the second reviewed page on), **Cancel** and **Continue**, where Enter or the space bar presses the button. So click the next row to go on. Press **Scan plans**, **Continue** or **Apply** yourself.
- **A click anywhere in a row shows that room.** Before, only a click on the empty part of the row or on **Gaps** did.
- **The first click counts.** In a row that was cut off at the edge of the room list, the first click on a tick or on **Gaps** did nothing before.
- **The mouse wheel no longer changes a choice by itself.** When a closed list, for example of boards, was the last thing you used, the wheel over it changed the choice without a word. Now the choice stays, in every window, and the wheel scrolls the window or list around it where there is something to scroll.
- **The button** is now called **Select all rooms except red, gold, unticked doubtful and added ones**.
- **Find room no longer stops at a dimension line** when the size printed on it is true at the page scale, or at most coloured lines marked over a black or grey plan (navy and dark red still count as black). This needs a PDF with drawn lines and text. On a scanned plan these lines can still be taken for walls. It also follows the passage from a bedroom to its door.
- **GWB with a height on one line** (2750 mm GWB) is now offered as a drywall ceiling height on a sheet titled as a ceiling plan. On other sheets the row names it as not used, because it can also be about the board on a wall.
- **The high or low point of a sloped ceiling is not offered.** CEILING HEIGHT = 9'-7" UNDER RIDGE BEAM is named in the row as what it is.
- **More doubtful ceiling heights start unticked:** 7'-0" or less, because it may be only a bulkhead or a lowered strip over cabinets; a ceiling with both a height and a slope; a height with no finish where the same page also names acoustic tile, or other pages do in three places or more; and a drywall ceiling in a room where an acoustic or suspended ceiling is noted too (section 9). A ceiling plan tag whose line ends in a dot at another place is treated like one with an arrow.
- **More wall heights are read:** lengths in two units (8'-1" [2.46M]), the top of a wall minus its floor (always unticked), KNEE WALL HEIGHT = 5'-2", and GWB BULKHEAD @ 2100mm TO U.S. Most printed wall heights are still missed (section 14).
- **Heights of another storey.** LEVEL 2 CEILING 9'-0" on a sheet of the main floor is not used. If the app does not know which storey the sheet shows, the row starts unticked.
- **Correcting a reading twice works now.** The newest correction counts. Until now the second one did nothing. Where you did this in an older version, the first one still counts: correct the reading again, or remove the old rule (section 7).
- **Scanning a page took about one and a half times as long as in 0.2.3.7, and about twice the memory.** On 98 development plans a page took about 2 seconds and the slowest 11. The largest plan needed 1.6 GB of memory (0.2.3.7: 0.7 GB). This was measured on a test computer, not on yours. The status line counts the places checked. **Esc** stops the scan, now without an error message. Nothing is saved until you choose to save. Since 0.2.3.9 the app asks before reviewed pages are lost.
- Your saved jobs do not change: area, sheets and price stay the same, and so does the project database (version 3).

![Scan review: the button that selects every room except the red, gold, unticked doubtful and added ones, how many are selected, which were left to you, and which rooms got the bathroom board (window picture from the Windows test run).](manual-img/14-scan-review-select.png)

### What was new in 0.2.3.7 (still current)

- **Type heights once per page.** **Floor heights**, beside **Auto heights** on the toolbar, sets the wall and ceiling height of everything on a page that still needs one. It shows the effect on area, sheets and price before you apply it (section 19).
- **Find room** counts a tub, counter or shelves along a wall as part of the room, leaves built-in closets out of a bedroom and reminds you to measure them separately, and no longer takes floor tile, boards or stair treads for walls. An outline too small to be a room is refused. When it cannot settle which of two outlines is right, it warns and gives the size of the other one.
- **No warning is not a guarantee.** Compare the area with the plan every time (section 14).
- **Scan building** says in more detail why a room is doubtful, for example a strip beside a tub that is left out, with its size. If you choose a bathroom board before the scan (it starts at **Same as other walls**), it goes to every room with a bathroom name printed in it as text (WASHROOM, ENSUITE, POWDER, WC and so on), and the window lists those rooms.
- **Auto heights reads more notes** (section 10): low walls such as 42" HIGH PONY WALL, more names on elevations and sections, more lengths on dimension lines (section 17), lists of ceiling types, and ceiling heights in some room schedules.
- **Fewer uncertain heights start ticked.** A bare height on a ceiling plan (9'-0" AFF alone) was taken for drywall before. Now it is Low and unticked, and so are ceilings named as concrete, wood or metal, and heights worked out from two elevations (section 9). A note such as 9'-0" CLG names no finish either. It is taken for drywall and starts ticked. Since 0.2.3.8 it starts unticked when the same page also names acoustic tile, when other pages do so in three places or more, or when it is 7'-0" (2150 mm) or less (section 9).
- **Notes that name a room now reach scanned rooms.** Before, the number that Scan building puts in front of the name got in the way. You may see more proposals than before, and some start ticked.
- **Quotation and readiness check.** The customer PDF names the supplies, expenses and other job items that are in the price, such as insulation and delivery. It does not name a high work allowance (section 6). The readiness check names each missing price, and says for each page how many rooms still use the wall height typed for the scan.
- **3D model.** The building is now shown the right way round. Earlier versions drew it mirrored. Areas and prices were not affected.
- **Your old jobs keep their area, sheets and price.** The one exception is a test-build job with several PDFs (section 13). The readiness check can list more open items than before, and a problem you accepted earlier can ask for another look.
- **Fixed: "Surface types do not add up to the installed area".** In a job with bulkheads and rooms of several heights, a change could be refused with this message, more often with metric heights. The areas were right; the check on them was too strict.
- The project database is the same as in 0.2.3.3 to 0.2.3.6. Project files from the test builds 0.2.1, 0.3.0 and 0.4.0 of 11 December can now be opened too (section 13).

### What was new in 0.2.3.6 (still current)

- **Scan building warns you.** Doubtful outlines are dashed and carry a red **check** label. Scroll down to the room list for the reason. To keep a doubtful room, tick its red line and the box beside its area. Rooms you leave out need nothing.
- **Find room** cuts walled-off corners and closets out of a room, and gives fewer warnings on good outlines.
- **Ceiling plans.** On sheets titled as a ceiling plan, Auto heights reads tags with the finish on one line and the height on the line below (GWB with 9'-0" under it), and heights marked AFF, @ or +/-. GWB 9'-0" written on a single line is offered since 0.2.3.8, on a sheet titled as a ceiling plan. Check that a height is not the sample in the legend.
- **Window and door heights.** A dimension lettered as a window, sill, door, guard or counter is no longer read as a wall height.
- **Wall heights must still be entered by hand.** The app finds very few of the printed ones (section 14).
- The project database is the same as in 0.2.3.3 to 0.2.3.5.

![Scan building review: a sound room, a doubtful one with a wall inside, and in brown a room name that is in no outline. The page is a drawn test room layout (window picture from the Windows test run).](manual-img/12-scan-review.png)

![The room list further down the same window: the reason in red with its tick. To keep the room it also needs the tick beside its area (window picture from the Windows test run).](manual-img/13-scan-review-list.png)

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
- **More ceiling and level notes**: a room or storey name in front (P2 LIVING CEILING 9'-0"), C.H : 9'-0" F.F, CEILING AT 2743mm AFF, and storey ceilings. LEVEL 2 CEILING 9'-0" inside a room is taken as that room's ceiling height when the sheet shows that storey. Since 0.2.3.8 it is not used on a sheet of another storey, and it starts unticked when the app does not know which storey the sheet shows. An elevation such as LEVEL 2 CEILING 18'-0" is not used by itself, but its difference to a floor marker below it can be offered as a ceiling height (Low, unticked, section 9).
- **Metric sets that print door sizes in feet** (3'0"x6'8") are no longer read as imperial. A bare level such as LEVEL 2 13.81 is read in the units of the set: metres on a metric set, feet on a set in feet and inches. Since 0.2.3.8 the distances between the floors on the sheet come first: when they fit only metres or only feet, that unit is taken. If nothing settles it, it is shown as metres, marked "m or ft unconfirmed". Check the unit.
- **Dimension lines**: when the levels printed at both ends do not agree with the dimension, those end words are not used, and the dimension is left out of the list.
- **Scan building** keeps thin double-line walls, so fewer rooms run into their neighbours.
- **Find room** looks past beds, furniture, dimension strings and labels, and measures to the inside face of most walls. It can return an outline far too large. Read the area in the review window every time (section 14).
- The project database is the same as in 0.2.3.3.

### What was new in 0.2.3.3 (still current)

- **3D model** of each page, built from your measurements: walls with their openings cut out, sloped and vaulted ceilings as real planes, curved walls. Rotate, zoom, pan, isolate a room or one measurement, and click a face to find it on the drawing. Every face's area is compared with the estimate (section 8).
- **Review dashboard**: how many measurements are confirmed, not reviewed, missing a height or in conflict, with filters, and a live preview of what a corrected height would do to area, sheets, price and crew weeks before you save anything (section 15).
- **Project hierarchy**: project, building, floor, suite, room, wall, face, layer and opening, and ceilings with their planes, bulkheads and soffits (section 16).
- **Dimension lines**: vertical dimensions on sections and elevations (floor to ceiling, floor to plate, floor to floor) are now read from the drawing's linework, with the words at each end. A dimension that disagrees with the other dimensions near it is left out. One that stands alone cannot be checked and is still used (section 17).
- **OCR suggestions**: when OCR reads TIO for T/O, IJ/S for U/S or drops a foot or inch mark, the app offers the corrected reading beside the raw text. A suggestion is never applied until you pick it (section 4).
- **Pages with a bad text layer** (scrambled fonts, a scan with a scanner text layer, lettering drawn as lines) are now also sent to OCR. The text layer is kept.
- **Run Performance Test** times your own computer on synthetic 10 to 250 page drawing sets and saves a CSV (section 18).
- **Fixes**: high work on gable-end walls is measured from the eave you entered (5.1); an accepted problem lapses when the drawing, scale, wall or a later correction changes what it was accepted on, and the history says why (5.2); rooms with the same name in different suites are told apart by the suite in the note, and a note that does not say which suite sets neither (5.3).
- Auto heights is faster on computers with several cores: pages are read in parallel, and a second run on the same drawing reuses the text already read.
- The first time 0.2.3.3 opens your project database it upgrades it to version 3 and keeps an untouched copy beside it (projects.db.before-v3-….depbackup). A real 0.2.0 database and a real 0.2.3.2 database are upgraded on every build and must keep their quantities.

### What was new in 0.2.3.2 (still current)

- **Safer exports.** Before a customer PDF is made, the app lists the open problems it can find: height conflicts, ambiguous room names, missing heights, heights read automatically and not confirmed, wall heights typed for a whole scan and not confirmed, duplicate measurements, missing assembly references, unplaced openings, pages at different scales, unmeasured pages, and high work it could not judge. You can fix them, accept one with a written note, or make an **internal preliminary** PDF marked NOT FOR CUSTOMER.
- **Contradictory slopes are never applied.** Two different slopes for one ceiling make it a Conflict, whatever order they are stored in.
- **Rooms with the same name** (two BEDROOM 2s on one storey) are marked Ambiguous instead of guessed. Only rooms you have measured are counted: if you measured one BEDROOM 2 and not the other, the note goes to the one you measured.
- **Surface types.** Finish area is split into walls, gable-end walls, bulkhead sides, flat, sloped and vaulted ceilings, bulkhead undersides, soffits and other surfaces. The split always adds up exactly to the total. Bulkhead undersides, soffits and cathedral ceilings count as flat or sloped ceilings until you set **Surface type on the estimate** under **Layers**.
- **Canadian drawings.** Metric level markers (LEVEL 1 85000, 10 000 T/O LEVEL 1, T/O SLAB 100.000), metric ceiling tags read through the drawing's own legend (GWB-1 2700 = gypsum, ACT-1 = acoustic tile, never drywall), raised and stacked inch fractions, and vertical dimensions printed between two level markers on a section.
- **Scanned pages.** Auto heights now reads pages with no embedded text using Windows' built-in text recognition (OCR). These readings are marked OCR and never rated above Low. On the real scanned drawings tested so far it found no usable heights (section 14), so expect to enter heights from scans by hand.
- **Click to source.** Every applied height remembers the file, page and position of its note. The Review queue can open that page and ring the note.
- **High work methods.** Whole surface, area above the height, a fixed amount, or a percentage. One method per job, so the premium is never charged twice. Nothing is added until you enter an amount.
- **Reading corrections.** Tell the app a reading is wrong, give the right value, or say what a finish tag means. Corrections stay in that project only.
- Projects saved by 0.2.0 and 0.2.3 were tested and open with their quantities unchanged. 0.2.1 to 0.2.3.1 use the same database layout but were not tested separately. The first time 0.2.3.2 opens your project database it keeps an untouched copy beside it (projects.db.before-v2-….depbackup).

## 3. Before you export: the readiness check

Choose **Export PDF**. If a price, the tax, the measured area, your business name or the customer name is missing, a message says so: fill it in first. If anything else is open, a list appears instead of the PDF:

| Item | What it means | What to do |
|---|---|---|
| Height conflict | Notes on the drawings disagree | Confirm the height in Heights, then lock it |
| Ambiguous room | Two rooms share the name the note uses | Confirm which room, or enter the height |
| Missing height | No drawing note gives the height in use | Enter it from the drawings in Heights and lock it |
| Unverified height | Read automatically and not yet confirmed | Check it against the drawing and lock it, or accept with a note |
| Height not confirmed | Rooms saved by Scan building still use the wall height typed for the scan. One item for each page | Check it on the drawings, then enter it in **Floor heights**, lock it in Heights or mark the walls as checked with **Review trace**. A height you typed for one wall counts as confirmed and is not listed. Rooms scanned before 0.2.3.7 are listed even if you changed their height in the scan list |
| Possible duplicate | Two ceilings overlap, or two walls lie on each other or closer together than a partition is thick (2 inches, or 4 inches for two closed rooms facing the same way). The same room traced on two pages is not found: check that yourself | Remove one, or accept with a note if both are real |
| Wall run not closed | A wall run ends within 1 ft of where it began | Close it if a wall is missing. Do not remove it |
| Scan corners differ | The walls and the ceiling of a scanned room no longer have the same corners | Correct the corners. Do not remove them |
| Missing assembly | Some measurements have a wall or ceiling type and others don't | Add the type or accept |
| Gable base unchecked | A gable face made by an earlier version. Its base may not be the eave, so its high work charge may be wrong | Redraw it with **Vault / soffit**, or accept it if the base is right |
| Unplaced openings | An opening found by a scan has no deduction at its place on a wall | Place it or accept. A deduction on one face clears the item: check yourself that a door between two rooms is deducted on both |
| Different page scales | Calibrations differ by more than 1% | Recheck calibration |
| Pages not measured | All pages with nothing traced, covers and details included | Accept if they hold no drywall in your scope |
| High work not checked | Ceilings the allowance could not judge, and bulkhead or soffit sides, which are not in it | Enter the ceiling's level, or add the cost by hand and accept. For sides, add the cost by hand and accept |

- **Accept with a note** records your reason and the date. If the measurement changes later, the acceptance lapses and the item comes back.
- **Internal preliminary** makes a PDF with a red NOT FOR CUSTOMER band on every page. The pages after the first list every open and accepted item. Use it for your own review only.

![An internal preliminary export: the red band says it is not for a customer.](manual-img/internal-1.png)

![Page 2 of the internal preliminary: the finish area by surface type, then the open items. A long list goes on over more pages.](manual-img/internal-2.png)

![A customer estimate once nothing is open.](manual-img/estimate-1.png)

## 4. Auto heights on scanned pages (OCR)

1. Choose **Auto heights** as before. Pages with text are read first.
2. Pages with no text are sent to Windows OCR one at a time ("Reading scanned page 7 with OCR…"). Cancel stops at any time.
3. The page is drawn at 250 dots per inch or more (less only on sheets longer than 80 in) and read in overlapping tiles, so small notes on large sheets are not shrunk away. Large sheets take longer. Each line keeps its position on the page.
4. OCR readings show "read by OCR". A height found only by OCR is **Low** and starts unticked: OCR can read 6 for 8. A second sheet read by OCR never raises a height to High.
5. If Windows OCR is not available (no OCR language installed, or PowerShell blocked by your IT policy), the status line says so and the scanned pages are skipped; nothing else changes. Windows OCR uses the languages installed under Settings > Time & language > Language & region.

6. **Suggestions.** OCR often reads TIO for T/O, IJ/S for U/S, 9-O for 9'-0", or drops the foot mark (EL. 124-0"). For these the app adds a suggested reading next to the raw one, for example "EL. 100'-0" [OCR read "EL 100-0""; missing foot mark]", marked "OCR correction candidate (unconfirmed)". Auto heights never proposes a suggestion. To use one for a ceiling or wall height, open **Heights** on the measurement, choose **Scan embedded text across sheets**, pick the suggestion and save: it is saved as Low with the raw text in its evidence. Plate, joist and EL. suggestions cannot be picked as a height: type the height yourself.
7. Pages whose text layer cannot be trusted (scrambled font characters, a scan with a scanner text layer, or lettering drawn as lines with no text) are now read by OCR as well. The page's own text is kept. Invisible text that a scanner laid over the page picture counts as OCR, however much there is: heights found only in it are Low and start unticked. Any other text on the page is used as printed text.
8. **Pick height** uses Windows OCR as well, for a clicked place that has no text (section 21).

The Windows test reads a synthetic wide sheet with real Windows OCR and, through the same note reader Auto heights uses, checks that "CLG HT 9'-0"" comes back as a 9 ft ceiling at the right position. On 32 real held-back pages (a scanned Winnipeg set for two infill houses, and a retail set drawn with outlined text), OCR read the text but misread inch marks and slashes (EL. 124-0' for EL. 124'-0", TIO ROOF for T/O ROOF). In 0.2.3.2 no usable height was found. In 0.2.3.3, on the same 32 pages, the suggestions found 8 of 72 heights with a value (11%), all of them level markers whose foot mark OCR had dropped; plain OCR readings still found none.

Versions 0.2.3.5 and 0.2.3.6 dropped most of these suggestions by mistake, and only 3 heights were left. In 0.2.3.7 they are back: on the same pages the suggestions find 9 of the 72 heights (12.5%), 8 levels and the underside of a truss. Plain OCR readings still find none. The size of the page picture was chosen on these pages, so expect no more than this on your scans.

## 5. Where did this height come from? (click to source)

- Every height applied by Auto heights, picked in Heights or clicked with **Pick height** records its sources: file, page, position on the page, how it was read (PDF text or OCR), confidence, and the note text.
- In **Review queue**, select a measurement: the evidence is listed under the list. Tick **Go to the drawing note the height came from** and choose Locate. The app opens that page, zooms to the note and draws a magenta ring around it.
- If you change the height by hand afterwards, the old evidence is no longer shown for it.

![Click to source: the app opened page 2 and put a ring at the place saved for the height note. This is a test: the note CLG HT 9'-6" is not printed on the practice page. On your drawings the ring is around the note. The status line names the note, how it was read and its confidence.](manual-img/02-height-source.png)

## 6. High work allowance

Open **Labour, supplies & schedule**. Choose one method and enter the height above which it applies:

| Method | Charged | Enter |
|---|---|---|
| Whole surface | rate × whole net face of walls whose top is above the height, and whole ceilings above it | rate per sq ft |
| Area above the height | rate × only the part of each wall above the height, worked out from the wall's top line; openings deduct only their part above it; ceilings above the height count whole | rate per sq ft |
| Fixed amount | the amount once, if any surface is above the height | amount in CAD |
| Percentage | % of the Level 4 selling rate in Board & pricing (plus your hanging cost if entered) on the high area. It is not taken on your internal labour cost. Overhead and markup or margin are added on top, as with every method | percentage |

![The two area methods on one wall. The red line is the height you enter.](manual-img/high-work.png)

- Only one method can hold an amount. Entering a rate under the fixed method, for example, is refused, so the premium cannot be added twice.
- Every field is blank by default. The app never supplies a rate, amount or percentage.
- The allowance is part of the price, but the customer PDF and the quotation do not name it. Tell the customer yourself.
- Use markup or margin pricing to include it in the price. The Level 4 rate stays $0.85 per sq ft and crew production stays 12,000 to 18,000 sq ft per week for a crew of 2 unless you change them.
- Sloped ceilings whose eave is below the height, and ceilings with no level, are counted as "not checked" so you can add them yourself.
- Bulkhead and soffit sides made with **Vault / soffit** are not in the allowance, because the app does not record how high they hang, unless the drop itself is more than that height. It tells you how many there are. Add their cost yourself.

## 7. Reading corrections

When Auto heights misreads something, correct it once for the whole project:

1. In **Auto heights**, choose **Correct a reading…**.
2. Pick the reading, then what to do: **Ignore this reading**, **Use a corrected value** (enter the height), or **Finish tag meaning** (gypsum board, acoustic tile or other finish). Ignoring a reading does not undo a height already applied from it: run Auto heights again, choose **Apply ticked**, and that measurement is marked Missing. Open **Heights** and enter the right one.
3. Choose where: this reading only (same page and position) or every reading with the same text in this project. A finish tag meaning always applies to every tag with that code.
4. Write why. The reason and date are kept with the rule.
5. Run Auto heights again. Each rule is listed at the top with the number of readings it changed.

- If you correct the same reading twice, the newest correction counts, and the older one shows 0 readings. Two corrections made before 0.2.3.8 stay the other way round: the first counts until you remove it in **Review corrections…** or correct the reading again. A corrected value and a finish tag meaning can both count for one tag.
- **Review corrections…** lists the rules. Click the ones you want to remove and choose **Remove selected**.
- Rules are saved inside the project. They never change another project. An OCR reading that you gave a corrected value is no longer held at Low, because you supplied the value. A finish tag meaning does not lift it: the digits are still OCR's.

## 8. 3D model

Choose **3D model** on the toolbar. The window has two tabs: **3D model** and **Sketch** (the simple drawing from earlier versions).

- **Walls** rise from the floor to their recorded height or profile, one face per segment. Doors and windows with a position are cut out (round heads as true arcs on straight walls, square on curved walls). Openings without a position are listed as "deducted, no position to draw".
- **Sloped and vaulted ceilings** are drawn as sloped planes. Where two sloped ceilings share an edge, that edge is the ridge. Otherwise the plane rises from its longest edge. The plan does not record which way a slope runs, so the model says "direction inferred": the area is the same either way, but check the picture against the sections.
- **Curved walls** are drawn as a curved strip.
- **Mouse:** left-drag to rotate, right-drag (or Shift-drag) to pan, wheel to zoom. **Reset view** goes back to the start.
- **Click a face** to select it: the panel shows its measurement, face area, openings cut, and the estimate's figure for it. **Isolate room** and **Isolate measurement** hide everything else; **Show all** brings it back. **Isolate room** works for rooms from Scan building; for other measurements it shows only the one you selected. **Show on drawing** opens the drawing page with that measurement selected.
- **Walls and gables** and **Ceilings** tick boxes show or hide each kind.
- **Reconciliation:** the top of the panel gives the drawn total and the estimate total, and the list gives each measurement with its difference. The model shows the open page only, as it was when you opened the window. Both totals are for that page, not the whole job. A difference above 0.1% means the model and the estimate disagree: report it.

![3D model of a sloped ceiling on the test project. The panel shows drawn and estimate areas agreeing (0.000%) and that the slope direction was inferred (window picture from the Windows test run).](manual-img/04-3d-model.png)

![A vaulted room: two sloped planes meet at their shared ridge, with the gable-end walls below (window picture from the Windows test run).](manual-img/07-3d-vault.png)

## 9. Canadian and metric drawings

- For **Auto heights** and **Heights**, a bare number is read as millimetres or metres only when the drawing set itself is clearly metric (scales like 1:100, values like 2400 MM or grouped digits like 10 000). Otherwise it is not used as a height, and the row or the Heights window says that the unit is not printed. Three exceptions. A bare number on a dimension line is read as millimetres on any set. Elevations with two decimals (LEVEL 2 13.81) are read as metres or as feet when the distances between the floors on the sheet fit only one of them. On a set in feet and inches, a bare plate, top of wall or structure value with two decimals (T/O WALL 19.15) is read as feet, unless the distances between the floors on that sheet fit metres and not feet. The row then says so. Either way it is Low and starts unticked: check the unit. **Pick height** is different: it takes four digits you click as millimetres and says that no unit is printed, or it asks when they may be the number of a room or a door.
- Elevations such as T/O SLAB 100.000 and T/O WALL 103.050 are datums. An elevation is never used as a height by itself.
  - **Auto heights works out the difference** when a plate, ceiling, bulkhead, underside of structure or top of wall is printed above a floor marker in the same column: U/S CEILING 109'-0" over MAIN FLOOR 100'-0" gives 9 ft. The row is always Low, starts unticked and names both elevations. Check that both are measured from the same level. Not every pair is found: if no row appears, click both marks with **Pick height** (section 21).
  - **If no row appears for a top of wall,** click both marks with **Pick height**, or pick the top of wall note and the floor note together in **Heights** (103.050 and 100.000 give 3.050 m = 10.007 ft). Both must be on the same sheet and in the same unit system. At these two marks Pick height gives two buttons, because no unit is printed: press the one for metres. Where only metres give a possible height (102.440 over 100.000) it fills in the metres and says so. From Heights the result is Low too. From Pick height it counts as set by hand.
- Ceiling tags (GWB-1 2700) take their meaning from the legend on that page, or from a code defined the same way everywhere in the set. A code is never assumed to mean the same thing in another package. A tag with no legend is listed as "tag not in legend"; use a Finish tag meaning correction if you know what it is.
- **Acoustic ceilings.** A ceiling the app recognises as acoustic tile never gives a drywall ceiling height or a wall height. If you trace it anyway, it stays in the estimate until you delete it.
- **Ceilings with no finish named** (9'-0" AFF alone on a ceiling plan) may be tile. The row is Low, starts unticked and says that the app does not know what the ceiling is made of. A ceiling named as concrete, wood or metal is also Low and unticked. A note with the word CLG, CEILING or C.H. and no finish (9'-0" CLG) is taken for drywall and starts ticked, unless the same page names acoustic tile, or other pages of the set do so in three places or more. Then the row starts unticked and says why. One or two places on other pages change nothing, so check that a ticked ceiling is not tile. Two more ceilings start unticked: one of 7'-0" (2150 mm) or less, because it may be only a bulkhead or a lowered strip, and a drywall ceiling in a room where an acoustic or suspended ceiling is noted too, at another height or with none.
- **SUSPENDED CEILING with no tile named** can be either. Its height is not used, and the row tells you to check the drawing.
- A fraction that the PDF stores as 1/8 is kept at full precision (9'-1 1/8" = 9.09375 ft), also in small raised figures. Many PDFs store a fraction in pieces. Auto heights can then give no height or a wrong one, for example 8'-3" for 8'-0 3/4", and such a row can start ticked. Compare every ticked height with the drawing.

## 10. Reference: automatic heights (from 0.2.3.1, still current)

### Step by step

1. Import the full drawing package. Calibrate each plan page and measure walls and ceilings (**Scan building**, section 20, or **Find room**, **Guide room**, **Wall** and **Ceiling**).
2. Choose **Auto heights**. The app reads every page in the background and compares your rooms with the other sheets. Cancel or Esc stops it; nothing changes.
3. Read the list. Each row shows the measurement, its status, the current height, the proposed height, the reason and each source note with its page number.
4. High and Medium rows start ticked, except a ceiling that has both a height and a slope. Low rows start unticked, and so do the heights brought from a finish schedule or a ceiling plan on another sheet. Measurements whose height you typed, entered with **Floor heights**, picked in Heights, clicked with **Pick height** or confirmed start unticked too (including heights confirmed in 0.2.3). From Scan building this covers a wall height you changed in the room list, not the typical wall height. On a page scanned before 0.2.3.7 the app does not know that you changed it, and the row can start ticked. Conflict and Missing rows cannot be ticked. One kind of height from another sheet can start ticked, also when that sheet is a ceiling plan: a note that names the room together with its height (BEDROOM 2 9'-0" CLG) on a sheet titled with the same storey. Check that it is this room.
   Bulkhead sides, gable and other profiled faces, and vault planes are not listed. Change a bulkhead side's drop or the heights of a gable face in **Heights**. To change a vault, undo it, or delete its planes and gables, trace the ceiling again and repeat **Vault / soffit**.
5. The bottom line shows installed area and sheets before and after the ticked changes.
6. Choose **Apply ticked**. One Undo reverses the whole change.
7. Use **Heights** on any measurement to check or change it, and tick **Lock** once you have confirmed it against the drawings.

### What the app reads

| Printed on the drawing | Read as |
|---|---|
| 9'-0" CLG, CLG HT 8'-0", CEILING: 2700 MM, BEDROOM 2 9'-0" CLG, BATH 7'10"x4'4" C.H.7'7", floor-to-ceiling height 8'-0", 8'-6" CLEAR | Ceiling height (room name kept; +/- marks it approximate) |
| WALL HT 16'-0", PARTITION HEIGHT 14'-0", T.O. WALL 12'-0" A.F.F. | Wall height |
| T.O. WALL 9'-1 1/8" (no A.F.F.), T.O. PLATE 9'-1 1/8", PLATE HT 8'-1" | Top of wall or plate (only a low-confidence wall height) |
| PONY WALL @2'7", KNEE WALL 4'-0", KNEE WALL HEIGHT = 5'-2", 42" HIGH PONY WALL, 36" TALL GUARD RAIL WALL, INTERIOR PARTIAL WALL @ 1160MM AFF, FOUNDATION WALL @4'0" | Short wall (flagged; trace it separately) |
| U/S STRUCTURE 10'-0", U/S JOISTS 9'-0", U/S BEAMS 9'-0", UNDERSIDE OF ROOF FRAMING 10'-0" | Underside of structure |
| BULKHEAD @ 6'9", B/H 7'-6" A.F.F., GWB BULKHEAD @ 2100mm TO U.S., DROPPED CLG 8'-0", SOFFIT 7'-0" | Bulkhead (flagged; trace it separately) |
| On a ceiling plan: GWB with 9'-0" under it, or 2750 mm GWB on one line | Drywall ceiling height |
| On any other sheet: 2750 mm GWB | Named as not used: it can be about the board on a wall |
| Room finish schedule with a column for the ceiling height, also with two rows of headings | Ceiling height of the room with that number and name, on any sheet of the PDF (section "How a note is matched") |
| On a ceiling plan: 9'-0" in a box, beside the round quartered level mark, or under the room number of three rooms or more | Ceiling height, finish not known unless one is printed with it (Low, unticked) |
| ALL CEILINGS 9'-0" UON on a ceiling plan | Typical ceiling height of that sheet (Low, unticked) |
| CEILING HEIGHT = 9'-7" UNDER RIDGE BEAM, 13'-4" CEILING HEIGHT (LOW END), CEILING HEIGHT AT PEAK 14'-0" | The high or low point of a ceiling: named, never offered |
| On a ceiling plan: 9'-0" AFF, +9'-0" (no finish) | Ceiling height, finish not known (Low, unticked) |
| CONC. CEILING 9'-0", WOOD CEILING 9'-0", METAL CEILING 9'-0" | Ceiling height, not drywall (Low, unticked) |
| ACT CLG, T-BAR, CLG (ACT) 9'-0", ACOUSTICAL CLG, ACT @ 96" | Acoustic ceiling (flagged; never drywall and never a wall height) |
| SUSPENDED CEILING 9'-0", SUSP. CLG | Suspended ceiling (flagged; its height is not used, because it can be tile or drywall) |
| 6:12 VAULTED CLG, SLOPED CLG 4 IN 12 | Ceiling slope |
| 6/12 ROOF PITCH, 10° roof (any line naming the roof) | Roof slope (never applied to a ceiling) |
| VAULTED / CATHEDRAL / SLOPE CEILING (also with a height, such as VAULTED CEILING 12'-0"), VAULTED alone, CEILING IS SLOPED, OPEN TO BELOW, STAIRCASE VOID, VOID TO LOBBY BELOW | Flags for you to measure (the height is not used as a flat ceiling) |
| OPEN TO ABOVE | Double-height space flagged (walls and ceiling are taller here; a height printed in that room is Low, unticked) |
| C.H. VARIES, CEILING HEIGHT VARIES | The ceiling has more than one height (flagged; one height printed in that room is Low for the ceiling, unticked) |
| LEVEL 2 24.866, MAIN FLOOR 100'-0", FIN. FLR. 0'-0", RL 22.000, FL 13.75 | Level markers (floor-to-floor shown for context only) |
| T.O. WALL EL. 112'-0", CLG EL. 109'-0", T/O PLATE 109'-1 1/8", U/S STEEL DECK 112'-0" | Elevations from the project datum: shown, never used as a height by themselves. A ceiling, plate, bulkhead, underside or top of wall over a floor marker in the same column can also give the difference (Low, section 9), but not every pair is found |

A label with no height beside it is not read, except acoustic and suspended ceilings, vaulted or sloped ceilings, ceilings whose height varies, and openings to below or above.

Several notes printed on one line (BULKHEAD @6'9" BULKHEAD @6'10") are read one by one. Values that are limits rather than heights (MIN. 7'-0" CLG, MAX 12'-0" CLG, PROVIDE MIN. 7'-0" CLG, WALLS OVER 3'-0" HIGH) are ignored, and so are clearances such as 1'-6" TO WALL and STAIR HEADROOM 6'-8" CLEAR. A line that gives two different slopes is ignored as ambiguous.

A marker printed above or beside its value is joined to the nearest value within about three letter heights, preferring a value below or beside it. If a value sits equally close to two markers, neither takes it. Bare elevations with three decimals such as 24.866 are taken as metres and labelled "m assumed". They are never proposed as a height by themselves, and their difference is used only when the drawing set is clearly metric. With two decimals the unit comes from the distances between the floors on the sheet when they fit only metres or only feet; a top of wall or plate on that sheet then counts as an elevation. Otherwise the unit stays open until the drawing set is clearly metric or imperial; a plate, top of wall or structure value can then be proposed as a Low wall height. Ceiling, wall, plate and structure readings refused because of their unit, because they are elevations, or because they are outside 3 to 60 ft are listed in the explanation with the reason. Level markers, ceiling, wall, plate and top of wall values under 3 ft, and plate, top of wall and structure values over 40 and up to 60 ft are not used and not listed there.

### How a note is matched to a measurement

- A note printed **inside the room** on the same page applies to that room's ceiling and to walls that lie on the room outline or form a closed room. When outlines are nested, the note belongs to the smallest one around it. A note that names another storey than the sheet shows (LEVEL 2 CEILING 9'-0" on the main floor plan) is not used.
- A closed wall run can enclose several rooms. If a note inside it disagrees with a typical note, the row is a Conflict: split the run by room or confirm the height.
- A note that **names the room** (for example a room tag or schedule line) applies on its own page. By the name alone it applies on another sheet only when both pages are titled with the same single storey (for example "UPPER FLOOR PLAN"). For heights with a room number, and for ceiling plans, see the next point. The name must be the same; the area number that Scan building puts in front of it is left out. Rooms you trace by hand, or outline with Find room or Guide room, have no name of their own. Notes printed inside them, typical notes on the page and the heights of other sheets described next reach them. Cross-references such as "SEE BASEMENT PLAN" do not count.
- **Heights on other sheets.** When the room's own page gives no height, the app looks on the other sheets of the same PDF. It takes a height from a room finish schedule or a ceiling plan when the room number and the name printed there are also printed inside your outline, or when the ceiling plan can be laid over the floor plan and the tag is at the same place. If one of the two sheets prints only the number and no name, the number alone is enough. If it is your plan that has no name, the number there has to stand in a box of its own. The row says so when the app read no name on the other sheet: "room 203 WOMEN (the app read only the number there, no name)". The row says from which page the height comes, and from which room if it was found by number or name. Then it says "Check that it is this room." Read on: warnings about tile, a bulkhead or the storey come after that. A row found in this way always starts unticked. A note on a ceiling plan that names the room together with its height (the point above) can start ticked: check it.
  - Nothing is offered when the same number belongs to more than one room, when the names differ, when the sheet shows another storey, a demolition or the existing building, or when the sheets give more than one height or an acoustic ceiling. The row then usually says why.
  - A note about all gypsum board ceilings on a ceiling plan is offered to every room there without a tag the app could read. The row then says what the note is about, but only when the words gypsum board or drywall stand in the same line as the height. It can be wrong for a room with tiles or an open ceiling: check on the ceiling plan.
  - When the ceiling plan clearly draws a tile grid there, the row says so. Many grids are missed. Where no finish is named, the row says that it may be acoustic tile: look at the ceiling plan.
  - A height printed beside the room, with a line that ends in it, is often meant for a strip or a soffit. The row then says that it may be the height of only one part of this ceiling.
  - When a height was found by its place on the ceiling plan, or in a note for that whole plan, and only one of the two sheets names its storey, the row asks you to check that both show the same one. For a height found by room number it does not ask: check the storey yourself.
  - When the room's own page gives a height, but the schedule gives this room number another one or a tile ceiling, the row names both and starts unticked.
  - Plans and schedules in separate PDF files are not brought together.
  - A bulkhead printed on the ceiling plan at that place is named in the row. Trace it separately. Not every one is found: look for bulkheads there yourself.

![Auto heights with a ceiling height from the finish schedule on another page. The first row was ticked for this picture: it starts unticked. The second ceiling is tile, so it is named and not offered (window picture from the Windows test run).](manual-img/19-heights-from-another-sheet.png)

- A **typical note** (TYP, U.N.O.) applies to its own page only, with low confidence, and a room-specific note overrides it. The one exception is a height for all ceilings on a ceiling plan that lies over your floor plan: it reaches the rooms there that have no height of their own. A note that names another measured room on the page goes to that room, not to the one it is printed in. If no measured room on the page has the name, it goes to the room it is printed in. The name must be the same: BEDROOMS 9'-0" CLG TYP does not reach BEDROOM 1 or BEDROOM 2. If a typical wall height differs from a ceiling note for the room, the row is a Conflict.
- A **drywall ceiling** height can suggest a wall height (low confidence), also one from another sheet. An acoustic ceiling never does, and once an acoustic or suspended ceiling is noted in a room no ceiling note is used for its walls.

### Statuses

| Status | Meaning | Applied? |
|---|---|---|
| Confirmed | You locked it | Never changed |
| High confidence | Two or more sheets agree (printed text only: OCR and +/- notes do not count as a second sheet) | Ticked, except a ceiling with both a height and a slope |
| Medium confidence | One clear note inside the room or naming it (a line of a schedule on another sheet is Low) | Ticked, except a ceiling with both a height and a slope |
| Low confidence | Typical note; a height from another sheet, unless the note there names the room and both sheets are titled with the same storey; a height on the page when the schedule gives this room number another ceiling; inferred from the ceiling, top of wall, plate or structure; a ceiling of 7'-0" or less; a ceiling whose finish is not known or is not drywall; a height that names a storey when the app does not know which one the sheet shows; worked out from two elevations; a ceiling plan tag with a line that ends in an arrow or a dot at another place; a drywall ceiling in a room where an acoustic or suspended ceiling is noted too, at another height or with none; one height in a room marked open to above, or for a ceiling marked vaulted or VARIES, or with the height of its high or low point; or read only by OCR | Unticked |
| Conflict | Applicable notes disagree (including two different slopes); all values and pages listed | Never |
| Ambiguous | The note names a room, and more than one measured room on that storey has that name | Never |
| Missing | No applicable note, or the other sheets do not agree or show tile there: the row then says what they give | Never |

The app never fills a height it cannot support from the drawings. When you choose **Apply ticked**, Conflict rows go to the top of the Review queue. So does a Missing row that has no height source yet, and any height that came from a reading you have since ignored or corrected, or that the app no longer finds: it is marked Missing and keeps its number until you change it. A height from a scanned page is left as it is when that page could not be read this time. A height you typed, clicked with **Pick height** or confirmed is never marked Missing.

## 11. Vaults, gables and bulkheads

- Trace the room's ceiling as a rectangle with corners square to within one degree (outlining it with Find room or Guide room and saving it as a flat ceiling is easiest), select it and choose **Vault / soffit**.
- Choose Split rectangular ceiling at ridge, select the edge that crosses the ridge, and enter the rise, the run from the edge start, and the eave height.
- Leave **add the two triangular gable faces** ticked to add the gable area above the eave on both end walls. Walls traced to the eave keep their own area.
- Example: a 12 × 16 ft room, 8 ft eaves, 6 in 12, ridge along the 16 ft direction: walls 448 sq ft, gables 36, ceiling planes 214.66, total 698.66.
- For a bulkhead, trace the underside as a ceiling, then add vertical sides with the drop.

## 12. Checking heights on the drawing

- A selected wall shows its height on each point. A selected ceiling shows its level on point 1 only. Colour: green locked, teal high or medium, gold low, magenta conflict, red missing, orange no source, steel blue manual. An ambiguous height has no colour of its own: it is orange or steel blue. Bold means the top is over 10 ft above the floor: a wall, a gable with its eave, or a ceiling level.
- The **Sketch** tab of **3D model** draws the current page, without curved walls. Walls rise to their recorded heights and profiles; gable faces sit on their eave. Ceilings are drawn flat at their level, or on the floor if they have none. Drag the slider to rotate.
- Editing a height by hand clears its automatic status (it shows as manual). A locked height stays Confirmed.
- **Scan building** will not save over pages that hold locked heights. Unlock them first or use a separate project.

## 13. Saved jobs

- Projects saved by 0.2.0, 0.2.3 and 0.2.3.2 open with their quantities unchanged. This is checked on every build with a real 0.2.0 database, a 0.2.3 database and a 0.2.3.2 database. 0.2.1 to 0.2.3.1 use the same database layout as 0.2.0 to 0.2.3 but were not tested separately.
- The test builds 0.2.1, 0.3.0 and 0.4.0 of 11 December 2026 kept jobs in another way. The first time 0.2.3.7 opens such a project file, it keeps an untouched copy, converts the jobs and shows a list of what it did. Areas, sheets and prices stay the same, except for a job with several PDFs. It becomes one job per PDF, and the sheets are rounded up in each, so together they can need more sheets and cost more. A job this version cannot calculate, such as one with a separate scale for a part of a page, is not converted: the list names it, and it stays in the copy. 0.2.3.6 could not open a 0.4.0 file and could not save into a 0.2.1 file.
- 0.2.3.3 and later upgrade the project database to version 3 once and keep an untouched copy first. If the upgrade finds a project it cannot read, it stops and leaves your database as it was.
- Older builds do not know the new fields (acceptance history and what an acceptance was made on, surface types, evidence, corrections, high work method). Do not go back to an older build after using them.

## 14. Limits you must know

These are the main limits. Known-Limitations.md lists them all.

- **Heights.** On 32 projects (40 drawing sets) it had never seen, 0.2.3.3 found about 3 in 10 of the heights printed as text, including:
  - about 1 in 8 ceiling heights;
  - about 1 in 12 wall heights.
  Most ceiling and wall heights must still be entered by hand. On 35 other projects it had never seen, 0.2.3.9 found 160 of 379 (about 4 in 10). 74 of them were levels and floors. It found 43 of 128 room ceiling heights and none of 8 wall heights. Of 165 rooms there with a ceiling height printed somewhere in the set, 29 got it from the app, 3 got a wrong one, and 2 rooms with none printed got one too. The heights that came from another sheet all started unticked, and most of them were for tile ceilings, not for drywall. So look at the ceiling plan and the finish schedule yourself. A ticked ceiling height can still be wrong. In the test of 0.2.3.8, two of the five that started ticked were wrong. In the test of 0.2.3.9 all 16 were as printed, but one was only the middle of a ceiling that slopes down on both sides. After the test of 0.2.3.9 eight things were changed, among them how Pick height reads fractions. The figures are from before that. All these figures come from an answer key prepared and checked by AI, not by an estimator.
- **Tolerance tags.** A height marked +/- is approximate on the drawing itself. Measure it on site before ordering.
- **Section dimensions.** A dimension on a section is read only when the words at both ends say what it measures, with one exception (section 17). Most printed wall heights are missed: in the last two tests, on 74 new projects, none of 44 was found (8 of them were low walls or a detail). Click them with **Pick height**, type them, or enter them once per page with **Floor heights**.
- **Pick height.** It reads the clicked number, but it does not know what it measures. In the test 61 of 71 clicks on a ceiling height gave the right one, and no misread number was filled in. But 16 of the 103 values it filled in were 8 elevations and 8 storey heights that include the floor. Two more were plain lengths: 7'-6" on a floor plan and 4'-6" in a detail. No full wall height was in the test: the wall heights it got right were low walls of 3.6 to 6.6 ft.
- **Dimension lines.** On busy sections a dimension can be paired with the wrong level words. Check each dimension-line reading against the section.
- **Scanned sheets.** On 32 scanned pages, OCR in 0.2.3.7 found 9 of 72 heights. All nine were elevations of floors or structure; none was a ceiling or wall height. Correction suggestions are never applied until you confirm them.
- **Scan building.** It can merge a room with its neighbours, or cut one short at a tub, toilet stall or counter. On 87 rooms from 24 projects it had never seen, it gave an outline for 63. 43 were within 5% of the measured area, and 6 were more than 25% off, 5 of them marked as doubtful. 24 rooms had no outline. On 8 of the plans the select button took 54 outlines: 45 were right, and 9 were wrong or only part of a room, among them an open stair and a screened porch. On one page that shows the same floor four times it took the same rooms again and again, about three times the right area: draw a frame around one plan. An outline taken over from Find room can lose a mark the scan had given it. Look at every outline before you use **Select all rooms except red, gold, unticked doubtful and added ones**. Check every scanned room against the plan.
- **Find room.** On the same 87 rooms, 48 were within 5% of the measured area and 62 within 10%. Three were more than 25% off with no warning: a bathroom without its shower, a washroom without the shower room beside it, and a stair without one of its flights. Two more were 10 to 25% off with no warning, and six gave no result. 8 of the 33 bathrooms and washrooms were cut off, 2 of them with no warning. Three rooms came out more than three times too large, all with a warning. Where inside walls are drawn hatched or dashed, trace the rooms by hand. Compare the area shown with the plan before you choose Continue. If it is wrong, cancel and use Guide room or trace by hand.
- **3D model.** It shows your measurements, not the drawing.
- **Speed.** Speed was not measured on your own PC. Use Run Performance Test (section 18).
- **Check before quoting.** Check every proposed height and room against the drawing, and run the readiness check before a customer export.

## 15. Review dashboard

Choose **Dashboard** on the toolbar.

- The top line repeats your Level 4 rate and crew production (change them under **Board & pricing**). Everything is computed on your computer from the saved project; nothing is uploaded.
- A count button appears for each state that has measurements (Confirmed, High, Medium or Low confidence, Ambiguous, Conflict, Missing, Checked, Not reviewed, No height source), with the number of measurements and their area. Conflicts and ambiguous rooms are shaded red. Click a button to filter.
- Filter by **State**, **Page** and **Surface**, search any text, or tick **Open items only**.
- Select a measurement to see its height, source and evidence.
- **Try a corrected height (nothing is saved):** type a height and the panel shows the change in installed area, sheets, subtotal, total and crew weeks. Nothing changes until you use **Edit height with its evidence…**.
- **Go to the height's drawing note** opens the page and rings the note; **Show page in 3D** opens the model; **Project hierarchy…** opens section 16.
- The Heights window also shows the effect of the height you type before you save.

![The review dashboard on the test project: counts, filters, one measurement selected, and the corrected-height preview box (window picture from the Windows test run).](manual-img/05-review-dashboard.png)

## 16. Project hierarchy

From the dashboard choose **Project hierarchy…**. The tree shows Project › Building › Floor › Suite › Room › Wall › Face › Layer or Opening, and Room › Ceiling › Plane, Bulkhead or Soffit, each with its area, except layers and openings. Select a measurement and choose **Show selected measurement on the drawing**.

- One building per project and one floor per drawing page. A suite is shown only when the room name carries a unit or suite number; otherwise "No suite". Rooms without a name are "Unassigned".
- The names in the tree come from your saved measurements and stay the same each time you open the project. Nothing new is saved.

![The project hierarchy of the test project (window picture from the Windows test run).](manual-img/06-hierarchy.png)

## 17. Dimension lines on sections and elevations

Auto heights now looks for vertical dimension lines: a vertical line with tick marks, arrows or filled round dots at both ends, and a length lettered beside it (8'-0", 9'-1 1/2", 2438, 2.46 m, 8.5', or in two units: 8'-1" [2.46M]). A fraction lettered apart from its inches is often joined to them, but not always. If it is not, the height can be missing or wrong, and such a row can start ticked: compare it with the drawing. The words at each end say what it measures:

- floor to ceiling (U/S CEILING, CLG, FIN CLG) gives a ceiling height;
- floor to plate (T/O PLATE, TOP PLATE, BRG) gives a wall height, which starts unticked;
- floor to underside of structure (U/S JOIST, U/S DECK) gives the height to the structure;
- floor to floor (LEVEL 2, MAIN FLOOR, T/O SLAB) gives a storey height, used as evidence only.

On a page whose text was added by a scanner they are Low and start unticked. On a page that Windows OCR has to read, dimension lines are not read at all: look at those sections yourself. These readings are not carried to rooms on another sheet. Click the dimension with **Pick height** (section 21) and choose the walls or ceilings it is for.

The length is compared with other dimensions near it, not with the printed scale or your calibration. One that disagrees with them is left out of the list. So is a line when the elevations printed at its ends give another height, or when it runs past another floor to the structure above. A dimension that stands alone cannot be checked and is still used: compare it with the scale yourself. Dimensions with no recognisable end words are not used, with one exception: on a sheet titled as a section, room heights dimensioned one storey above another on the same line are read as ceiling heights when at least one starts at a named floor. A dimension lettered as a window, door, sill, guard, counter or similar is not used. Check every dimension-line reading against the section: the end words are matched by position, and on busy sections the wrong words can be picked (see section 14).

## 18. Run Performance Test

Open a project that has a drawing (the worked example will do). Choose **Performance test** on the toolbar, tick the sizes (10, 25, 50, 100 and 250 pages) and choose Run. The app writes synthetic drawing sets, scans each one with one thread and with every core, scans again from the cache, and times the estimate and the 3D model. Results are shown and saved to Documents\Drywall Estimator Pro\Performance-<date>.csv. Nothing is uploaded. Real drawings with dense linework take longer than these synthetic pages.

![Choosing the page counts for the performance test (window picture from the Windows test run).](manual-img/08-performance-test.png)

![Results of a 10-page run on the Windows test machine. Your own computer will give different times (window picture from the Windows test run).](manual-img/09-performance-results.png)

## 19. Floor heights: type each height once

Most floors have one wall height and one ceiling height. **Floor heights**, beside **Auto heights** on the toolbar, lets you type them once for each drawing page.

1. Choose **Floor heights**. Every page with measurements has a row with two boxes, **Wall height** and **Ceiling height**. The grey line says how many walls and ceilings on that page still need one.
2. Type the heights: 9, 9' 6", 114" and 2700 mm are all understood. A blank box changes nothing. Enter goes to the next box.
3. Read the lines that appear under the page: how many walls and ceilings change, what they are now, and which ones stay and why.
4. The line at the bottom gives the installed area, the sheets and the price now and with the new heights. Nothing is saved until you choose **Apply heights**. **Undo edit** puts everything back in one step.

**What it fills in by itself:** ceilings with no level, and walls that still have the height typed for **Scan building**. A wall you marked as checked, or whose height you changed in the scan's room list, stays. On a page scanned before 0.2.3.7, no scanned wall changes by itself if their heights differ.

**What the two ticks do.** Both are off when the window opens.
- **Also replace heights that were entered, read or checked earlier** includes those heights too.
- **I checked these heights against the drawings. Lock them.** confirms every height it sets. Auto heights then leaves them alone.

**What it never changes:** locked heights, heights that **Auto heights** marked as Conflict or Ambiguous when you applied it, sloped ceilings, vaults, bulkheads and soffits, walls whose height varies, and walls raised above the floor. Change those one at a time in **Heights**. If Auto heights was not applied, this window cannot know that the drawings disagree about a room.

- A row is one drawing page, not one storey. Where two floors are drawn on one page, type the height most rooms share, then change the others in **Heights**.
- A wall with an opening that does not fit the height you type stays as it was, and the window says so. The next time, that wall needs the first tick if the other walls of the page were filled in without it.
- Below the boxes is a list of the heights Auto heights found on these drawings, once you have run it since opening the job. It says what to check about a height, for example that a ceiling is low or that the height was worked out from two elevations. It is there to compare with. Nothing from it is filled in for you.

![Floor heights: the heights typed for two pages, what will change, what stays and why, and the price before and after (window picture from the Windows test run).](manual-img/14-floor-heights.png)

## 20. Scan building: step by step

The pictures of the review window are in section 2.

1. Calibrate every floor plan page first. Only calibrated pages can be scanned.
2. Choose **Scan building** on the toolbar. The app first reads the schedules and notes in the drawings.
3. The window **Building takeoff** lists the calibrated pages. Every page without measurements is already ticked. Untick roofs, ceiling plans, elevations, sections and alternate layouts, so that each level is ticked once. A page you scanned before starts unticked.
4. Type the **Typical wall height** in feet (9 or 9' 6"). Choose the wall board, the ceiling board and, if you want one, a board for bathrooms. Leave the two options for fine lines and 45° walls off at first: they can also pick up hatching and symbols. Choose **Continue**.
   The next window, **Frame the floor plans**, is optional. Hold the left mouse button and drag a frame around the floor plan of each page in the list. Only what is inside is scanned. Keep the outer walls inside the frame: a room it cuts can be missing or wrong. If two different floors are on one page, draw a frame around each. If the page shows the same floor more than once, draw a frame around only one of the plans, or its rooms are counted several times. A page has one scale, so leave out a plan drawn at another scale. **Take away** removes one frame, **Whole page** removes all frames of that page. Your frames stay until the drawing is closed. Choose **Scan plans**.
5. Each page opens in its own review window. A page where no room was found is skipped: the message at the end names it, and so does the question before an early save. Red text at the top says how many outlines are doubtful. Brown text names rooms that are in no outline. If neither is there, that does not mean that everything is right.
6. No room starts ticked. **Select all rooms except red, gold, unticked doubtful and added ones** ticks the others in one step. Use it first or not at all: later it also ticks rooms you left out on purpose. It does not check anything.
7. Go down the room list. Click anywhere in a row to see that room alone, and compare its outline and area with the plan. A click on the area or on red text also changes that tick. Tick the box beside the area of every room you want to keep, and untick what is wrong or is no room. A doubtful room also needs a tick on its red line.
8. Check the name, the boards and the wall height in the row. **Gaps** lists the possible doors, windows and other openings of that room. Nothing is deducted until you open it, check width, height and sill against the schedule, and choose **Apply**.
9. Choose **Continue** when the page is finished. A page with no room ticked is left out without a question; if you change it later, the question before saving names it. From the second page on, the button **Back to page …** opens the page before it again, as you left it. After the last page a message gives the area, the sheets and the price before tax of the whole job, not only of this scan. Choose **Save the reviewed pages** (the button names their number) to save all pages together. It is the green button. **Back to the review**, Enter, Esc and the X go back to the last page.
10. Measure the rooms that are missing with **Find room**, **Guide room**, **Wall** or **Ceiling**.

- **Red outlines overlap.** Keep only one of them, or set the wall board or ceiling board that repeats to **Exclude**. **Gold** outlines have an entry the app filled in: check the doorway and the closet.
- **A door between two rooms counts on both sides.** Enter it in both rooms. Or enter it once and tick **Mirror confirmed through-openings onto matched opposite faces (within 15 in)** below the room list, then check the other room after saving.
- **Nothing is saved before you choose to save.** Esc, **Cancel** or the X in the review, and Esc while a page is scanned, ask first when you reviewed or changed something. You can go back, save the pages where you pressed **Continue** with rooms ticked, or throw everything away. The page you are working on is not saved until you press **Continue** there. When there is no such page, there is no button to save. The message names the pages that saving would leave out. When nothing was reviewed or changed yet, the scan ends without a question. A power cut or a crash still loses an unsaved scan, so on a big job scan a few pages at a time.
- **Scan first, measure the rest later.** A page with a measurement made by hand, with Find room or with Guide room cannot be scanned again until you delete that measurement. A page with locked heights cannot be replaced until you unlock them, so do that before the scan. If the app refuses such a page during the review, untick all its rooms and any red lines you ticked, and choose **Continue**. The other pages are then not lost.
- Scanning a page again replaces its earlier scan and everything you changed in it.
- **Undo edit** takes a saved scan back in one step.

![The review of the second page, with the button that goes back to the first (window picture from the Windows test run).](manual-img/18-scan-review-back.png)

![The question before a scan ends: nothing is thrown away unless you choose it (window picture from the Windows test run).](manual-img/17-scan-question.png)

## 21. Pick height: use a height printed on the drawing

Auto heights misses many printed heights, above all those of walls. When you can see one on a section, an elevation or a ceiling plan, click it.

1. If the height is for one wall or ceiling, select it first. Otherwise go on: the window lists all of them.
2. Choose **Pick height** on the toolbar and turn to the page where the height is printed. You can turn pages before you click. Esc ends it.
3. Click the number itself, for example 8'-0" or 2440. A click on words without a number can take the number of the line above or below.
4. Compare the enlarged picture with the box **Height**. The text beside the picture repeats the printed words and says what was taken for granted, for example "No unit is printed at 2440. It was taken as millimetres." When several numbers are printed there, press the right one. A size such as 10' x 12', and four digits that may be a room or door number, are offered but not filled in. A spacing, a width or a length that the drawing names right behind the number (4'-0" O.C., 3'-0" WIDE) is not filled in either. Its button is still there: do not press it. A plain dimension on a plan is filled in like a height: do not save it. You can also type the height yourself.
5. Tick the walls and ceilings that get this height. The one you selected first is ticked already. With the two lists you can show one page, or only walls or ceilings, and **Tick all shown** ticks what is shown. A row that cannot take the height says why.
6. Read the line at the bottom: the area, the sheets and the price of the whole job now and with this height. Then choose **Save height**. **Undo edit** takes it back in one step.

**From two level marks.** A section often prints levels and not heights. Click the upper mark, for example T.O. PLATE 109'-1 1/8", choose **Click the mark of the floor below**, and click the mark of the floor on the same page. The box then holds the difference, here 9'-1 1/8" over a floor at 100'-0". Check that no other floor is between the two marks.

**Elevation or storey height?** The app fills in any length from 3 to 60 ft that is not marked as something else. A number beside the storey levels of a section often runs from floor to floor and includes the floor: click the clear height from floor to ceiling. A number at a level dot is an elevation: on one house CL 5542 gave 18.2 ft, where the ceiling is 7.9 ft high.

- **The app does not know what a number measures.** 8'-0" can be a window head, a door, a cabinet or the width of a room. Look at the picture.
- **It does not warn when the words beside the number say acoustic tile, bulkhead, peak, varies or minimum.** Read them yourself before you save.
- In some PDFs a fraction comes in pieces, or every letter stands by itself. The app puts these together again: 7'-1 1 2" is read as 7'-1 1/2", and 8'-03 4" as 8'-0 3/4". Where it sees that a part is missing it fills in nothing. It does not always see it, least of all in slanted lettering and in text that stands upside down: compare every figure in the box with the picture, and with the metres if they are printed there.
- **A number can be covered on the drawing,** for example by a coloured area, and the app still reads it. If the picture shows no number there, do not use the value.
- **A range gives the number you clicked.** 8'-0"-9'-0" gives 8'-0" on the left and 9'-0" on the right. The window does not say that it is a range.
- A number printed as a level, and one under 3 ft or over 60 ft, is not filled in as a height. A level mark without a name or a sign can still look like a height. The box then has a wrong value: do not save it.
- **On a scanned page** Windows text recognition reads the clicked place. It can misread a digit, and the window says so. **Esc** stops the reading and ends Pick height. After one minute the app gives up and the window opens with an empty box: type the height there. How often it is right on real scans has not been measured.
- A height saved this way counts as set by hand: Auto heights does not replace it unless you tick its row. Tick **I checked this height against the drawing. Lock it.** if nothing should change it.
- It cannot be used for the measurements **Floor heights** never changes: locked heights, sloped ceilings, vaults, bulkheads and soffits, walls whose height varies and walls raised above the floor. A height marked Conflict or Ambiguous can be settled with it.
- **Review queue** shows the clicked place again (section 5).
