# Drywall Estimator Pro 0.2.3.6 / Progress report

23 December 2026. Branch drywall-estimator-pro of derekwtgm/pie, built from 0.2.3.5 (commit bea532c).

## In short

- **Scan building is safer.** It now marks doubtful rooms and asks for a tick on each. On new drawings, badly wrong rooms with no warning fell from 22 to 1. Its outlines are no more accurate than before.
- **Find room barely changed.** 37 of 91 new rooms were within 5% (0.2.3.5: 33). 7 were badly wrong with no warning (0.2.3.5: 6). Bathrooms are the weak spot.
- **More ceiling heights, still no wall heights.** Heights found on new drawings rose from 20.6% to 29.0%, but almost half of the gain is roof slopes. Enter wall heights by hand.
- **The window-height mistake found in 0.2.3.5 is fixed** on the drawing that showed it, and none appeared on the test pages of the new drawings.
- **The worked example still gives 451 sq ft, 16 sheets and $383.35.** The project database has not changed since 0.2.3.3.

## Test on new drawings

39 projects were held back until the code was locked, then scored once. References are Level C (prepared and checked by AI, not by an estimator).

| | 0.2.3.5 | 0.2.3.6 |
|---|---|---|
| Heights found, of 383 printed as text | 79 (20.6%) | 111 (29.0%) |
| The same without roof slopes, of 351 | 79 (22.5%) | 97 (27.6%) |
| Readings that match the key (most of the rest are levels and floor-to-floor heights listed differently in the key, not wrong heights) | 63.2% | 68.1% |
| Find room within 5%, of 91 rooms | 33 | 37 |
| Find room more than 25% off, no warning | 6 | 7 |
| Find room warnings on good outlines | 20 | 15 |
| Scan building within 5%, of 91 rooms | 23 | 23 |
| Scan building more than 25% off, no warning | 22 | 1 |

## Tests

- 1,567 checks (0.2.3.5: 1,387).
- The Windows build installs the app, runs its automatic test and uninstalls it. The test now opens the Scan building review, tries to save a doubtful room without its tick and confirms it is refused.
- An independent review of each change found and fixed faults before the code was locked. The most serious: a corner tub or shower could be left out of a bathroom without a warning, and the mounting height of a light or sign could be read as a ceiling height. A last check, after the test was scored, found that a tag with only a type code (C1) was taken as drywall. That is fixed, and the test results did not change.
- Nobody has worked through these changes by hand on Windows, and nothing was measured on your own PC.

## About the attached result files

- **New:** Held-Out-Heights-0236.csv, Held-Out-Rooms-0236.csv, and Part 1 of Blueprint-Validation-Report.pdf.
- **From earlier versions:** files ending in 0235 and 0234 describe those versions. The Height, OCR, Cross-Sheet, Dimension, Takeoff, Geometry, Performance and Comparison files describe 0.2.3.3.

## Next

1. Fix silent errors in Find room, starting with bathrooms and the two warnings that were lost.
2. Read printed wall heights from sections and wall notes.
3. Read more styles of ceiling tag, and skip legend samples and stair headroom.
4. Test on another fresh set, if possible with rooms measured by a contractor.
