# Drywall Estimator Pro 0.2.3.5 / Progress report

22 December 2026. Branch drywall-estimator-pro of derekwtgm/pie, built from 0.2.3.4 (commit a3cbae4).

## In short

- **Safer rooms.** Find room now warns when an outline is doubtful and will not save it until you tick a box. On new drawings, rooms badly wrong with no warning fell from 33 to 3 out of 80.
- **More levels read.** Heights found on new drawings rose from 12.6% to 19.9%. Most of the gain is level markers and ceiling elevations, which are evidence only. Most room heights must still be entered by hand.
- **Watch out:** the app can read a window height on an elevation as a wall plate height, and Scan building gives no warnings.
- **The worked example still gives 451 sq ft, 16 sheets and $383.35.** The project database has not changed since 0.2.3.3.

## Test on new drawings

40 projects were held back until the code was locked, then scored once. References are Level C (prepared and checked by AI, not by an estimator).

| | 0.2.3.4 | 0.2.3.5 |
|---|---|---|
| Heights found, of 286 printed as text | 36 (12.6%) | 57 (19.9%) |
| Readings that match the key | 21.3% | 33.5% |
| Find room within 5%, of 80 rooms | 20 | 36 |
| Find room more than 25% off, no warning | 33 | 3 |
| Scan building within 5%, of 80 rooms | 19 | 19 |
| Scan building more than 25% off, no warning | 19 | 16 |

- 12 of the 21 extra heights are on one drawing.
- Find room warns about roughly half its outlines (36 of 75), and 14 of those were fine.
- On the drawings used while making the changes, results were much better (44% to 71% of heights). The new drawings are the fairer guide.

## Tests

- 1,387 checks (0.2.3.4: 1,266).
- The Windows build installs the app, runs its automatic test and uninstalls it. The test now opens the Find room warning, tries to save without the tick and confirms it is refused.
- An independent review of each change found and fixed faults before the code was locked. The most serious: a storey height could be reported as a ceiling height on sheets with two drawings.
- Nobody has worked through these changes by hand on Windows, and nothing was measured on your own PC.

## About the attached result files

- **New:** Held-Out-Heights-0235.csv, Held-Out-Rooms-0235.csv, and Part 1 of Blueprint-Validation-Report.pdf.
- **From earlier versions:** the Height, OCR, Cross-Sheet, Dimension, Takeoff, Geometry, Performance and Comparison files describe 0.2.3.3. The two files ending in 0234 describe 0.2.3.4.

## Next

1. Stop window heights being read as wall heights.
2. Give Scan building the same warnings as Find room.
3. Cut the false warnings in Find room.
4. Read more ceiling and wall heights on new drawings, then test on another fresh set.
