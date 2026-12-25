# Drywall Estimator Pro — Development Roadmap after 0.2.3.9

This roadmap lists work that is not finished or could not verify, in the order it matters to a working estimator. Nothing here is promised by a date. Figures are from Blueprint-Validation-Report.pdf. Sections 1 to 6 were written for 0.2.3.3 and 0.2.3.4 unless they say otherwise.

## Done in 0.2.3.9

- Pick height: a height clicked on the drawing, or the difference of two level marks, goes to the walls and ceilings the user ticks.
- Auto heights brings ceiling heights from room finish schedules and ceiling plans to the rooms, by room number, by name and by place. These rows start unticked. Only a note that names the room together with its height can start ticked, as before.
- Before a scan the user can draw a frame around each floor plan.
- The scan review has a way back to earlier pages, and Esc, Cancel and the X ask before reviewed pages are lost.
- More doubtful outlines are marked: bathrooms cut off at the tub or shower, closets joined with a room, rooms far too large for their name, open corners.
- Rooms that Find room has only with a warning are shown as doubtful.
- A fresh set of 35 projects was collected and scored once with the code locked. It is now development data, so the next release needs another.
- After that test eight things were changed. Among them: Pick height puts most fractions together that a PDF stores in pieces, and most numbers that the PDF library tears apart are repaired.

What that test showed, in the order it matters:

1. **New ceiling heights are mostly for tile ceilings.** Of 18 new offers 4 are for drywall and 11 for tile. To do: a note about gypsum board ceilings must not go to a room with a tile grid or a tile tag, and tags such as 8'-0" AFF ACT1 must be read.
2. **Most printed ceiling heights still do not reach their room** (132 of 165). To do: offer a height from a note for a whole storey or plan to the rooms of that plan, never ticked (26 rooms). Do not take a legend for the title of a plan (12). Read 2750 - AFF and CL @ 2400mm (8). Read schedules with a dot under the height, or with a door schedule beside them (9).
3. **Pick height takes elevations, storey heights and plain lengths for the height of a room** (18 of 103 values). To do: a clear warning at a level mark without a name, beside a chain of storeys, and where the printed length fits the width of a room and not its height. Also say it when the words beside the number are acoustic tile, bulkhead, peak, varies or minimum, and when the number stands in the line beside the one that was clicked.
   **No full wall height was in the test.** To do: new drawings with printed wall heights that go up to the ceiling.
4. **Bathrooms are still cut off** (8 of 33, 2 with no warning). To do: look for the sign of a tub or a shower inside and beside the outline before saying nothing, and do the same for stairs.
5. **The same floor more than once on a page.** To do: notice it, and ask for a frame.
6. **Rooms Find room refuses or cuts:** furniture, floor hatch and grey walls (4 of 25), slanted walls (2), tile lines and counters (2), closets with their own walls (2).
7. **Heights printed as text that are missed:** dimension lines with a number and no word (27 of 101), bare heights on ceiling plans (10), raised inches (9), HEIGHT (TYP), TO BE, and fractions that the PDF stores in pieces. Auto heights can also drop such a fraction: on 322 drawings at 4 of 712 numbers printed with a fraction that could be compared.
8. **Lettering drawn as lines** (21 rooms). To do: say that a sheet cannot be read, or use text recognition there.
9. **Plans and schedules in separate PDFs** (9 rooms). To do: look in the other PDFs of the job.
10. **Still open from before:** inside walls drawn hatched or dashed, room names the app does not know (ENTRY, LOBBY, CORRIDOR, GREAT ROOM, LOFT), and Auto heights does not know that an outline was doubtful. The search for words, the door and window tables, and the lists in the window Building takeoff do not repair torn lettering yet.

## 1. Get real accuracy evidence from estimators (highest priority)

- Every 0.2.3.3 accuracy figure is Level C: answer keys and room takeoffs prepared by AI readers and checked by a second, independent AI pass. No Level A (contractor-verified) or Level B (professionally verified) reference exists yet. The brief's "5 professionally verified takeoffs" could not be met: none of the public drawing sets came with a published takeoff.
- What would help most: the contractor measuring 10 rooms on 2 or 3 of the validation drawings with the room list in Complete-Takeoff-Validation.csv, and checking the height key on 2 validation projects. That would turn those rows into Level A and show how far the Level C references can be trusted.
- The 0.2.3.3 validation set has now been scored. Any recognition change made from what it showed must move those projects to development, and the next release needs a fresh validation set collected and split before anyone looks at it.

## 2. Recognition gaps (largest first)

- Wall and plate heights are still rarely found (8.6% on the validation set, all from dimension lines). Most are printed only as dimension strings on wall sections with no end words the reader recognises, or as plate notes on elevations next to other values.
- Ceiling tags written with a tolerance are read since 0.2.3.4. That fix lifted one drawing set and changed nothing on 48 others: each new set brings its own way of writing heights, so single-pattern fixes carry over poorly.
- Ceiling heights on reflected ceiling plans and room tags in apartment, office and hotel sets: many are printed as bare numbers inside a ceiling tag symbol (2700, 9'-0") with the meaning given by a legend or by the symbol itself.
- Dimension lines: the end words are matched by position. On busy sections the wrong label can be paired with a dimension (one validation set paired a 6'-10 1/2" dimension with two levels 15.84 ft apart). 0.2.3.4 checks the labels' own elevations against the dimension where both are printed.
- Repeated level markers and spot elevations still lengthen the evidence list. The section 9 filter removed none of the readings on the validation set, so its rules need real examples of unrelated readings to be useful.
- Cross-sheet references: sheet numbers were read on 40.7% of the keyed validation pages and 58.6% of printed references were found, and references are shown as evidence only. Carrying a height from a section to the plan rooms it cuts through is the largest remaining recognition project.

## 3. Scanned drawings and OCR

- With the new correction suggestions, Windows OCR found 8 of 72 heights with a value on 32 real scanned and outlined-text pages (11%), up from none. All 8 were level markers. RapidOCR (PaddleOCR models through ONNX Runtime) read more cleanly in the benchmark (5 found without suggestions, 71% precision) but is not bundled: bundling it means shipping ONNX Runtime and 13 MB of models with the app and testing it on Windows.
- Labels and values that OCR returns as separate lines are not yet joined for scanned pages as well as they are for PDF text.
- Machine learning: no trained model is part of the app. Any future model must be tested on the validation set before it is described as working.

## 4. Room and wall reconstruction

- On 87 rooms from new drawings, 0.2.3.9 Find room is within 5% on 48 and Scan building on 43. Next: inside walls drawn hatched or dashed, corners at doors, closets with their own walls, and scanned plans.
- The 3D model is built from measurements, not from the drawing. Detecting walls and openings from linework, so the model can be checked against the plan, is not started.

## 5. Speed on the contractor PC

- No timing has been made on the contractor's Windows 11 PC (i7 13th gen, RTX 4060 Ti 8 GB, 16 GB). Performance-Benchmarks.csv holds timings from the Linux development container and from a GitHub Windows build machine. Run Performance Test in the app (toolbar) measures your own PC and saves a CSV; sending that file back would let the next release report real figures.
- Text extraction through the PDF library runs one page at a time and is the slowest stage (about 60% of scan time). A second PDF library, or a separate process per worker, would be needed to read pages truly in parallel.

## 6. Housekeeping

- DrywallEstimatorPro/source is now the complete source tree and is checked against the older reconstruction (0.1.0 source ZIP plus the preview/0.2.0 overlay) on every Windows build. Once one release has been built and checked this way, the overlay can be retired and future work can happen in the source tree only.
- Drywall repository pull requests #1 to #3 (phases 1 to 3) are still open and unmerged; the 0.2.x line lives on the drywall-estimator-pro branch of the pie repository.
- Code signing, cloud sync, accounts, contracts and signatures remain out of scope unless requested.
