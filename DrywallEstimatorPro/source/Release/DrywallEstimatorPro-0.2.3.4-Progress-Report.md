# Drywall Estimator Pro 0.2.3.4 / Progress report

22 December 2026. Branch drywall-estimator-pro of derekwtgm/pie, built from 0.2.3.3 (commit c28b812).

## In short

- **Fixed:** metric drawing sets that print door sizes in feet were read as imperial, so LEVEL 2 at 13.81 m showed as 13.81 ft.
- **Added:** ceiling tags with a tolerance (+/-), more note forms, a check on dimension-line end words, and better room outlines.
- **Watch out:** Find room can now return an outline far too large, up to 16 times on one faint plan. Read the area in the review window every time.
- **Not proven on new drawings.** There was no fresh held-back test. The note forms helped the drawings they were written from and changed nothing on 48 other files.
- **The worked example still gives 451 sq ft, 16 sheets and $383.35.** The project database has not changed since 0.2.3.3.

## Reading heights

Share of heights printed as text with a value that the app found. Every answer key is Level C (prepared and checked by AI).

| Drawings | 0.2.3.3 | 0.2.3.4 | Readings matching the key, 0.2.3.4 |
|---|---|---|---|
| 0.2.3.3 validation set, now development (337 pages) | 29.2% | 37.2% | 64.8% |
| 48 other development files (287 pages) | 10.7% | 20.1% | 17.2% (was 9.2%) |

- **First row:** the gain comes from the new note forms, mostly ceiling tags marked +/-. The rules were written from these drawings.
- **Second row:** the gain comes only from the door-size fix, on one metric set. The other 47 files did not change.
- **Older 0.2.3.2 benchmark (20 projects):** unchanged. Nothing lost, nothing gained.
- A +/- height is never rated above Medium, and the reason says to measure on site before ordering.

## Rooms

54 reference rooms, measured twice by AI. The same rooms were used to tune the changes.

| | Scan building 0.2.3.3 | Scan building 0.2.3.4 | Find room 0.2.3.3 | Find room 0.2.3.4 |
|---|---|---|---|---|
| Rooms with a result | 33 | 39 | 21 | 53 |
| Median area error | 2.8% | 3.4% | 52.2% | 7.1% |
| Within 5% | 20 | 24 | 0 | 24 |

- **Better:** thin double-line walls are kept, so a mechanical room that came out at 1,354 sq ft now measures 149 sq ft (149.4 on the reference).
- **Worse in Scan building:** a rear bath (52% short) and a women's washroom (66% short) were right before. Tubs and stalls drawn as double lines are taken for walls. One mechanical room is no longer found.
- **Worse in Find room:** it used to refuse unclear rooms. Seven of its 53 outlines are now about twice the real area or more.

## Tests

- 1,266 checks (0.2.3.3: 1,227), on Linux and on the Windows build. The Windows build also installs the app, runs its automatic smoke test and uninstalls it.
- 12 deliberate faults in the reading rules were all caught.
- Five parts of the new room detection have no check that would notice their removal. They are listed in Known-Limitations.md.
- Nobody has worked through these changes by hand on Windows, and nothing was measured on your own PC.

## About the attached result files

- **New for 0.2.3.4:** Development-Key-Results-0234.csv and Room-Detection-Development-0234.csv.
- **From 0.2.3.3, unchanged:** Blueprint-Validation-Report.pdf and the Height, OCR, Cross-Sheet, Dimension, Takeoff, Geometry, Performance and Comparison files. They describe 0.2.3.3.

## Next

1. Give Find room the drawing scale, so it can refuse impossible rooms.
2. Stop tubs, stalls and counters cutting scanned rooms short.
3. Collect and split a fresh set of drawings, and test on it before claiming any gain.

See Development-Roadmap.md for the full list.
