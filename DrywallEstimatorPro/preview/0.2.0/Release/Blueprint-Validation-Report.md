# Drywall Estimator Pro 0.2.3.9 / Blueprint validation report

Part 1 is the new test of 0.2.3.9. Parts 2 to 5 are the 0.2.3.8, 0.2.3.7, 0.2.3.6 and 0.2.3.5 tests. Part 6 is the 0.2.3.3 report, kept for its OCR, cross-sheet, geometry and speed results, which were not measured again.

## Part 1: 0.2.3.9 on drawings it had never seen

**Summary.**
- **Ceiling heights from other sheets.** 29 of 165 rooms with a printed ceiling height got it (0.2.3.8: 16). 3 got a wrong height, and 2 got one although none is printed for them (0.2.3.8: none). All 18 new offers start unticked. Only 4 of the 18 are for drywall ceilings, and 11 are for acoustic tile.
- **Pick height (new).** A click on a printed ceiling height filled in the right one in 61 of 71 cases, on a bulkhead in 8 of 11 and on a wall height in 6 of 8. Those 6 are all low walls of 3.6 to 6.6 ft: no full wall height was in this test. No misread number was filled in. But of the 103 values it filled in 16 are elevations or storey heights and 2 are plain lengths, not the height of a room, and the window gives no special warning.
- **Rooms.** No better and no worse than 0.2.3.8. Find room was within 10% of the area on 62 of 87 rooms in both versions, Scan building on 52 (51). The new bathroom warnings found nothing here.
- **Frames.** On 8 plans the frames took away 115 of 263 outlines, and none of the 115 was a room of the framed floor plan.
- **Heights printed as text with a value.** 160 of 379 found (42.2%; 0.2.3.8: 155, 40.9%). None of the 8 printed wall heights was found (7 low walls and one 6" detail).
- The accuracy targets for walls (80%), ceilings (85%) and area (5%) are still missed.
- All references are Level C: prepared by AI and checked by a second AI pass. No estimator has verified them.

**How it was run.**
- 35 projects (41 PDF files, 1,301 pages), new to this work: 24 from the US, 5 from Canada, 2 from Australia, 2 from Ireland, and one each from Japan and South Korea. 25 are in feet and inches, 5 in metric units and 5 in both. 10 are houses, 9 schools and other public buildings, 7 townhouses, 4 apartment buildings, and 5 are industrial, retail or office buildings.
- Before any run, more drawings were left out because their site or title block limits how they may be used. They are named in Blueprint-Test-Manifest.json. For the same reason the drawings of UBC, Somerville, New Bedford, Winnipeg, Calgary, Surrey, Salmon Arm and CanadaBuys are no longer used in development.
- For each project, the 8 pages with the lowest SHA-256 of the page label were chosen, the same rule as for 0.2.3.5 to 0.2.3.8: 240 pages.
- AI readers listed the height statements without seeing the app or its results. A second AI pass made 8 corrections. The key holds 1,225 statements. 1,075 of them are about walls, ceilings or levels. 379 of these, in 23 files, are text in the PDF with a value and make up the main score.
- 87 rooms on 24 plans were measured twice, independently. The two areas never differed by more than 2.2%.
- New: 240 rooms on 42 plans were read for their ceiling height, on whatever sheet it is printed. 165 have one and 75 have none. Two readers agree on all of them; 4 more rooms on which they differ were left out.
- New: 291 places to click, taken from the key by a fixed rule: 245 printed values, and 46 words that are no height.
- New: the scan was also run with the frame that the measurers had drawn around each floor plan.
- The keys and the code were locked, then both versions were run once. The figures below are those of the locked code.
- After the test eight things were changed. The version you get has them, and the figures of the test are from before them.
- **Changed after the test: fractions.** Many PDFs store a fraction in pieces: without its stroke (7'-1 1 2"), run together with the inches (8'-03 4"), or with every figure as a text of its own. The locked code dropped many of them and took some of the top numbers for inches (8'-0 3/4" came out as 8'-3"), and it did not say so. Pick height now puts most of them together. Where it sees that a part is missing, or that two readings are possible, it fills in nothing. Of 26,208 made-up fractions of this kind, in many sizes and positions, the locked code read 1,161 right and 6,888 wrong, and the changed code 24,313 right. It filled in nothing at 1,873 and lost the fraction at 22, all of them in slanted lettering. Not every case is repaired: in slanted lettering, in text that stands upside down and in Auto heights a fraction can still be lost (see Known-Limitations.md).
- **Changed after the test: torn lettering.** Some drawing programs put every letter on the sheet by itself. The PDF library of the app (PDFium) then sometimes breaks a number in two (25'-8" came out as 2 and 5'-8"). In slanted lettering it can leave out the second of two equal figures (22'-11 5/8" came out as 22'-1 5/8"). All versions so far had this fault. The app now repairs most of this, also for Auto heights, dimension lines, room names and the tags of doors and windows. The search for words, the door and window tables, and the lists in the window Building takeoff do not have the repair yet (see Known-Limitations.md).
- **Changed after the test: lines that are read from the top down or upside down.** Where such a line held two numbers, Pick height could take the one at the other end. The app now sees from the letters which way a line is read. The blind check described below found this. The same goes for two short numbers on end, side by side, that the PDF library hands over as one line.
- **Changed after the test: angles.** The degrees, minutes and seconds of an angle on a survey (24° 21' 09") are no longer taken for feet and inches (21'-9"). Among the places described below are 69 where the app now sees an angle. At 17 of them the locked code had filled in a part of the angle as a length.
- **Changed after the test: inches that run into something else.** Of a size without spaces (10'6X5'0) the app filled in 10 ft, and of 7'6' it filled in 7 ft. Now it fills in nothing when a digit stands right behind the foot mark and cannot be read as inches. The locked code filled in a number at 17 of 35 such places in the drawings. Of a size without spaces that has its inch marks (3'-0"x6'-8") both numbers can now be chosen. The locked code offered only the first one.
- **Changed after the test: notes about gypsum board.** A height that comes from another sheet's note about all gypsum board ceilings now says so in its row. A note on the room's own page is only shown under Sources.
- **Changed after the test: room numbers without a name.** The row now says when the app read only the number of the room on the other sheet, and no name.
- **Changed after the test: the window for the frames.** It now says to frame only one plan when a page shows the same floor more than once.
- **What the new reading changes.** 30,535 places in 166 of 322 drawings were asked of the locked and of the changed code, the drawings of this test among them. They are numbers in feet with more figures in them or beside them, where such faults can happen. At 26,016 the answer is the same. At 1,482 the height is up to an inch more: at 1,262 a lost fraction or last figure is there now, and at 220 the app now reads the feet and not the metres printed beside them. At 1,531 a height is filled in where there was none. At 161 the height is another one by an inch or more, at 103 it is up to an inch less, and at 188 nothing is filled in any more. At the other 1,054 nothing was filled in before or after. Every kind of change was looked at, but not every place.
- **Blind check of the new reading.** 150 places with another answer were drawn at random, 20 to 40 of each kind, and two AI readers read them off the drawings without knowing what the app had answered. At 132 of them a number in feet stands at the click. There the locked code had filled in 7 right and 89 wrong values. Of the wrong ones 11 are the metres printed beside the same number, less than an inch away from the feet. The changed code first filled in 113 right ones and 1 wrong one. That fault was then repaired, and at the same places it now fills in 114 right ones and none wrong. At 18 it fills in nothing. Among those are 5 of the 7 that the locked code had right: 3 are now offered as a choice, and 2 are taken for a level. At the other 18 places the click is beside a number or on other text. There the app fills in the number of the same line at 8, a number under a coloured area that the drawing does not show, or only in part, at 7, and nothing at 2. At the last one it takes the words FRONT YARD, in a font that it cannot read, for 5217 mm, as the locked code did.
- **Numbers with the metres printed beside them.** These are another test. Of 3,699 such numbers the locked code read 2,864 in agreement with the metres, and the changed code 3,182 of 3,738. Of the other 556, 129 were not read in feet: at 85 the click of the test stands on words, at 27 the app cannot read the number and fills in nothing, at 9 it offers a choice, and at 8 it reads the metres or another number of the line. The other 427 do not agree with the metres. There the changed code reads the feet that the drawing prints, except at 2 where the drawing shows no number. At 131 of the 427 the difference is more than 0.6 inch: two AI readers who did not know the app's answers read the same feet at 129 and saw no number at 2. The other 296 are 184 different prints, and each was looked at. So the metres differ for other reasons: the drawing prints a rounded or another length, or the metres that the test took belong to the number beside it.
- **Auto heights with the changed code.** On all 322 drawings it gives 7,955 heights and not 7,888. Each of the 82 new and 15 lost ones was looked at on the drawing. Of the 82 new ones 80 have the number that is printed. The other 2 are wrong: a slab level of 75.22 metres, on two pages, is listed as 75.22 ft. Of the 80, 69 are also called what they are. The other 11 are the height of a wall light taken for a ceiling, the top of a wall called a basement level, and 9 steps, wall heights and roof heights called floor to floor. Of the lost ones 4 were right.
- **What that means for this test.** On its drawings every offered ceiling height, every tick and every line of Auto heights stayed the same. 3 of the 291 clicks now fill in a number where nothing was filled in: 7'-1 1/2" and 6'-6 1/2", plain dimensions on a floor plan, and 36" out of 33"-36", the mounting height of a grab bar. All three are read right, and none is the height of a room. So the changed code fills in 106 values and not 103. Find room gives the same areas. On one plan (f1-010) Scan building has 4 more outlines. One of them is a bathroom of the test, 19% too small and marked as doubtful, so 23 rooms have no outline and not 24.
- Five of the projects are buildings of the US military. The published files name them only by the name of the file, without room names, pages and addresses. The same now goes for two military buildings and one defence office in the older lists.

**Heights printed as text with a value.** "Matched" is the share of the app's readings that agree with the key.

| Surface | In the key | Found by 0.2.3.8 | Found by 0.2.3.9 | Matched, 0.2.3.8 | Matched, 0.2.3.9 |
|---|---|---|---|---|---|
| Ceilings, bulkheads and slopes | 209 | 77 (36.8%) | 82 (39.2%) | 83.7% | 80.4% |
| Walls, plates and structure | 33 | 4 (12.1%) | 4 (12.1%) | 80.0% | 80.0% |
| Levels | 137 | 74 (54.0%) | 74 (54.0%) | 86.0% | 86.0% |
| All | 379 | 155 (40.9%) | 160 (42.2%) | 84.7% | 82.9% |

- **Gained 5, lost none.** The five are a note for a whole ceiling plan in f3-003 and four ceiling heights under a room number in g1-002-2. All five are right on the drawing.
- **By kind:** 43 of 128 room ceilings (0.2.3.8: 38), 1 of 6 acoustic ceilings, 38 of 57 slopes, 3 of 6 plates, 1 of 19 heights of structure, 61 of 103 level marks and 13 of 34 floors. None of 8 bulkheads, 7 vaults, 3 notes about an opening to another floor and 8 wall heights (7 low walls and a 6" detail). In 8 of the 23 files nothing was found.
- **Readings that match nothing in the key:** 33 (0.2.3.8: 28). The 5 more are tags on one ceiling plan (f3-003). 2 are tile ceilings that the key files under another name. The other 3 are the undersides of drywall bulkheads that the app calls Ceiling.
- **Why 101 of the 144 ceiling, bulkhead and wall heights were missed:** 27 are dimension lines with a number and no word beside it. 16 are given in brick courses. 10 are bare heights on a ceiling plan, away from a room number. 9 stand in a room table with the inches as a small raised number. 6 say "minimum ceiling height", which the app leaves out on purpose. 5 are ceiling levels above a datum. The other 28 are rarer forms, such as HEIGHT (TYP), CL @ 2400mm, 1200mm HIGH WALL, a range, or CEILING HEIGHT TO BE 9'.
- **One new wrong reading** outside the pages of the key: in f3-011 a note about the mounting height of equipment is read as a 10'-0" ceiling for the whole sheet. It reached no room in the test.
- Counting everything in the key, with drawn or scanned text and statements with no value: 161 of 1,075 (15.0%; 0.2.3.8: 156). Windows text recognition was not used in this test.

**Ceiling heights that reach a room (240 rooms).**

| | 0.2.3.8 | 0.2.3.9 |
|---|---|---|
| 165 rooms with a printed ceiling height: the right one offered | 16 | 29 |
| A wrong one offered | 0 | 3 |
| Named in the row, not offered | 0 | 1 |
| Nothing | 149 | 132 |
| 75 rooms with none printed: a height offered all the same | 0 | 2 |
| Heights that start ticked, all as printed | 16 | 16 |

- **The 13 new right ones** come from a note for a whole ceiling plan (7) and a tag on it (1) in f3-003, from room numbers on the ceiling plan of g1-004-1 (4), and from the finish schedule of g1-002-2 (1). No room that 0.2.3.8 had right was lost.
- **All 5 wrong ones are in f3-003.** Its ceiling plan says ALL GYP BD CEILINGS ARE AT 9'-0" A.F.F. UNO. The app offered this height for 11 rooms, and none of them has a new drywall ceiling: 7 have tile at 9'-0", 2 have tile at 8'-0" (their tags were not read), one has an open ceiling and one keeps its old ceiling. The row showed the note, but did not say that it is about gypsum board. It does now. The fifth is 7'-0", the tag of a lowered strip, in a room with tile at 9'-0". That row warns of both.
- **Most new rows are not about drywall.** Of the 18 new offers 11 are for tile ceilings, 4 for drywall, and one each for a concrete, an open and an old ceiling. The row says that the ceiling may be tile, or shows a tile grid, for 6 of the 11.
- **One of the right ones repeats a mistake of the drawing.** The finish schedule of g1-002-2 gives 10'-11" for a room in a storey that is 8'-7" from floor to floor. The app does not compare the two.
- **One ticked height is only the middle of the ceiling.** A bonus room in f2-026 is 8'-0" high in the middle and slopes down to 5'-0" walls on both sides. The row does not mention the slope, in both versions.
- **Why 132 rooms got nothing:** in 26 the height stands in a note for a whole storey or plan. In 21 the lettering is drawn as lines, so the PDF holds no words. In 19 the tag has a form the app does not know. In 12, all in one project, the app took the floor plan and the ceiling plan for different states of the building, because of the title of a legend. In 12 the height is printed for a typical unit only, or the room number lies outside the outline. In 11 the finish schedule has a form that is not read. In 9 the room number and the height on the ceiling plan were not brought together. In 9 the schedule is in another PDF. In 7 the height is only on a section or in a general note. The last 6 have other reasons.
- In 17 of the 22 projects with printed ceiling heights no room got one.

**Clicked heights (291 clicks).**

| What was clicked | Clicks | Printed height filled in | Offered as a choice | Not filled in | Another number filled in |
|---|---|---|---|---|---|
| Ceiling heights | 71 | 61 | 1 | 9 | 0 |
| Heights of acoustic ceilings | 6 | 6 | 0 | 0 | 0 |
| Bulkheads | 11 | 8 | 0 | 3 | 0 |
| Wall heights (6 clicks on low walls of 3.6 to 6.6 ft, 2 on a 6" detail) | 8 | 6 | 0 | 1 | 1 |
| Plates and structure | 15 | 4 | 1 | 10 | 0 |
| Storey heights, floor to floor | 8 | 8 | 0 | 0 | 0 |
| Steps and floor thicknesses | 12 | 0 | 0 | 11 | 1 |
| Elevations above a datum | 114 | 8 | 0 | 106 | 0 |
| Words that are no height | 46 | 0 | 0 | 46 | 0 |
| All | 291 | 101 | 2 | 186 | 2 |

- **No full wall height was in this test.** The 8 wall heights are low walls and a detail, so this table does not say how well a click works on a wall that goes up to the ceiling. On the development drawings 56 of 60 clicks on wall heights of 7 ft and more were right.
- **Reading.** No misread number was filled in. In the 2 clicks with another number the place in the answer key is wrong, and the app read what stands there. Both are plain lengths (7'-6" on a floor plan, 4'-6" in a detail), and the app filled them in like a height. In at least 5 of the clicks where nothing was filled in or a choice was offered, the place in the key is wrong too.
- **What it did not give.** With the ceilings printed as elevations there are 105 clicks on ceilings, walls and bulkheads. 86 gave the printed value. Of the other 19, 6 are given in brick courses, 5 have the inches as a small raised number, 3 stood on another number, 2 are a range, 2 have three digits and no unit, and 1 is under 3 ft.
- **Elevations.** 75 of the 114 were refused as a level, 20 are over 60 ft or under 3 ft, and in 11 nothing was read. 8 were filled in like a height, all on one metric house (g2-021): CL 5542 gives 18.2 ft, where the ceiling is 7.9 ft above its floor.
- **Storey heights.** The 8 are read as printed, but they include the floor, so they are too high for a wall or a ceiling. For these and for the elevations the window only says what it always says: "The app does not know what the number measures."
- **A mistake on a drawing is taken over.** One kitchen elevation in g2-020 prints 4800 where the drawing shows about 2400.

**Rooms (87).**

| | Find room 0.2.3.8 | Find room 0.2.3.9 | Scan building 0.2.3.8 | Scan building 0.2.3.9 |
|---|---|---|---|---|
| Rooms with a result | 81 | 81 | 61 | 63 |
| Median area error | 3.7% | 3.7% | 2.1% | 2.5% |
| Within 5% | 48 | 48 | 43 | 43 |
| Within 10% | 62 | 62 | 51 | 52 |
| More than 25% off | 14 | 14 | 5 | 6 |
| More than 25% off, no warning | 3 | 3 | 1 | 1 |
| 10 to 25% off, no warning | 3 | 2 | 3 | 2 |
| Warned | 32 | 34 | 18 | 22 |
| Warned although within 10% | 19 | 20 | 12 | 14 |

For Scan building "warned" means marked as doubtful. "Added by Find room" is not counted as a warning, although the select button never takes such a room.

- **Bathrooms did not improve.** 33 of the 87 rooms are bathrooms, washrooms or locker rooms. Find room cut off 8 of them by more than a tenth. 6 had a warning and 2 did not, exactly as in 0.2.3.8.
- **New outlines and marks.** 2 rooms have a scan outline that had none: one is 10% too small and one 41%, both marked as doubtful. 24 rooms have none (0.2.3.8: 26). On the 24 plans 312 of 600 outlines are marked (0.2.3.8: 272 of 574). 40 marks are new: 13 stand on an outline that is wrong or only part of a room, 24 on a right one, and 3 could not be decided. 21 of the 24 right ones are rooms that 0.2.3.8 did not show at all.
- **What else the scan outlines.** 8 of the 24 plans, taken by a fixed rule, were gone through by eye. Of 263 outlines 81 are rooms with a right outline, 75 are rooms with a wrong one or only part of a room, and 107 are no room: title blocks, dimension strips, racks and porches (0.2.3.8: 260, of these 79, 74 and 107). 105 of the 107 are marked as doubtful or say "Added by Find room".
- **The select button** took 54 outlines on these 8 plans: 45 right ones and 9 that are wrong or only part of a room (0.2.3.8: 56, 11 of them wrong).
- **The same floor several times.** One page of f3-009 shows the same floor four times. The button took 13 outlines there with 2,506 sq ft. They are only 5 different rooms with about 820 sq ft.
- **With the frames** the 8 plans have 149 outlines and not 263: 115 are gone and 1 is new. 27 of the 115 were right rooms, but on other plans of the same page. The new one (f2-025, 27.9 sq ft) carries no mark, and the button takes it. The button took 39 outlines, 6 of them wrong. On all 24 plans there are 356 outlines and not 600, and the scan took 41 seconds and not 70. The 87 measured rooms came out the same with and without frames.
- **The mistakes of Find room,** in the 25 rooms that are more than 10% off or have no result: in 5 a tub, shower or toilet stall was left out. In 4 the outline ran out through a door or an open side. 4 were refused because of furniture, notes, floor hatch or grey walls, and 2 because of slanted walls. 3 stopped at a printed name, a dimension or a grid line, and 2 at tile lines or a counter. 2 took in a closet, 1 left out part of a stair, and 2 come from the test itself (see below).

**The silent errors.** Each was looked at on the drawing afterwards.

| Room | Find room | Scan building | What happened |
|---|---|---|---|
| Bath (front), f2-051 | -39% | no outline | The shower and a strip at the door were left out |
| Room 2 of f3-019 (name withheld) | -35% | no outline | A washroom without the shower room beside it. The plan measures the two apart, the answer key together |
| Room 4 of f3-019 (name withheld) | -26% | -26% | A stair without one of its flights and a passage |
| Bedroom at the right, g2-001 | +20% | no outline | Find room refused the click in this bedroom. The test clicked again a little beside it and got the bedroom next door |
| Bedroom (rear), f2-051 | +10% | +15% | Find room took in the built-in closet, Scan building the elevator shaft |
| Bedroom, g2-020 | within 10% | +12% | Scan building took in the closet |

All of these are the same in 0.2.3.8. That version had one more: a bedroom with its closets in f1-004, 12% too large. It has a warning now.

**Compared with development.** On the 209 rooms used while making the changes, Find room has 126 within 5% (60%) and Scan building 112 (54%). Here it was 48 and 43 of 87 (55% and 49%). Find room outlines that are more than 10% off with no warning went from 11 to 3 there, and from 6 to 5 here. Of 87 rooms there with a printed ceiling height 27 got the right one (31%) and none a wrong one. Here 29 of 165 did (18%), and 3 got a wrong one. Clicks on ceiling heights did as well here as there: with those printed as elevations, 66 of 80 gave the right number (there 239 of 291). Clicks on walls cannot be compared, because only low walls and a detail were in this test (6 of 8; there 67 of 83). Expect the lower figures on your own jobs.

Files: Held-Out-Heights-0239.csv, Held-Out-Rooms-0239.csv, Held-Out-Ceiling-Heights-0239.csv, Held-Out-Clicks-0239.csv, and Blueprint-Test-Manifest.json for the source of each drawing.

## Part 2: 0.2.3.8 on drawings it had never seen

**Summary.**
- Scan building: 43 of 100 rooms within 5% of the area (0.2.3.7: 23), and 74 rooms with an outline (60). More than 25% off and not marked as doubtful: 1 (0). That one was added by Find room, so the select button never takes it.
- Find room: 52 of 100 rooms within 5% (0.2.3.7: 51). More than 25% off with no warning: 3 (8).
- Heights printed as text with a value: 268 of 677 found (39.6%), exactly the same ones as 0.2.3.7. The new forms are hardly ever printed on these drawings.
- Printed wall heights: none of 36 found. Walls, plates and structure together: 2 of 114.
- Heights that start ticked on the 30 plans: 5 (0.2.3.7: 9). 3 are right (6) and 2 are wrong, the same 2 as in 0.2.3.7. The 3 right ones that are gone belong to rooms Find room gives no outline for any more. The other one that is gone is a low ceiling, which now starts unticked.
- The accuracy targets for walls (80%), ceilings (85%) and area (5%) are still missed.
- All references are Level C: prepared by AI and checked by a second AI pass. No estimator has verified them.

**How it was run.**
- 39 projects (43 PDF files, 1,610 pages), new to this work: 26 from the US, 12 from Canada and one from Japan. 30 are in feet and inches, 5 in metric units and 4 in both. Last time 35 of 39 projects were Canadian, so these figures and the ones in Part 3 come from different kinds of drawings.
- Before any run, 11 more projects were left out because their site or title block limits how the drawings may be used. They are named in Blueprint-Test-Manifest.json. A file that repeated a project and one without a drawing were dropped too.
- For each project, the 8 pages with the lowest SHA-256 of the page label were chosen, the same rule as for 0.2.3.5 to 0.2.3.7: 250 pages.
- AI readers listed the height statements without seeing the app or its results. A second AI pass made 22 corrections. The key holds 1,139 statements. 897 of them are about walls, ceilings or levels. 677 of these are text in the PDF with a value and make up the main score.
- 102 rooms on 30 plans, one plan each from 30 of the projects, were measured twice, independently. The 100 that agreed within 5% are used. Two washrooms differed by 5.5% and 6.5% and were left out. 29 of the 100 are bathrooms, washrooms or toilet rooms.
- The keys and the code were locked, then both versions were run once. The room and height code was not changed afterwards. Afterwards only the review window of Scan building was changed: one more message and a clearer line at the top (see the change log).

**Heights printed as text with a value.** "Matched" is the share of the app's readings that agree with the key.

| Surface | In the key | Found by 0.2.3.7 | Found by 0.2.3.8 | Matched, 0.2.3.7 | Matched, 0.2.3.8 |
|---|---|---|---|---|---|
| Ceilings, bulkheads and slopes | 193 | 88 (45.6%) | 88 (45.6%) | 76.5% | 80.7% |
| Walls, plates and structure | 114 | 2 (1.8%) | 2 (1.8%) | 28.6% | 28.6% |
| Levels | 370 | 178 (48.1%) | 178 (48.1%) | 61.6% | 61.6% |
| All | 677 | 268 (39.6%) | 268 (39.6%) | 65.2% | 66.2% |

- **Nothing gained, nothing lost.** On the development drawings 0.2.3.8 found 87 more heights, 79 of them on the drawings of the last test. Here it found none. The text of all 1,610 pages was searched for the new forms. A drywall ceiling height like "2750 mm GWB", a height under a ridge beam, a dimension in two units, KNEE WALL HEIGHT and GWB BULKHEAD @ are not printed on any page.
- **By kind:** 43 of 98 room ceilings, 17 of 25 acoustic ceilings, 13 of 23 slopes, 15 of 19 notes about an opening to another floor, and none of 25 bulkheads and 3 vaults. None of 36 wall heights, 2 of 20 plates and none of 58 heights of structure. 167 of 317 levels and 11 of 53 floors.
- **Readings that match nothing in the key:** 137 (0.2.3.7: 143). 111 are levels, floors and storey heights, 21 belong to ceilings and slopes, 5 to walls and structure. The 6 fewer are lines of a legend, so dropping them is right. All 9 readings of the kinds ceiling, plate and structure were looked at: 7 are right. The other 2 are the head room over a stair, taken for a ceiling height. They start unticked now.
- **Why 409 heights were missed.** The largest groups: 92 bare floor elevations beside a round symbol, 59 of them on one parking plan; 55 level marks in feet with metres in brackets, on one project; 42 bare heights beside a symbol on a ceiling plan, on 2 projects; 33 level or roof marks with an unknown name or layout; 29 plain dimensions with no words beside them; 23 heights inside a note about a wall type; 21 plate or level marks with a second value in brackets, on one project. 17 were read with the right value, but the key files them under another kind.
- **What starts ticked.** A test program put a small room around each of the 124 ceiling heights read in these files. 40 of them would start ticked (0.2.3.7: 57). Of the 17 that no longer do, 2 were wrong (head room over a stair) and 1 belongs to another place. The other 14 are printed as ceiling heights: 12 are 7'-0" or less, and 2 are on drawings that also name acoustic tile. They need one more click.
- **What a contractor gets on the 30 plans.** After Scan building, Auto heights had a height for 8 of 1,380 wall and ceiling rows (0.2.3.7: 6 of 1,048). One click of Find room at each height note outside the outlines gave 16 more rows, 6 with a height (26 and 14). 5 rows started ticked (9): 3 were right (6) and 2 were wrong (the same 2). One is the 8'-0" of a strip beside the door of a bedroom whose ceiling slopes (d1-030). The other is the 8'-2" of one bedroom, on an outline that holds a whole attic floor (d1-051). Scan building had marked that outline as doubtful. Auto heights does not say so.
- **Most printed ceiling heights do not reach a room.** 34 of the 100 measured rooms have a ceiling height printed somewhere in the set. 3 of them got one from the app. In 20 of the others, taken by a fixed rule, the height was on a ceiling plan, in a finish schedule or on another view in 15. One finish schedule (d4-035) lists 15 drywall ceilings with their heights, and none of them was read.
- Counting everything in the key, with drawn or scanned text and statements with no value: 268 of 897 (29.9%) in both versions. Windows text recognition was not used in this test.
- The review found places where the key itself is doubtful, such as roof marks filed as structure. The score was left as it was.

**Rooms (100).**

| | Find room 0.2.3.7 | Find room 0.2.3.8 | Scan building 0.2.3.7 | Scan building 0.2.3.8 |
|---|---|---|---|---|
| Rooms with a result | 97 | 95 | 60 | 74 |
| Median area error | 3.9% | 3.8% | 18.1% | 2.7% |
| Within 5% | 51 | 52 | 23 | 43 |
| Within 10% | 61 | 60 | 27 | 49 |
| More than 25% off | 27 | 24 | 25 | 18 |
| More than 25% off, no warning | 8 | 3 | 0 | 1 |
| 10 to 25% off, no warning | 2 | 4 | 2 | 4 |
| Warned | 46 | 45 | 38 | 22 |
| Warned although within 10% | 20 | 17 | 7 | 2 |

For Scan building "warned" means marked as doubtful. "Added by Find room" is not counted as a warning, although the select button never takes such a room.

- **Where the gain comes from.** 31 of the 74 outlines were taken over from Find room: 24 are within 5% and none is more than 25% off. 15 rooms were added: 12 are within 5% and 1 is more than 25% off. The scan's own 28 outlines are still poor: 7 within 5% and 17 more than 25% off, all 17 marked as doubtful.
- **26 rooms have no outline** (0.2.3.7: 40). In 8 of them Find room was within 10% but had a warning, so the scan did not add the room. For about half of the 26 nothing on the screen says that a room is missing.
- **What else the scan outlines.** 12 of the 30 plans, taken by a fixed rule, were gone through by eye. Of 220 outlines 54 are rooms with a right outline, 59 are rooms with a wrong one, and 107 are no room of the floor plan: 48 boxes of the title block or notes, 23 on a ceiling plan of the same sheet or in a crossed-out area, and roofs, elevations, a crawl space and others. 100 of the 107 are marked as doubtful or say "Added by Find room". 0.2.3.7 had 182 outlines: 37, 58 and 87.
- **The select button** took 40 outlines on these 12 plans: 29 right ones, 4 wrong ones and 7 that are no room (0.2.3.7: 33, of these 19, 3 and 11). About 98 rooms and closets on these plans are in no outline.
- **Find room** refuses 5 rooms (0.2.3.7: 3). The bath and the bedroom of unit D on d2-008 are new: the step that takes off dimension lines also removed the inner face of a hatched wall there. 0.2.3.7 had both within 10%. On the same plan Find room no longer gives an outline for a bathroom and a dining area with kitchen in unit A, which are not among the 100 rooms.
- **The most common mistakes of Find room,** in the 40 rooms that are more than 10% off or have no result: 10 were cut off at a tub, shower, toilet stall or counter; in 10 another line was taken for a wall; in 8 the inside walls are drawn hatched, dashed or as thin double lines and were not seen.
- The reference areas looked right in all 40 rooms.

**The silent errors.** Each was looked at on the drawing afterwards.

| Room | Area error | What happened in Find room |
|---|---|---|
| Closet, e2-001 | 349 instead of 7.5 sq ft | Did not see the hatched inside walls. Same in 0.2.3.7 |
| Bedroom 3, d2-005 | +41% | Took in the walk-in closet and the hall closet. Same in 0.2.3.7 |
| Bath 3, d1-007 | -35% | Left out the shower. Same in 0.2.3.7 |
| Bath with tub, unit F04, d2-024 | -25% | Stopped at a line drawn across the tub. 0.2.3.7 was 48% off |
| Bedroom 2, d1-008 | -24% | Stopped at a dimension line beside the bed on a scanned plan, and ran through the closet into the hall. Same in 0.2.3.7 |
| Bedroom 1, e1-RZ000134 | -14% | Left out the corner at the door. Same in 0.2.3.7 |
| Bedroom, unit C, d2-008 | -11% | Stopped at a dashed double line. 0.2.3.7 was 39% off |

- **Scan building** has the same mistake in five of these rooms with no doubt shown. Bedroom 3 and the bedroom of unit C say "Added by Find room", so the button leaves them out. The bath of unit F04, Bedroom 2 and Bedroom 1 have no mark, and the button takes them. 0.2.3.7 had marked the bath and Bedroom 1 as doubtful.
- **Other marks that were lost.** Wash Down 119A on d4-034 is only about half the room now, with no mark; 0.2.3.7 had the whole room, marked as doubtful. A crawl space on d1-008 and a strip of a ceiling plan on d4-032 are no longer marked either.

**Compared with development.** On the 316 rooms used while making the changes, Scan building went from 96 to 170 rooms within 5% (54%), and Find room from 188 to 199 (63%). New drawings gave 43 and 52 of 100. So the gain of Scan building carried over, at a lower level. The gain in heights did not: 87 more on the development drawings, none here. Expect the lower figures on your own jobs.

Files: Held-Out-Heights-0238.csv, Held-Out-Rooms-0238.csv, and Blueprint-Test-Manifest.json for the source of each drawing.

## Part 3: 0.2.3.7 on drawings it had never seen

**Summary.**
- Heights printed as text with a value: 190 of 462 found (41.1%). 0.2.3.6 found 162 (35.1%) on the same pages. None that 0.2.3.6 found was lost.
- Only 3 of the 28 extra finds are ceiling heights. The rest are levels and structure. Printed wall heights: 2 of 35 found, the same as 0.2.3.6.
- Find room: 47 of 91 rooms within 5% of the area (0.2.3.6: 40). More than 25% off with no warning: 2 (0.2.3.6: 6).
- Scan building: the same outlines as 0.2.3.6, 27 of 91 within 5%. More than 25% off with no warning: 1 (0.2.3.6: 2).
- The accuracy targets for walls (80%), ceilings (85%) and area (5%) are still missed.
- All references are Level C: prepared by AI and checked by a second AI pass. No estimator has verified them.

**How it was run.**
- 39 projects (78 PDF files, 1,466 pages), new to this work: 35 from Canada and 4 from the US. 9 are from Alberta. Some older test files are recorded only by file name, so a repeated project cannot be fully ruled out. Two files that repeated a project were found and left out before the test.
- For each project, the 8 pages with the lowest SHA-256 of the page label were chosen, the same rule as for 0.2.3.5 and 0.2.3.6: 284 pages.
- AI readers listed 1,117 height statements without seeing the app or its results. A second AI pass made 20 corrections, which brought the key to 1,133. 462 of the wall, ceiling and level statements are text in the PDF with a value and make up the main score.
- 91 rooms on 27 plans were measured twice, independently. All 91 agreed within 5%.
- The keys and the code were locked, then both versions were run once. The room and height code was not changed afterwards.
- 13 of the 39 projects come from CanadaBuys, the federal tender site. Its terms may limit how its documents can be used, so the results are also given without them.

**Heights printed as text with a value.** "Matched" is the share of the app's readings that agree with the key.

| Surface | In the key | Found by 0.2.3.6 | Found by 0.2.3.7 | Matched, 0.2.3.7 |
|---|---|---|---|---|
| Ceilings, bulkheads and slopes | 137 | 39 (28.5%) | 42 (30.7%) | 32.6% |
| Walls, plates and structure | 87 | 9 (10.3%) | 20 (23.0%) | 52.6% |
| Levels | 238 | 114 (47.9%) | 128 (53.8%) | 57.4% |
| All | 462 | 162 (35.1%) | 190 (41.1%) | 46.1% |

- **The 28 extra finds:** 14 levels, 11 heights or elevations of structure and 3 ceilings. 8 of the 28 are in one project.
- **Room ceilings:** 23 of 79 found (0.2.3.6: 20). 20 of the 23 are in one project. None of the 13 bulkhead heights was found.
- **Walls:** 2 of 35 wall heights and 3 of 24 plate heights, the same as 0.2.3.6.
- **Roof slopes** did not change: 17 of 34. Without them, 173 of 428 heights were found (40.4%); 0.2.3.6 found 145 (33.9%).
- **Readings that match nothing in the key:** 222. 95 are levels, floors and storey heights, 79 are roof slopes, 22 are ceiling heights filed as board notes, and 4 are acoustic ceilings. These were not checked one by one. The other 22 were all checked on the drawings: 5 are right and 17 are wrong.
- **Three of the 17 wrong heights can start ticked.** One is the 9'-7" peak of a vaulted bedroom, taken for a flat ceiling. Two are the 2100 mm lowered strip over kitchen cabinets, which can be taken for the ceiling of the whole living space. 0.2.3.6 does the same. Ten others are elevations in metres that were taken as feet; they start unticked.
- **Why 272 heights were missed.** The largest groups: 65 level marks whose name and number stand apart or have an unknown name; 37 plain dimensions with no words beside them; 35 metre elevations on one project; 25 wall dimensions written like 8'-1" [2.46M] on the same project; 22 ceilings written like "2750 mm GWB", which are read but filed as board notes and not offered; 17 bare numbers in ovals or boxes on ceiling plans.
- Counting everything in the key, with drawn or scanned text and statements with no value: 191 of 971 (19.7%); 0.2.3.6 found 163 (16.8%). Windows text recognition was not used in this test.
- **Without the CanadaBuys projects** (26 projects left): 103 of 246 (41.9%); 0.2.3.6 found 85 (34.6%).
- The review found two statements in the key that are not really heights, and one of the 28 extra finds is a match by luck. The score was left as it was.

**Rooms (91).**

| | Find room 0.2.3.6 | Find room 0.2.3.7 | Scan building 0.2.3.6 | Scan building 0.2.3.7 |
|---|---|---|---|---|
| Rooms with a result | 88 | 89 | 72 | 72 |
| Median area error | 6.6% | 4.7% | 8.7% | 8.7% |
| Within 5% | 40 | 47 | 27 | 27 |
| Within 10% | 51 | 58 | 38 | 38 |
| More than 25% off | 25 | 21 | 25 | 25 |
| More than 25% off, no warning | 6 | 2 | 2 | 1 |
| 10 to 25% off, no warning | 8 | 5 | 5 | 3 |
| Warned | 45 | 42 | 42 | 43 |
| Warned although within 10% | 22 | 18 | 15 | 13 |

Without the CanadaBuys projects, 62 rooms: Find room 29 within 5% (0.2.3.6: 25) and 2 more than 25% off with no warning (6). Scan building 20 within 5% (20) and none more than 25% off with no warning (1).

**The silent errors in Find room.** Each was looked at on the drawing afterwards.

| Room | Area error | What happened |
|---|---|---|
| Walk-in closet, d1-3001 | -41% | Took a dimension line for a wall on a scanned plan. Same in 0.2.3.6 |
| W/C 115, d4-111 | -38% | Took coloured pipe lines marked on the plan for walls. **0.2.3.6 had it right**, with a needless warning |
| Primary bath, d1-1014 | -19% | Left out the shower. 0.2.3.6 was 33% off |
| Bedroom 2, d1-1013 | +16% | Counted a closet that has its own walls. Same in 0.2.3.6 |
| Bedroom 2, d1-1014 | -13% | Left out the open strip in front of the door. Same in 0.2.3.6 |
| Safe Room 106, d4-191 | -12% | Stopped at built-in storage. Same in 0.2.3.6 |
| Laundry, d1-934 | -12% | Took a dimension line for a wall. **0.2.3.6 had it right**, with a needless warning |

- Three more rooms had the right area but 11 to 12% too little wall, with no warning. 0.2.3.6 did the same.
- Two more rooms got worse, both with a warning: Bedroom 3 on d1-1014 now stops at the edge of the bed (about 25% too small; 0.2.3.6 had it right, also with a warning), and WC 15 on d3-006 is 45% too small (36% in 0.2.3.6, with no warning).
- **Scan building** joined a 42 sq ft bathroom with the kitchen, dining and living room (434 sq ft) and did not mark it. 0.2.3.6 did the same. The new button that selects all rooms without a mark would tick it. One area lost its mark: Bedroom 2 on d1-1013, 16% too large because it includes a closet.
- The reference areas looked right in all 33 rooms that came out more than 10% off or without a result.

**Compared with development.** On the drawings used while making the changes, 0.2.3.7 finds 1,657 of 2,665 heights (62%; between 55% and 75% per set), and none of the 225 rooms is more than 25% off without a warning. New drawings gave 41% and 2 of 91. The new ceiling rules in particular helped much less: 3 more ceiling heights here, against 38 more heights of ceilings and bulkheads on the last set used in development (21 bulkheads, 12 acoustic ceilings and 5 other ceilings). Expect the lower figures on your own jobs.

Files: Held-Out-Heights-0237.csv, Held-Out-Rooms-0237.csv, and Blueprint-Test-Manifest.json for the source of each drawing.

## Part 4: 0.2.3.6 on drawings it had never seen

**Summary.**
- Heights printed as text with a value: 111 of 383 found (29.0%). 0.2.3.5 found 79 (20.6%) on the same pages. 14 of the 32 extra finds are roof slopes.
- No printed wall or plate height was found.
- Find room: 37 of 91 rooms within 5% of the area (0.2.3.5: 33). More than 25% off with no warning: 7 (0.2.3.5: 6). This did not improve.
- Scan building: the same outlines as 0.2.3.5, 23 of 91 within 5%. More than 25% off with no warning: 1 (0.2.3.5: 22).
- The accuracy targets for walls (80%), ceilings (85%) and area (5%) are still missed.
- All references are Level C: prepared by AI and checked by a second AI pass. No estimator has verified them.

**How it was run.**
- 39 projects (89 PDF files, 1,089 pages), new to this work: 26 from Canada and 13 from the US. 15 are from Winnipeg and none from Alberta. Some older test files are recorded only by file name, so a repeated project cannot be fully ruled out.
- For each project, the 8 pages with the lowest SHA-256 of the page label were chosen, the same rule as for 0.2.3.5: 304 pages.
- AI readers listed 1,085 height statements without seeing the app or its results. A second AI pass made 22 corrections, which brought the key to 1,094. 383 of the wall, ceiling and level statements are text in the PDF with a value and make up the main score.
- 91 rooms on 27 plans were measured twice, independently. All 91 agreed within 5%.
- The keys and the code were locked, then both versions were run once. The scan review window was reworded and recoloured afterwards, which does not affect the results. One safety fix was also made to the height code after scoring, from a review of the code and not from these drawings: a ceiling tag with only a type code (C1) is no longer applied by itself. The test pages were read again to confirm that every reading and score stayed the same.

**Heights printed as text with a value.** "Matched" is the share of the app's readings that agree with the key. A reading that does not match is not always wrong: most are levels and floor-to-floor heights that the key lists once or under another name.

| Surface | In the key | Found by 0.2.3.5 | Found by 0.2.3.6 | Matched, 0.2.3.6 |
|---|---|---|---|---|
| Ceilings, bulkheads and slopes | 159 | 31 (19.5%) | 63 (39.6%) | 87.5% |
| Walls, plates and structure | 101 | 5 (5.0%) | 5 (5.0%) | 100% |
| Levels | 123 | 43 (35.0%) | 43 (35.0%) | 50.0% |
| All | 383 | 79 (20.6%) | 111 (29.0%) | 68.1% |

- **Without roof slopes,** ceilings and bulkheads are 49 of 127. 33 of the 49 are on one medical office ceiling plan.
- **The 32 extra finds:** 14 roof slopes, 1 ceiling elevation, 15 room ceilings and 2 bulkheads. 8 of the 15 ceilings are the same existing plaster height on one library job. All 32 values are right.
- **Walls:** the five finds are deck elevations. The 16 wall statements and 7 plate statements were all missed.
- **Wrong heights:** one ceiling height on the keyed pages is wrong. It is the sample tag in a legend (ACT 8'-0"); 0.2.3.5 made the same mistake. On a page outside the test sample, a 6'-8" stair headroom line was read as a ceiling. Readings outside the sample were not all checked. No window or door height was read as a wall height.
- Counting everything in the key, with drawn or scanned text and statements with no value: 111 of 930 (11.9%); 0.2.3.5 found 79 (8.5%).
- A later review of the drawings suggests the 111 is about one too high, because of how near-equal values were paired. It also found that some storey dimensions read correctly are counted as misses because the key files them under walls. The score was left as it was.

**Rooms (91).**

| | Find room 0.2.3.5 | Find room 0.2.3.6 | Scan building 0.2.3.5 | Scan building 0.2.3.6 |
|---|---|---|---|---|
| Rooms with a result | 78 | 79 | 55 | 55 |
| Median area error | 7.3% | 5.7% | 10.4% | 10.4% |
| Within 5% | 33 | 37 | 23 | 23 |
| Within 10% | 45 | 47 | 26 | 26 |
| More than 25% off | 26 | 24 | 22 | 22 |
| More than 25% off, no warning | 6 | 7 | 22 | 1 |
| 10 to 25% off, no warning | 3 | 6 | 7 | 3 |
| Warned | 44 | 34 | none | 35 |
| Warned although within 10% | 20 | 15 | none | 10 |

**The seven silent errors in Find room.** Each was looked at on the drawing afterwards. The reference was right every time.

| Room | Area error | What happened |
|---|---|---|
| Washroom, c2-037 | -84% | Outlined the inside of the bathtub |
| Universal washroom, c4-126 | -99% | Outlined one floor tile |
| Lower bath, c1-018 | -27% | Stopped at the front of the tub |
| New bath with shower, c1-016 | -34% | Left out the shower. 0.2.3.5 warned |
| Existing bedroom 2, c1-016 | +82% | Missed walls drawn in pale grey. 0.2.3.5 was 370% too large but warned |
| Bedroom 1, c2-057 | +26% | Took in a wide closet and part of the next bedroom |
| Computer room, c4-144 | +29% | Refused at the test point; a retry click landed in the next room |

**Compared with development.** On the drawings used while making the changes, 44% to 74% of heights were found, and Find room had 2 silent errors in 134 rooms. New drawings gave 29% and 7 in 91. Expect the lower figures on your own jobs.

Files: Held-Out-Heights-0236.csv, Held-Out-Rooms-0236.csv, and Blueprint-Test-Manifest.json for the source of each drawing.

## Part 5: 0.2.3.5 on drawings it had never seen

**Summary.**
- Heights printed as text with a value: 57 of 286 found (19.9%). 0.2.3.4 found 36 (12.6%) on the same pages.
- Find room: 36 of 80 rooms within 5% of the area (0.2.3.4: 20). Rooms more than 25% off with no warning: 3 (0.2.3.4: 33).
- Scan building: 19 of 80 within 5%, the same as 0.2.3.4. It did not improve, and it gives no warnings.
- The accuracy targets for walls (80%), ceilings (85%) and area (5%) are still missed.
- All references are Level C: prepared by AI and checked by a second AI pass. No estimator has verified them.

**How it was run.**
- 40 projects (56 PDF files, 1,002 pages), new to this work: 31 from Canada (none from Alberta) and 9 from the US. Some older test files are recorded only by file name, so a repeated project cannot be fully ruled out.
- For each project, the 8 pages with the lowest SHA-256 of the page label were chosen: 276 pages. Earlier tests took 10 pages per file. The rule was changed because some of these projects are split into many one-page files, and it was fixed before the app read any of the drawings.
- AI readers listed 856 height statements without seeing the app or its results. A second AI pass made 18 corrections. 286 of the wall, ceiling and level statements are text in the PDF with a value and make up the main score.
- 81 rooms on 24 plans were measured twice, independently. The 80 that agreed within 5% are used.
- The keys and the code were locked, then both versions were run once. Nothing in the reading or room code was changed afterwards.
- One slip: an AI reviewer of the new code opened the room reference list by mistake before the code was locked and saw one complete room record, from b3-046. Without that drawing, Find room is within 5% on 34 of 76 rooms.

**Heights printed as text with a value.** "Matched" is the share of the app's readings that agree with the key.

| Surface | In the key | Found by 0.2.3.4 | Found by 0.2.3.5 | Matched, 0.2.3.5 |
|---|---|---|---|---|
| Ceilings | 106 | 2 (1.9%) | 11 (10.4%) | 36.7% |
| Walls and plates | 81 | 3 (3.7%) | 4 (4.9%) | 44.4% |
| Levels | 99 | 31 (31.3%) | 42 (42.4%) | 32.1% |
| All | 286 | 36 (12.6%) | 57 (19.9%) | 33.5% |

- Counting everything in the key, with drawn or scanned text and statements with no value: 57 of 707 (8.1%); 0.2.3.4 found 36 (5.1%).
- 12 of the 21 new finds are on one apartment section. Eight of the nine new ceiling finds are there, and they are ceiling elevations, shown as evidence, not room heights.
- 107 of the 113 readings that did not match have a value that is in the key for the same page. Of the other six, two are window heights read as main floor plate heights, which is a real error. The other four are two levels and two storey heights that were not looked into.

**Rooms (80).**

| | Find room 0.2.3.4 | Find room 0.2.3.5 | Scan building 0.2.3.4 | Scan building 0.2.3.5 |
|---|---|---|---|---|
| Rooms with a result | 76 | 75 | 49 | 46 |
| Median area error | 17.8% | 5.6% | 12.3% | 8.8% |
| Within 5% | 20 | 36 | 19 | 19 |
| Within 10% | 30 | 44 | 23 | 23 |
| More than 25% off | 33 | 19 | 19 | 16 |
| More than 25% off, no warning | 33 | 3 | 19 | 16 |

- Find room warned about 36 of its 75 outlines. 14 of the 36 were within 10%.
- When a click is refused, the test tries again up to a few feet away, as a person would. One of the three bad outlines without a warning is such a second click, which landed in a shaft beside the room.
- Rooms were chosen by the AI readers as rooms a drywall contractor would take off. 25 are in single-family homes, 11 in vaulted homes and 9 in townhouses.

**Compared with development.** On the drawings used while making the changes, heights found rose to between 44% and 71%. New drawings gave 19.9%. Expect the lower figure on your own jobs.

Files: Held-Out-Heights-0235.csv, Held-Out-Rooms-0235.csv, and Blueprint-Test-Manifest.json for the source of each drawing.

## Part 6: 0.2.3.3 report (20 December 2026)

This report shows how well 0.2.3.3 reads real drawings it has never seen, compared with 0.2.3.2 on the same pages. It also lists what was not measured.

Every number comes from a run that can be repeated. The files behind it:
- Height-Recognition-Results.csv and Recognition-Comparison-0232-vs-0233.csv: the height counts.
- Dimension-Recognition-Results.csv: every dimension-line reading.
- Cross-Sheet-Validation-Results.csv, OCR-Validation-Results.csv and Complete-Takeoff-Validation.csv: references, OCR and room takeoffs.
- Geometry-Validation-Results.csv: geometry and 3D checks.
- Blueprint-Test-Manifest.json: every drawing set with its public source, SHA-256 and test group.

**Summary.**
- On 32 held-back projects (40 drawing sets, 337 keyed pages):
  - 0.2.3.3 found 29.2% of the heights printed as text with a value; 0.2.3.2 found 20.8% on the same pages.
  - 62.0% of what 0.2.3.3 reports matched the answer key (0.2.3.2: 62.4%).
- Ceiling heights: 12.6% found (0.2.3.2: 2.8%). Wall heights: 8.6% found (0.2.3.2: 1.6%).
- Scanned pages read with OCR: 11.1% of heights found, all by the new correction suggestions.
- On 54 real rooms, Scan building found 33. Its median area error was 2.8%; 20 rooms were within 5%.
- Geometry and regression targets were met. Every recognition, OCR, area and material target was missed.
- **All references are Level C:** prepared and checked by AI. No contractor-verified (A) or professionally verified (B) references exist. No synthetic (D) items are in these scores. Treat every figure as approximate.

## What was tested

- **New collection:** 75 public projects (88 PDF files, 3,611 pages), downloaded from Canadian municipal and tender postings.
  - Origins (projects): BC 61, AB 6, SK/MB 4, other Canada 4. No US sets.
  - The drawings remain their designers' copyright. They were used for local testing only and are not in the repository or the release. The manifest gives each source URL and SHA-256, so the exact file can be fetched and checked.
  - One file was dropped as an exact duplicate of another (same URL and SHA-256).
- **Split:** fixed at 03:29 UTC on 20 December 2026, before any recognizer run on these files.
  - Within each building type, projects are ordered by the SHA-256 of the project name, and the first 35% (rounded up) go to validation. All files of a project stay on the same side.
  - Result: 32 validation projects (43%), 40 files, 1,334 pages. The milestone asked for at least 30%.
- **Building types (validation / development projects):**
  - single-family 4/5, vaulted custom home 3/3, basement development 2/3, townhouse 3/5, apartment 4/6;
  - commercial office 3/4, retail/restaurant 2/3, school/institutional 3/3, hotel 2/3, industrial 3/4, mixed-use 3/4.
  - Two types are one project short of the target: vaulted (6 of 7) and basement (5 of 6).
- **Regression benchmark:** the 20 held-back projects of the 0.2.3.2 collection (377 pages, 1,746 key statements).
- **Recognizer freeze:** the recognizer's 55 source files were hashed at 04:03 UTC, before the validation runs at 04:08 UTC. The hashes still match after all scoring (refs/frozen-0233.sha in the work area). Nothing was tuned on the validation pages after the freeze.

## How the answer key was made, and its limits

- Up to 10 pages per validation file were chosen before scoring (all pages of files with 4 pages or fewer): 337 pages in all.
- Four AI readers worked blind. They had the page images and embedded text but never saw the app's output. They recorded every printed height, level, slope and section dimension, and noted whether each is in the embedded text or only in the picture.
- A separate AI checker went over each reader's pages and issued 38 corrections. All were applied and logged:
  - 36 by the merge tool;
  - 2 by hand where the tool could not match them;
  - 3 more were redone by hand because the tool had applied them to the wrong item;
  - 1 duplicate was removed by hand.
- Result: 1,365 statements, of which 1,212 are ceiling, wall or level heights that count in the scores.
- **This is a Level C reference.** It has not been checked by an estimator or a design professional. Some statements will be wrong, and some heights on the pages will be missing from it.
- Hotel pages (20 keyed) carry no heights in the key. Basement pages (20 keyed) carry one. Mixed-use heights were all in pictures, not text. Those types say little about text recognition.

## How results are counted

- A key statement is **found** when the app reports a height note on the same page with the same value (within 0.05 ft) and a compatible surface.
- **Precision** is the share of the app's readings on keyed pages that match a key statement. Readings that the key lists as not a height (for example a window size) count against precision.
- The main figure is "in embedded text and with a value". Heights that exist only in the picture need OCR and are counted separately.
- Scoring rules and pages are the same as in 0.2.3.2. No drawing was removed and no rule was changed after the results were seen.

## Results: 32 held-back projects (heights in embedded text, with a value)

| Surface | Key | 0.2.3.2 found | 0.2.3.3 found | 0.2.3.3 recall | 0.2.3.3 precision | F1 |
|---|---|---|---|---|---|---|
| Ceiling | 215 | 6 | 27 | 12.6% | 96.4% | 22.2 |
| Wall | 128 | 2 | 11 | 8.6% | 47.8% | 14.6 |
| Level | 469 | 161 | 199 | 42.4% | 60.1% | 49.8 |
| **Overall** | **812** | **169 (20.8%)** | **237 (29.2%)** | **29.2%** | **62.0%** | **39.7** |

- Counting every key statement, including heights only in pictures: 0.2.3.2 found 13.9% and 0.2.3.3 found 19.6%.
- **Lost:** 0.2.3.3 lost none of the statements 0.2.3.2 found.
- **Ceilings:** 21 of the 27 ceiling finds are on one vaulted home (a1-015).
  - The most common miss is tags written with a tolerance, such as "CH: 12'-0"+/-". These are not read. One set (a1-003) prints 31 ceiling heights this way.
- **Walls:** most wall heights are printed as plain section dimensions with no words at either end, so they are not read.

**By building type** (0.2.3.2 → 0.2.3.3 recall):
- apartment 13.0% → 32.2%; school 35.6% → 45.2%; vaulted 7.6% → 17.9%; townhouse 0% → 13.9%;
- single-family 35.6% → 35.6%; industrial 20.3% → 20.3%; office 12.5% → 12.5%; retail 0% → 0%.

**Dimension lines (new in 0.2.3.3):**
- 169 readings on the validation files (0.2.3.2: none). 111 of them are on keyed pages:
  - 79 match a key statement: 49 levels, 21 ceilings, 9 walls;
  - 32 do not (71.2% precision).
- The end words are matched by position, and on busy sections the wrong words can be picked. One example on a1-004: 6'-10 1/2" was paired between floor 60.05' and plate 75.89'.

**False-positive filter (§9):** the same run with the filter switched off gave exactly the same readings, on both the validation and the regression sets. The filter removed nothing, so precision is the same before and after filtering. Readings are still labelled Applicable (63), Contextual (750) or Duplicate (24) in the review list.

## Regression benchmark (20 projects of 0.2.3.2)

- 0.2.3.3 keeps all 171 statements 0.2.3.2 found and adds 19, all from dimension lines.
- Overall found: 9.8% → 10.9% of all key statements. Precision 29.0% → 31.0%.
- Ceiling 59 → 60; wall 4 → 4; level 108 → 126.
- Regression target (100% retained): met.

## Cross-sheet references

These figures come from the validation pages, compared against the sheet numbers and references in the key:
- **Sheet numbers read:** 112 of the 275 keyed pages that print one (40.7%).
- **References found:** 106 of the 181 references printed on keyed pages (58.6%).
- **References that lead somewhere:** of 325 references the app found, 145 (44.6%) point to a sheet that exists in the same set. The rest point to sheets that are not in the posted file, or to sheet numbers the app could not read.

## OCR (32 scanned pages, 72 scorable heights)

| Engine | Found | Recall | Not in key | Precision | Bundled |
|---|---|---|---|---|---|
| Windows OCR, raw text | 0 | 0% | – | – | part of Windows |
| Windows OCR + correction suggestions | 8 | 11.1% | 7 | 53.3% | part of Windows |
| Tesseract 5.3.4 | 2 | 2.8% | 8 | 20.0% | no |
| RapidOCR (PaddleOCR models, ONNX Runtime) | 5 | 6.9% | 2 | 71.4% | no |

- All 8 Windows finds come from "missing foot mark" suggestions on level tags (EL 100-0" → EL 100'-0").
- Suggestions keep the raw text and are never applied by themselves: the user confirms each one. A check proves this, and it was itself shown to fail when the rule was broken.
- OpenCV is not an OCR engine. Pre-processing with it was not tested.
- No other engine was bundled. Windows OCR remains the app's engine.
- Target 75% recall: not met.

## Room takeoffs on real drawings (§17)

- **The test:** 54 rooms on 20 floor plans from the new collection.
  - 30 residential rooms (townhouse, single-family, vaulted, basement) and 24 multifamily or commercial rooms (apartment, retail, hotel, office, school).
  - Each room was measured twice, independently, by AI from the printed dimensions. The reference is the mean of the two.
  - The two measurements agree within 5% (area and perimeter) for 51 rooms. The other 3 are kept in the scores.
- **No professionally verified takeoffs were available**, so none of the 5 asked for are included. These are Level C references.

| Rooms | Scan building (before correction) | After correction (Scan, else Find room) |
|---|---|---|
| All 54 | 33 found; median area error 2.8%; 20 within 5% | 45 with a result; median 8.8%; 20 within 5% |
| 51 where the two references agree | 31 found; median 2.8%; 19 within 5% | 42; median 8.3%; 19 within 5% |

- "After correction" is what a user gets by clicking Find room inside a room that Scan building missed. Find room was 52% off at the median and never within 5%: it stops at furniture, hatching and other ink inside the room.
- Where Scan building merges spaces, the error is large. One 149 sq ft room came out at 1,353 sq ft. Summed over the rooms it found, scanned area is 154% above the reference.
- **Board material:** only 5 rooms have a printed ceiling height, so material can be compared on only 4 rooms. None was within 5% (errors 11.3%, −7.0%, 346.6%, 257.6%). The two large errors are merged spaces.
- Targets (area error ≤ 5%, material error ≤ 5%): not met.

## Geometry and 3D

- 20 geometry rows (Geometry-Validation-Results.csv) all agree with hand calculations within 0.1%:
  - rectangles, L, T and U rooms;
  - sloped and vaulted ceilings;
  - walls with doors and windows;
  - a curved wall.
- The 3D model of the worked example draws 451 sq ft, the same as the estimate.
- Target (geometry ≤ 0.1%): met on the test shapes. These are constructed shapes, not rooms traced off real drawings.

## Target summary

| Target | Result |
|---|---|
| Wall height recall ≥ 80% | 8.6%. Not met |
| Ceiling height recall ≥ 85% | 12.6%. Not met |
| OCR height recall ≥ 75% | 11.1%. Not met |
| F1 ≥ 85% | 39.7. Not met |
| Area error ≤ 5% | median 2.8% where found, but only 20 of 54 rooms within 5%. Not met |
| Material error ≤ 5% | 0 of 4 rooms. Not met |
| Geometry ≤ 0.1% | 20 of 20 test shapes. Met |
| Regression 100% | 1,227 of 1,227 checks; 0 benchmark statements lost. Met |

## What this means for you

Auto heights finds more than 0.2.3.2 did, mostly level markers and dimension lines. It still leaves most ceiling and wall heights Missing on new drawing sets.

Scan building measures rooms well when it finds them on its own. Check every room it finds against the plan: merged rooms are the big errors. Do not rely on Find room for an accurate area.

Check every proposed height and every room against the drawing before quoting. Use the readiness check before any customer export.
