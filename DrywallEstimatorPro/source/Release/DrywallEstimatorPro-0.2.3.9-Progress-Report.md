# Drywall Estimator Pro 0.2.3.9 / Progress report

25 December 2026. Branch drywall-estimator-pro of derekwtgm/pie, built from 0.2.3.8 (commit 67954c5).

## In short

- **More ceiling heights reach a room, but most of the new ones are for tile ceilings.** On new drawings 29 of 165 rooms with a printed ceiling height got it (0.2.3.8: 16). 3 got a wrong one, and 2 got one although none is printed for them. Of these 18 new heights only 4 are for drywall ceilings and 11 for acoustic tile. They all start unticked: look at the ceiling plan before you tick one.
- **Room outlines are no better than before.** Find room was within 10% of the area on 62 of 87 rooms in both versions, Scan building on 52 (51). 8 of 33 bathrooms were cut off, 2 of them with no warning, as before.
- **You can click a printed height.** Pick height takes the number you click on a section, an elevation or a ceiling plan, or the difference of two level marks, for the walls and ceilings you tick. In the test 61 of 71 clicks on a ceiling height gave the right one, and no misread number was filled in. The app does not know what a number measures: 16 of the 103 values it filled in were elevations or storey heights. So it shows the place enlarged.
- **Frames around the floor plans.** Before a scan you can drag a frame around each plan, so title blocks, notes and drawings beside it stay out. On 8 test plans that took away 115 of 263 outlines, and none of them was a room of the framed plan.
- **Reviewed pages are safe.** You can go back to a page, and Esc, Cancel and the X ask before reviewed pages are lost. In 0.2.3.8 they were gone without a question.
- **More outlines are marked as doubtful,** above all bathrooms cut off at the tub or shower. Many of the marks are not needed: in the test 24 of 40 new ones stood on a right outline.
- **The worked example still gives 451 sq ft, 16 sheets and $383.35.** The project database has not changed since 0.2.3.3, and saved jobs keep their area, sheets and price.

## Test on new drawings

35 projects were held back until the code was locked, then scored once. References are Level C (prepared and checked by AI, not by an estimator).

| | 0.2.3.8 | 0.2.3.9 |
|---|---|---|
| Ceiling height reaches its room, of 165 rooms with one printed | 16 | 29 |
| Wrong ceiling height offered, of the same 165 | 0 | 3 |
| Height offered although none is printed, of 75 rooms | 0 | 2 |
| Ceiling heights that start ticked, all as printed | 16 | 16 |
| Clicks on ceiling heights that filled in the right one, of 71 | new | 61 |
| Clicks on bulkheads, of 11 | new | 8 |
| Clicks on wall heights, of 8 | new | 6 |
| Find room within 5%, of 87 rooms | 48 | 48 |
| Find room within 10% | 62 | 62 |
| Find room more than 25% off, no warning | 3 | 3 |
| Scan building gives an outline, of 87 rooms | 61 | 63 |
| Scan building within 5% | 43 | 43 |
| Scan building within 10% | 51 | 52 |
| Scan building more than 25% off, not marked | 1 | 1 |
| Heights found, of 379 printed as text | 155 (40.9%) | 160 (42.2%) |
| Wall heights found, of 8 | 0 | 0 |
| Readings that match the key | 84.7% | 82.9% |

After the test two small things were changed: Pick height reads one more form of fractions, and a row says when its height comes from a note about gypsum board ceilings. No figure in this table changes.

## Tests

- 3,097 checks (0.2.3.8: 2,747).
- The Windows build installs the app, runs its automatic test and uninstalls it. The test now also works through Pick height, the frames, going back to a page, every question before a scan ends, a height from a finish schedule, and stopping Auto heights with Esc and with the X.
- At every Windows build the frames, the scan review and Pick height are used with a real mouse pointer and real keys, in 167 steps (0.2.3.8: 158, the scan review only). The same steps are done in a copy where clicks get lost, and they must notice it.
- To see whether these tests can fail, the app was broken on purpose in 40 ways on Windows. 39 were noticed. The other one had taken out a line that turned out to have no effect. That line is gone now.
- An independent review of each change, and three more of the joined version, found and fixed faults before the code was locked.
- Nobody has worked through these changes by hand on Windows, and nothing was measured on your own PC.

## About the attached result files

- **New:** the four files ending in 0239, and Part 1 of Blueprint-Validation-Report.pdf.
- **From earlier versions:** files ending in 0238, 0237, 0236, 0235 and 0234 describe those versions. The Height, OCR, Cross-Sheet, Dimension, Takeoff, Geometry, Performance and Comparison files describe 0.2.3.3.

## Next

1. Heights from other sheets: a note about gypsum board ceilings must not go to a room with a tile grid or a tile tag.
2. Bring more printed ceiling heights to the rooms: notes for a whole storey or plan (26 of the 132 rooms that got nothing), and ceiling plans the app leaves out because of the title of a legend (12).
3. Pick height: a clear warning when the number is probably an elevation or a storey height.
4. Bathrooms: look for a tub or shower beside the outline before saying nothing. Do the same for stairs.
5. Notice when a page shows the same floor more than once, and ask for a frame.
