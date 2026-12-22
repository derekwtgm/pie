# Drywall Estimator Pro — Development Roadmap after 0.2.3.5

This roadmap lists work that is not finished or could not verify, in the order it matters to a working estimator. Nothing here is promised by a date. Figures are from Blueprint-Validation-Report.pdf. Sections 1 to 6 were written for 0.2.3.3 and 0.2.3.4 unless they say otherwise.

## Done in 0.2.3.5

- Find room uses the drawing scale, and warns or refuses when an outline is doubtful.
- Dimension lines beside tubs and stalls no longer cut scanned rooms short in most cases.
- More level markers are read, including two-unit values.
- A fresh set of 40 projects was collected and scored once with the code locked. It is now development data, so the next release needs another.

What that test showed, in the order it matters:

- **Window heights read as plate heights.** This gives a wrong wall height, so it comes first.
- **Scan building has no warnings.** 16 of 46 rooms were more than 25% off with nothing on screen. The wall checks Find room now uses should be applied to it.
- **Too many Find room warnings** (36 of 75, 14 of them on good outlines). People stop reading warnings that are often wrong.
- **Whole sets where nothing is found**, for example floor elevation tags such as UFE: 58.00.
- **Usable ceiling and wall heights** are still rare: bare numbers in ceiling tags, plain section dimensions, and carrying section heights to plan rooms.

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

- On 80 rooms from new drawings, 0.2.3.5 Find room is within 5% on 36 and Scan building on 19. Next: warnings for Scan building, fewer false warnings in Find room, thick walls, and L-shaped rooms.
- The 3D model is built from measurements, not from the drawing. Detecting walls and openings from linework, so the model can be checked against the plan, is not started.

## 5. Speed on the contractor PC

- No timing has been made on the contractor's Windows 11 PC (i7 13th gen, RTX 4060 Ti 8 GB, 16 GB). Performance-Benchmarks.csv holds timings from the Linux development container and from a GitHub Windows build machine. Run Performance Test in the app (toolbar) measures your own PC and saves a CSV; sending that file back would let the next release report real figures.
- Text extraction through the PDF library runs one page at a time and is the slowest stage (about 60% of scan time). A second PDF library, or a separate process per worker, would be needed to read pages truly in parallel.

## 6. Housekeeping

- DrywallEstimatorPro/source is now the complete source tree and is checked against the older reconstruction (0.1.0 source ZIP plus the preview/0.2.0 overlay) on every Windows build. Once one release has been built and checked this way, the overlay can be retired and future work can happen in the source tree only.
- Drywall repository pull requests #1 to #3 (phases 1 to 3) are still open and unmerged; the 0.2.x line lives on the drywall-estimator-pro branch of the pie repository.
- Code signing, cloud sync, accounts, contracts and signatures remain out of scope unless requested.
