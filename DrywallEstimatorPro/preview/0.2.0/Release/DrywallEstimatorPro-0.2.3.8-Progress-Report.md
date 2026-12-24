# Drywall Estimator Pro 0.2.3.8 / Progress report

24 December 2026. Branch drywall-estimator-pro of derekwtgm/pie, built from 0.2.3.7 (commit dec734d).

## In short

- **Scan building is clearly better.** On new drawings 43 of 100 rooms were within 5% of the area (0.2.3.7: 23). It uses the outline of Find room where that one has nothing to warn about, and it adds rooms it used to miss. You tick each added room yourself.
- **Find room makes fewer silent mistakes.** 3 of 100 rooms were more than 25% off with no warning (0.2.3.7: 8). The number of good outlines is about the same: 52 within 5% (51).
- **No gain in heights on new drawings.** 268 of 677 printed heights were found, exactly the same ones as before, and 178 of them are floor and roof levels. The new forms gave 87 more on the drawings used in development, but they are hardly ever printed on the new ones. None of 36 printed wall heights was found. Enter wall heights by hand; Floor heights makes that quicker.
- **More doubtful heights start unticked:** ceilings of 7'-0" or less, a height beside a slope, and a height with no finish where the same page names acoustic tile, or other pages do in three places or more. A ticked ceiling can still be tile. A height whose note says it is the high or low point of a ceiling is no longer offered. On 30 new plans this did not catch the wrong ones: 5 heights started ticked (0.2.3.7: 9), 3 right (6) and 2 wrong, the same 2 as before. The 3 right ones that are gone belong to rooms Find room gives no outline for any more.
- **The select button still takes wrong outlines.** On 12 plans it took 40: 29 were right, 4 were wrong and 7 were no room at all. Look at every one.
- **Fixed: a doubtful room could get lost.** In the scan review it needs two ticks, its red line and the box beside its area. With the red line alone the room was left out of the takeoff without a word (since 0.2.3.6). Now a message says so before you go on.
- **Fixed: Enter could end a page of the review.** After a typed wall height it was the same as Continue, and every room not ticked yet was left out. Now Enter after a typed value does nothing there.
- **Fixed: lost clicks and changed boards in the room list.** The first click on a tick or on Gaps did nothing when the row was cut off at the edge of the list. And with the pointer over a list of boards that was just used, the mouse wheel changed the board without a word. Both were measured in 0.2.3.7. Now the click counts and the wheel scrolls.
- **Scanning a page takes about one and a half times as long** and needs about twice the memory.
- **The worked example still gives 451 sq ft, 16 sheets and $383.35.** The project database has not changed since 0.2.3.3, and saved jobs keep their area, sheets and price.

## Test on new drawings

39 projects were held back until the code was locked, then scored once. The 100 rooms come from 30 of them. References are Level C (prepared and checked by AI, not by an estimator).

| | 0.2.3.7 | 0.2.3.8 |
|---|---|---|
| Scan building within 5%, of 100 rooms | 23 | 43 |
| Scan building gives an outline, of 100 rooms | 60 | 74 |
| Scan building more than 25% off | 25 | 18 |
| Of these, not marked as doubtful | 0 | 1 |
| Find room within 5%, of 100 rooms | 51 | 52 |
| Find room more than 25% off, no warning | 8 | 3 |
| Find room warnings on outlines within 10% | 20 | 17 |
| Heights found, of 677 printed as text | 268 (39.6%) | 268 (39.6%) |
| Room ceiling heights found, of 98 | 43 | 43 |
| Wall heights found, of 36 | 0 | 0 |
| Readings that match the key | 65.2% | 66.2% |
| Heights that start ticked on 30 plans | 9 | 5 |
| Of these, right | 6 | 3 |
| Of these, wrong | 2 | 2 |

## Tests

- 2,747 checks (0.2.3.7: 2,441).
- The Windows build installs the app, runs its automatic test and uninstalls it. The test now also runs Scan building from start to finish on the practice drawing: Esc at four points, Cancel in both windows, nothing selected, not saved, saved and undone.
- New: at every Windows build, the scan review is used with a real mouse pointer and real keys, in 158 steps. The same steps are done in a copy where clicks get lost, and they must notice it.
- To see whether these tests can fail, the app was broken on purpose in 18 ways on Windows, for example with Esc doing nothing, "No" taken as "Yes" or a list that moves while you click. All 18 were caught, one of them only after its test was corrected.
- An independent review of each change, and two more of the joined version, found and fixed faults before the code was locked.
- Nobody has worked through these changes by hand on Windows, and nothing was measured on your own PC.

## About the attached result files

- **New:** Held-Out-Heights-0238.csv, Held-Out-Rooms-0238.csv, and Part 1 of Blueprint-Validation-Report.pdf.
- **From earlier versions:** files ending in 0237, 0236, 0235 and 0234 describe those versions. The Height, OCR, Cross-Sheet, Dimension, Takeoff, Geometry, Performance and Comparison files describe 0.2.3.3.

## Next

1. Bring printed ceiling heights to the rooms: read finish schedules and bare heights on ceiling plans, and match them by room number.
2. Let you click a number printed on the drawing to use it as the height. This helps with wall heights, which the app still misses.
3. Warn when a bathroom is cut off at a tub, shower or stall, and follow inside walls that are drawn hatched or dashed.
4. Let you draw a frame around the floor plan before a scan, so title blocks, notes and ceiling plans stay out.
5. Show rooms that Find room has with a warning as doubtful in the scan, instead of leaving them out.
