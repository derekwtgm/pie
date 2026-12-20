# Drywall Estimator Pro 0.2.3.3 / Progress report

20 December 2026. Branch drywall-estimator-pro of derekwtgm/pie, built from 0.2.3.2 (commit f672122).

## In short

- **Defects fixed:** all three defects in the brief (5.1 gables, 5.2 approvals, 5.3 repeated room names) are fixed, each with checks that fail when the fix is removed.
- **New features:** dimension-line reading, page-quality detection, OCR correction suggestions, reading classes, cross-sheet references, a project hierarchy with lasting IDs, a real 3D model, a review dashboard with a correction cost preview, and an in-app performance test.
- **Results on 32 held-back projects** (frozen recognizer, Level C answer key):
  - heights in the text found: 29.2% (0.2.3.2: 20.8%);
  - ceilings 12.6%, walls 8.6%, precision 62.0%;
  - OCR found 11.1% on scanned pages.
  - **Every recognition, OCR, area and material target was missed.**
- **Room takeoffs:** on 54 real rooms, Scan building found 33, with a median area error of 2.8%.
- **Met:** the geometry target (0.1%) and the regression target (1,227 of 1,227 checks; no height lost on the old benchmark).
- **The worked example still gives 451 sq ft, 16 sheets and $383.35.** A 0.2.0 database and a 0.2.3.2 database open with their projects intact.
- **Not done:**
  - nothing was measured on your own PC;
  - there is no machine-learning model;
  - no reference was verified by a contractor or a professional;
  - no new room or wall detection was built.

## Status by part of the brief

### §5 Defects 5.1 to 5.3: completed and tested

- **5.1:** high work on a gable-end wall is measured from the eave you entered, so the defect example costs $18 whatever ceiling height was stored. Gables saved by an earlier version are listed for review and never changed.
- **5.2:** an approval records the drawing, scale, geometry, readings, interpretation and status it was made on. It lapses, with history, when any of them changes. This needed database version 3: a versioned migration that keeps an untouched copy first.
- **5.3:** a note naming a suite sets only that suite's room. A note naming only "Bedroom 2" sets neither room and is shown as ambiguous. The same name on another storey is not ambiguous.

### §6 Staged pipeline: completed

- Six timed stages: text, page quality, height notes, dimension lines, OCR, and association with filtering. Each reports its own counts and time.
- On the 40 validation files (1,334 pages, Linux container):
  - text extraction was 60% of the work and dimension lines 25%;
  - wall clock 41.0 s.

### §7 Dimension lines: completed, partly effective

- Vertical dimensions on sections and elevations are read from the linework: end marks, extension lines, the printed length and the words at each end. A dimension that disagrees with the scale is not used.
- 169 readings on the validation files (0.2.3.2: none). Of those on keyed pages, 71.2% matched the key.
- They account for all the new ceiling and wall finds.
- Weak point: on busy sections the wrong end words can be picked.

### §8 OCR: completed in code, low effect

- **Page quality:** corrupted text layers, scans with a text overlay and outlined lettering are detected and sent to OCR.
- **Correction suggestions:** TIO → T/O, IJ/S → U/S, missing foot marks, letter O for zero. Each keeps its raw text and needs your confirmation. A check proves suggestions are never applied by themselves, and that check was shown to fail when the rule was broken.
- **Benchmark** on 32 real scanned pages:

| Engine | Recall |
|---|---|
| Windows OCR | 0% |
| Windows OCR with suggestions | 11.1% |
| Tesseract | 2.8% |
| RapidOCR (PaddleOCR models on ONNX Runtime) | 6.9% |

- Only Windows OCR, which is part of Windows, is used: nothing else was bundled.
- OpenCV pre-processing and the native PaddleOCR runtime were not tested.

### §9 Reading classes: completed; the filter removed nothing

- Every reading gets one class.
- On the validation drawings, the run with the filter off gave exactly the same readings, so precision before and after filtering is the same (62.0%).
- Site grades and spot elevations are classed Contextual, not Unrelated. This was left as measured, not tuned after scoring.

### §10 Cross-sheet references and hierarchy: completed, measured

- **References:** sheet numbers read on 40.7% of keyed pages; 58.6% of printed references found; 44.6% of found references lead to a sheet in the same set. References are evidence only: a height is not carried from a section to the plan.
- **Hierarchy:** project to opening, with IDs that survive rebuilding and reopening. Both are checked.

### §11 Room and wall reconstruction: not started (measured only)

- No new detection was built.
- Existing Scan building and Find room were measured on real rooms (see §17).

### §12 3D: completed

- Supported: sloped and vaulted planes, openings cut from walls, and curved walls.
- Controls: rotate, zoom, pan, isolate and select, plus click a face to show it on the drawing.
- Every measurement's drawn area is compared with the estimate within 0.1%. Unplaced openings are listed as "deducted but not drawn".

### §13 Dashboard: completed

- Counts and filters by status, page, surface and text.
- A live preview of a corrected height's effect on area, sheets, price and crew weeks. Nothing is saved until you apply it.
- Uses your Level 4 rate ($0.85 unless you change it) and your crew (2 people, 12,000 to 18,000 sq ft per week, editable). Computed on your computer only.

### §14 Machine learning: none

- No model is part of the app.
- Nothing is sent to a cloud service.

### §15 New projects: completed with small shortfalls

- 75 public Canadian projects (88 files, 3,611 pages).
- Two building types are one project short of their target: vaulted (6 of 7) and basement (5 of 6). No US sets were included.
- Drawings are used locally only and are not in the repository or the release. The manifest gives each source URL and SHA-256.

### §16 Reference levels and validation: completed; everything is Level C

- The split was fixed before any recognizer run: 32 validation projects (43%).
- The recognizer was hashed before scoring, and the hashes still match.
- **The answer key is Level C** (AI-prepared, AI-checked): 1,365 statements on 337 pages.
- No Level A or B reference exists. No Level D item is in the scores.
- The 20 projects of 0.2.3.2 were scored as the regression benchmark: nothing lost, 19 gained.

### §17 Real takeoffs: completed with shortfalls

- **54 rooms on 20 floor plans**, all from validation projects:
  - 11 residential plans (30 rooms);
  - 9 multifamily or commercial plans (24 rooms).
- Each room was measured twice, independently, by AI. The two agree within 5% on 51 rooms.
- **No professionally verified takeoffs could be found**, so the 5 asked for are missing. No synthetic room was substituted.
- **Before correction (Scan building):**
  - 33 found;
  - median area error 2.8%;
  - 20 within 5%.
- **After correction (Find room where Scan missed):**
  - 45 with a result;
  - median area error 8.8%;
  - still 20 within 5%.
- **Board material:** comparable on only 4 rooms. None was within 5%.

### §18 Targets

| Target | Result |
|---|---|
| Wall ≥ 80% | 8.6%: not met |
| Ceiling ≥ 85% | 12.6%: not met |
| OCR ≥ 75% | 11.1%: not met |
| F1 ≥ 85 | 39.7: not met |
| Area ≤ 5% | 20 of 54 rooms within 5%: not met |
| Material ≤ 5% | 0 of 4: not met |
| Geometry ≤ 0.1% | met |
| Regression 100% | met |

No drawing was removed and no scoring rule was changed after results were seen.

### §19 Tests: completed

- **1,227 checks** pass on Linux and on Windows CI (at least 1,225 were required). 111 of them are table rows worked out by hand.
- **Mutation tests:** 22 of 23 deliberate faults were caught. The one missed sits behind a guard that no input reaches.
- **End-to-end on real PDFs:**
  - Windows CI downloads two public drawing sets (hash-checked) and runs the app's OCR reader on 32 pages;
  - the validation and takeoff runs drive the app's own scan on all 40 validation files.
- **Windows UI:** a smoke run in CI opens the app, scans, uses the 3D model, dashboard, hierarchy and performance test, and takes the manual's pictures. Mouse-and-keyboard editing is not driven automatically.

### §20 Performance: completed in code; not measured on your PC

- Pages are scanned on several threads and their text is cached.
- **Run Performance Test** (toolbar) times 10 to 250 synthetic pages and saves a CSV.
- On a GitHub Windows build machine, 250 pages took:
  - 2.33 s on 1 thread;
  - 1.15 s on 4 threads;
  - 0.98 s from the cache.
- Real drawing sets take much longer. The 40 validation files took 41 s in the Linux container.
- **Nothing was measured on your Windows 11 PC.** Running the test there and sending the CSV would give real figures.

### §21 Source and README: completed

- The README now describes 0.2.3.3.
- DrywallEstimatorPro/source is one complete source tree. Every Windows build checks it file by file against the older reconstruction and builds and runs its checks. The older reconstruction is kept until a release built this way has been verified.

### §22 Release files

All files named in the brief are attached to the release, with SHA256SUMS.txt. The manual has real window pictures from the Windows test run.

## Outstanding

- Level A or B evidence: a contractor-measured set of rooms and heights on 2 or 3 validation drawings.
- Ceiling tags with a tolerance (CH: 12'-0"+/-), and wall heights printed as plain dimensions.
- Splitting merged rooms in Scan building, and stopping Find room at furniture and hatching.
- Carrying heights from sections to plan rooms through references.
- Bundling a stronger OCR engine (RapidOCR) and testing it on Windows.
- Timings on your own PC.

See Development-Roadmap.md for the full list.
