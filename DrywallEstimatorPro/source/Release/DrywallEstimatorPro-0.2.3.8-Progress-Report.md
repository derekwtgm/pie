# Drywall Estimator Pro 0.2.3.7 / Progress report

**Work in progress.** This is a development state of 0.2.3.8. The text below still describes 0.2.3.7 and will be replaced before the release.

23 December 2026. Branch drywall-estimator-pro of derekwtgm/pie, built from 0.2.3.6 (commit 2a5e8f6).

## In short

- **Floor heights is new.** Type the wall and ceiling height of a drawing page once. The app shows what changes, what stays and the price before and after.
- **Find room is better, not perfect.** On new drawings 47 of 91 rooms were within 5% (0.2.3.6: 40), and 2 were badly wrong with no warning (6). Two rooms that were right before are now too small without a warning.
- **More heights are read, but mostly levels and structure.** Heights found on new drawings rose from 35.1% to 41.1%. Only 3 of the 28 extra finds are ceiling heights, and wall heights stay at 2 of 35. Enter wall heights by hand; Floor heights makes that quicker.
- **More of the uncertain heights start unticked.** That covers bare heights on ceiling plans, heights worked out from two elevations, and everything read from a scan. A note such as 9'-0" CLG still counts as drywall and starts ticked. A ticked height can be wrong: look at tile ceilings, vaulted rooms and kitchens.
- **Two old faults are fixed.** A change could be refused with "Surface types do not add up", and Auto heights could stop with an error on a busy computer.
- **The worked example still gives 451 sq ft, 16 sheets and $383.35.** The project database has not changed since 0.2.3.3, and jobs saved with 0.2.0 to 0.2.3.6 keep their area, sheets and price.

## Test on new drawings

39 projects were held back until the code was locked, then scored once. References are Level C (prepared and checked by AI, not by an estimator).

| | 0.2.3.6 | 0.2.3.7 |
|---|---|---|
| Heights found, of 462 printed as text | 162 (35.1%) | 190 (41.1%) |
| Room ceiling heights found, of 79 | 20 | 23 |
| Wall heights found, of 35 | 2 | 2 |
| Readings that match the key (most of the rest are levels, storey heights and roof slopes) | 47.1% | 46.1% |
| Find room within 5%, of 91 rooms | 40 | 47 |
| Find room more than 25% off, no warning | 6 | 2 |
| Find room warnings on good outlines | 22 | 18 |
| Scan building within 5%, of 91 rooms | 27 | 27 |
| Scan building more than 25% off, no warning | 2 | 1 |

## Tests

- 2,441 checks (0.2.3.6: 1,567).
- The Windows build installs the app, runs its automatic test and uninstalls it. The test now also opens Floor heights and applies heights to a page.
- An independent review of each change found and fixed faults before the code was locked.
- Nobody has worked through these changes by hand on Windows, and nothing was measured on your own PC.

## About the attached result files

- **New:** Held-Out-Heights-0237.csv, Held-Out-Rooms-0237.csv, and Part 1 of Blueprint-Validation-Report.pdf.
- **From earlier versions:** files ending in 0236, 0235 and 0234 describe those versions. The Height, OCR, Cross-Sheet, Dimension, Takeoff, Geometry, Performance and Comparison files describe 0.2.3.3.

## Next

1. Offer ceiling heights written like "2750 mm GWB". They are read now, but not offered.
2. Never start a vault peak or the lowest of several ceiling heights in a room ticked.
3. Stop Find room from taking dimension lines and pipe lines drawn over the plan for walls.
4. Read wall heights written like 8'-1" [2.46M], and tops of walls that are now filed as levels.
5. Test on another fresh set, if possible with rooms measured by a contractor.
