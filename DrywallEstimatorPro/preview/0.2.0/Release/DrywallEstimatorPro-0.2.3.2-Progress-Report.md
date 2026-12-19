# Drywall Estimator Pro 0.2.3.2 / Progress report

Date: 19 December 2026. Branch: drywall-estimator-pro (repository derekwtgm/pie). Unsigned Windows x64 development preview.

## In short

- **Defects 5.1 to 5.4 are fixed**, each with checks that fail when the fix is removed.
- **New since 0.2.3.1:**
  - Canadian metric reading;
  - OCR for pages without text;
  - click-to-source evidence;
  - four high-work methods;
  - per-project reading corrections.
- **Saved jobs survive the upgrade.** A real 0.2.0 database upgrades and reopens with its projects intact, and the worked example still gives 451 sq ft, 16 sheets and $383.35.
- **Checks:** 825 local checks pass (564 in 0.2.3.1; target 814 or more).
- **Recognition is still far from the targets.** On 20 held-back projects, Auto heights found 15.6% of printed heights, up from 9.9% in 0.2.3.1. Precision dropped from 55.1% to 32.3%. The recognition and precision targets were missed; area error and cross-sheet were not measured on real drawings; the regression target was met. See Blueprint-Validation-Report.pdf.

## Status by part of the brief

### Verify and baseline: completed
- 0.2.3.1 was rebuilt from the published files and its checks re-run before any change.
- Unrelated software in the repository (EightMax) was not touched. Its own Windows workflow keeps failing for reasons unrelated to this work.

### P1, defects 5.1 to 5.4: completed and tested
- **5.1** Two different slopes for one ceiling are a Conflict in any order and are never applied.
- **5.2** A note naming a room that appears more than once on its storey is Ambiguous and is never guessed.
- **5.3** Export runs a readiness check first. The checklist covers:
  - conflicts and ambiguous rooms;
  - missing or unconfirmed heights;
  - duplicates and assembly references;
  - unplaced openings and scale differences;
  - unmeasured pages and unchecked high work.

  You can accept an item with a note. The acceptance lapses if the measurement changes. You can also print an internal preliminary PDF marked NOT FOR CUSTOMER.
- **5.4** Finish area by surface type always adds up exactly to the installed total.
- When each fix was removed in turn, 5, 5, 3 and 5 checks failed.

### P2, combined recognition and evidence-based confidence: completed, measured
- Confidence comes from independent sources on different pages.
- OCR readings and repeats on the same page never count as a second source.

### P3, Canadian recognition: completed in code, partly effective on new drawings
- **7.1 Metric elevations:**
  - two- and three-decimal level markers;
  - units inferred only from the drawing set's own dimensions;
  - differences between compatible elevations (100.000 to 103.050 m = 10.007 ft);
  - never an absolute elevation as a wall height.
  - After the freeze, scoring found bare EL numbers on imperial sets shown as metres. This was fixed (5 checks), and the project that showed it was moved to development.
- **7.2** Metric ceiling tags (ACT-1 2800, GWB-1 2700) are read through the set's own legend. Acoustic is never drywall. A tag without a legend is never applied.
- **7.3** Dimensions printed between two level markers are read.
- **7.4** Raised and stacked fractions are kept at full precision.
- On held-back drawings, level recall rose from 4.4% to 13.4%. Ceiling recall did not change.

### P4, OCR in Auto heights: built and tested on a synthetic sheet; not effective on real scans yet
- Pages with no text layer are read by Windows OCR, in tiles, with positions.
- OCR readings are marked, start Low and unticked, and never count as independent confirmation.
- Real Windows OCR read a test note at the right position on a 9000-pixel-wide sheet.
- On 32 real held-back pages (a scanned Winnipeg set for two infill houses and a retail set drawn with outlined text), OCR read the text but produced no usable height (0 of 103). Misread inch marks and slashes defeat the recognizer, and pages with a scanner text layer are not sent to OCR. **OCR is not effective on real scans yet.**

### P5, cross-sheet model: partial
- Storey titles, level datums and repeated values are linked across sheets.
- Section callouts, grid lines and detail references are not followed.
- The 90% cross-sheet target was not measured. A stand-in measure is 12.7% (0.2.3.1: 7.1%).

### P6, evidence and click-to-source: completed
- Each applied height stores file, page, position, reading method, status and note text.
- The Review queue can open that page and ring the note (Windows screenshot in the manual).
- Heights applied by older versions have no stored position.

### P7, 3D view: not improved
Lower priority in the brief. The preview now opens on the page with walls, and a screenshot is taken on Windows. No 3D features were added.

### P8, high-work modes: completed
- Four methods: whole surface, area above the height (from each wall's geometry, deducting only the part of an opening above the height), fixed amount, and percentage.
- One method per job; amounts for another method are refused, so the premium cannot be charged twice.
- Every amount starts blank. No labour rate was added. The $0.85 Level 4 rate and the 2-person crew at 12,000 to 18,000 sq ft per week are unchanged.

### P9, local correction database: completed
- Per project: ignore a reading, correct a value, or set a finish tag's meaning. Each correction needs a reason and can be reviewed and removed.
- Corrections are stored inside the project only. Nothing is shared between projects or sent anywhere.

### Section 14, drawing packages: completed with shortfalls
- 56 files from 55 projects (1,303 pages), Canadian first, with source, SHA-256, rights note, category, units and revision in the manifest. No third-party drawing is stored in the public repository.
- **Shortfalls:**
  - hotels 1 of 3, offices 4 of 5;
  - few Alberta sets;
  - several US sets were used to fill categories.
- **Sources not usable:**
  - apps.kelowna.ca refused automated download;
  - www.colwood.ca and www.salmonarm.ca were blocked by this environment's network;
  - Medicine Hat's catalogue needs terms to be accepted by a person.

### Section 15, validation protocol: completed, with an AI-prepared key
- The split was fixed before any run, and 36% of projects are held back (at least 25% required).
- The recognizer was frozen and fingerprinted, then scored on held-back drawings. After the post-scoring fix the release build was re-run on them for checking only; its results on the 20 independent projects are identical. Results for 0.2.3.1 and 0.2.3.2 are reported side by side.
- One project was moved to development after a post-scoring fix, and its numbers are reported separately.
- The key is AI-prepared and AI-checked, **not estimator-verified**.

### Section 16, targets: recognition targets missed, two not measured, regression met
See the target table in Blueprint-Validation-Report.pdf.

### Section 17, tests: completed
- 825 checks pass on Linux. The same 825 checks pass on a GitHub Windows Server build machine, along with the desktop smoke test, installer, uninstaller and real Windows OCR.
- Mutation testing: the fixes listed below were broken on purpose. The new metric-tag, dimension-string and fraction reading was not tested this way.
- Interactive Windows testing is a scripted smoke test that:
  - opens the window;
  - edits points;
  - saves and reloads;
  - exports PDFs;
  - takes screenshots;
  - runs OCR.

  Mouse and keyboard editing by a person was not automated.

### Section 18, contractor hardware: not tested
Timings come from a Linux container and a GitHub Windows Server build machine. Nothing was run on the Windows 11 PC (i7 13th gen, RTX 4060 Ti, 16 GB).

### Section 19, CI and source: completed
- Every push builds, tests, packages and installs on Windows. The window header now shows the real version.
- The source zip is assembled by CI from the 0.1.0 source plus the 0.2.x overlay. This is documented, but not yet a single tree.

## Mutation tests (fix removed, checks that failed)

- **Defects:**
  - 5.1 slope conflict: 5;
  - 5.2 ambiguity: 5;
  - 5.3 export gate: 3;
  - 5.4 surface types: 5.
- **OCR:**
  - Low cap: 2;
  - independence rule: 1;
  - method tag: 1;
  - tile duplicate removal: 1;
  - text cleaning: 3.
- **High work:**
  - area above counts whole face: 5;
  - fixed amount alongside another method: 2 (checks added after the first try caught 0);
  - openings not deducted: 6;
  - fixed amount with no high surface: 1.
- **Corrections:**
  - page scope ignored: 2;
  - ignore rule does nothing: 3.
- **Evidence:** stale evidence shown after a manual edit: 3.
- **Post-freeze unit fix:** 4.
- **Database upgrade step removed:** 2 on the released suite. An early run, before the upgrade-refusal checks existed, caught 0.
- Some results above were run on the earlier 738- and 820-check suites, and two needed new or rewritten checks before they were caught (noted).

## Saved jobs

- Database version 2. The first open keeps an untouched copy (projects.db.before-v2-…depbackup), checks every project loads, and stops without changes otherwise.
- Every build upgrades a real 0.2.0 database and checks its projects and quantities.
- Databases saved by 0.2.0 and 0.2.3 are tested and keep their quantities. 0.2.1 to 0.2.3.1 use the same database format (version 1) but were not tested separately.

## Outstanding

1. Estimator-verified answer key and real hand takeoffs (area error).
2. OCR that works on real scans (inch-mark and slash repair, label and value joining), and sending pages with a scanner text layer or outlined text to OCR.
3. Reading of bare spot values and section dimension strings for wall heights.
4. Cross-sheet links (callouts, sections), and the 3D view.
5. Timing on the contractor's PC.
6. Drywall repository pull requests #1 to #3 are still open and unmerged.
