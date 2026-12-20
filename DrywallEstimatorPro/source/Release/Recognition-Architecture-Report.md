# Recognition Architecture Report — Drywall Estimator Pro 0.2.3.3

20 December 2026. This report describes how 0.2.3.3 reads heights and geometry from drawings, what each stage reports about itself, and what was measured. All numbers below come from runs described in Blueprint-Validation-Report.pdf. Nothing here is a machine-learning model: every stage is written rules, and no trained model is part of the app.

## 1. The pipeline

Auto heights reads each page in six stages. Every stage is timed separately and reports what it found, so a slow or empty result can be traced to one stage.

| Stage | What it does | Code |
|---|---|---|
| 1 Text extraction | Reads the page's embedded text with positions and sizes through PDFium, plus the straight strokes of the vector drawing (form objects opened, at most 400,000 strokes a page). | Infrastructure/Blueprint.cs, Linework.cs |
| 2 Page quality | Decides whether the embedded text can be trusted: text layer, little text, corrupted text layer (unmapped font characters), scan with a text overlay, vector drawing with no text (outlined lettering), or image/blank. Pages that are not a good text layer are also sent to OCR. The embedded text is always kept. | Engine/PageQuality.cs |
| 3 Height notes | Reads printed height notes: ceiling heights, plates, top of wall, underside of structure, bulkheads, slopes, vaults, level markers, metric tags read through the set's own legend. | Infrastructure/VerticalScan.cs, Engine/Vertical.cs, Datums.cs |
| 4 Dimension lines | New in 0.2.3.3. Finds vertical dimension lines on sections and elevations from the vector strokes: a vertical line, end marks (ticks, arrows or dots) or extension lines at both ends, and a length lettered beside it (8'-0", 2438). The length is checked against the drawing scale where one is known. The words at each end (T/O PLATE, U/S CEILING, LEVEL 2) say what the dimension measures. | Engine/Dimensions.cs |
| 5 OCR | Pages the quality stage marks are read by Windows OCR in tiles. Each OCR line can produce correction candidates (TIO → T/O, IJ/S → U/S, 9-O → 9'-0", missing foot or inch marks). The raw OCR text is kept beside every candidate. Candidates are never applied automatically. | Engine/OcrText.cs, Dimensions.cs (OcrCandidates), Desktop OCR |
| 6 Association and filtering | Every reading is put in one class (section 3), duplicates are merged, and readings are matched to measurements by position, room name or typical note. | Engine/Readings.cs, HeightResolver.cs |

Pages are read in parallel, one page per worker, with as many workers as the computer has logical cores. The PDF library itself is not thread-safe, so text and stroke extraction from PDFium still runs one page at a time behind a lock; the reading stages after it run in parallel. Results are merged back in page order, so the output does not depend on the number of workers. This was checked: on the 9 development files the output with 1 and 4 workers was identical, apart from timings, and identical to the output before the change. Extracted text is cached per file and page for the session, so a second scan of the same drawing skips stage 1.

## 2. Stage diagnostics on the new validation set

Measured in the Linux build container (4 logical cores) on the 40 files (1,334 pages) of the 0.2.3.3 validation set, with the recognizer frozen.

| Stage | Seconds | Share |
|---|---|---|
| 1 Text extraction | 90.1 | 60.4% |
| 2 Page quality | 18.1 | 12.1% |
| 3 Height notes | 3.3 | 2.2% |
| 4 Dimension lines | 37.6 | 25.2% |
| 5 OCR | not run | Windows only; not available in the Linux container |
| 6 Association and filtering | 0.03 | 0.0% |
| Total | 149.1 | |

Stage seconds are added up across the 4 workers, so they are processor time, not waiting time. The whole set took 41.0 seconds of wall-clock time (32.5 pages a second).

Text extraction through PDFium is the bottleneck and cannot be parallelised without a second PDF library. Dimension-line search is the second largest cost, because it looks at every stroke on every page.

## 3. Reading classes (section 9)

Every reading gets exactly one class before it can be used:

- **Applicable**: a room, wall, ceiling, plate or bulkhead height that can set a measurement.
- **Contextual**: a datum, floor, structure or storey value, used to work out heights but never set directly.
- **Duplicate**: the same text at the same place on another sheet (a reissued sheet).
- **Unrelated**: site grades, spot elevations, footings, parapets, inverts, and similar values outside the drywall.
- **Ambiguous**: a value whose unit (metres or feet) the drawing set does not settle.
- **Rejected**: a value no room could have (under 3 ft or over 60 ft for a room height).

Unrelated and rejected readings are left out of Auto heights. On the 40 validation files the frozen build classed 837 readings: 750 Contextual, 63 Applicable and 24 Duplicate. None was classed Unrelated, Ambiguous or Rejected, so on this set the filter removed nothing and precision is the same with and without it. The filter is tested on constructed readings (a check fails when unrelated and rejected readings are kept), but on real drawings site grades and spot elevations are classed Contextual rather than Unrelated, so they stay in the evidence list.

## 4. Cross-sheet references (section 10)

Each page's own sheet number is read from its largest sheet-number lettering. Callouts on the page (1/A401, a section bubble, SECTION A-A, SEE A3.2) are read and joined to the page that carries that sheet number. On the development set, a sheet number was found for 44.6% of pages and 30.1% of keyed references were found and joined. References are shown as evidence; they do not yet carry a height from a section to a plan automatically.

## 5. Project hierarchy (section 10)

Project › Building › Floor › Suite › Room › Wall › Face › Layer or Opening, and Room › Ceiling › Plane, Bulkhead or Soffit. IDs are built from saved values, so they stay the same between sessions without any change to the database. Limits: one building per project, one floor per calibrated drawing page, a suite only where the room name carries a unit number, and "Unassigned" rooms where a measurement has no room name.

## 6. Room and wall reconstruction (section 11)

0.2.3.3 did not add new room or wall detection. Scan building (automatic room outlines from the plan raster) and Find room (one click inside a room) are unchanged from earlier versions. For the first time they were measured on real floor plans against hand-measured rooms: see section 8 and Complete-Takeoff-Validation.csv.

## 7. 3D model (section 12)

The 3D model is built from the saved measurements, not from the picture. Each wall segment is one face from the floor to its recorded height or profile, with placed openings cut out (round heads drawn as true arcs) and curved walls drawn as strips. Sloped and vaulted ceilings are planes: where two sloped planes share an edge it is taken as the ridge, otherwise the plane rises from its longest edge, and the model says when a direction was inferred. Each face's area is measured from its own geometry (and from its triangles) and compared with the estimate for that measurement. Openings with no position, and returns, are listed as "deducted but not drawn". On the worked example and on every check, drawn area plus the undrawn parts equals the estimate within 0.1%. Clicking a face selects its measurement and Show on drawing opens its page.

## 8. Validation results

Scored with the recognizer frozen, against a Level C answer key (AI-prepared, AI-checked; not estimator-verified) of 1,212 height statements on 337 pages of the 32 validation projects. Full detail in Blueprint-Validation-Report.pdf.

| Measure | 0.2.3.2 | 0.2.3.3 | Target |
|---|---|---|---|
| Heights in the text with a value, found | 20.8% | 29.2% | – |
| Ceiling recall | 2.8% | 12.6% | 85% |
| Wall recall | 1.6% | 8.6% | 80% |
| Level recall | 34.3% | 42.4% | – |
| Precision | 62.4% | 62.0% | – |
| F1 | 31.2 | 39.7 | 85 |
| OCR recall, 32 scanned pages | 0% | 11.1% | 75% |
| Dimension-line readings | 0 | 169 (71.2% of those on keyed pages matched) | – |
| Sheet numbers read | – | 40.7% of keyed pages | – |
| Printed references found | – | 58.6% | – |
| Regression benchmark statements lost | – | 0 of 171 | 0 |

Stage 4 (dimension lines) accounts for all of the regression gain and for all of the new ceiling (21) and wall (9) finds on the validation set. The largest remaining miss is ceiling tags written with a tolerance ("CH: 12'-0"+/-") and wall heights printed as plain section dimensions with no words at either end.

## 9. Machine learning

No machine-learning model is part of 0.2.3.3. Recognition is written rules. RapidOCR (PaddleOCR models run through ONNX Runtime) and Tesseract were benchmarked as possible OCR engines but are not bundled or integrated. Nothing is sent to a cloud service.
