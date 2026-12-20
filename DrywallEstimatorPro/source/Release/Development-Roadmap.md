# Drywall Estimator Pro — Development Roadmap after 0.2.3.2

This roadmap lists work that 0.2.3.2 did not finish or could not verify, in the order it matters to a working estimator. Nothing here is promised by a date.

## 1. Get real accuracy evidence from estimators (highest priority)

- The 0.2.3.2 validation answer key was prepared by AI readers and checked by an independent AI pass, not by an estimator. A contractor-checked key on at least 10 of the held-back projects is needed before any accuracy figure can be called verified.
- Hand takeoffs (area, sheets, heights) of at least five real jobs are needed to measure the area-error target (5% or less). No real-job area comparison was possible in 0.2.3.2.
- The held-back projects have now been scored once. Any recognition change made from what they showed must move those projects to development, and the next release needs a fresh held-back set, collected and split before anyone looks at it. One project (s1-007) has already moved for this reason.

## 2. Recognition gaps seen on held-back drawings (largest first)

- Bare spot values and level tags on plans and elevations (54', 10'-3" T.O.S., FFE values) are not read. The apartment, office and mixed-use sets, and one of the two townhouse sets, scored zero for this reason. The other townhouse set scored 16 of 20.
- Wall heights printed only as dimension strings on sections, without two recognised level markers, are not read (wall recall 0.9%).
- Precision: site spot elevations and every repeat of a level marker are listed. Grouping repeats and leaving site and landscape sheets out would shorten the evidence list.
- Storey names on elevations next to door heights (SECOND FLOOR next to 6'-8") are still read as level markers.
- Finish tags with no text legend are never given a meaning. A correction rule can supply it per project.
- Single-decimal elevations (EL 85.0) stay "unit not confirmed".

## 3. Scanned drawings and outlined text

- OCR works on a synthetic sheet with real Windows OCR. On 32 real held-back pages it read the text, but produced no usable height:
  - inch marks were lost (EL. 124-0');
  - slashes became letters (TIO ROOF, IJ/S);
  - labels and values came back as separate lines.

  Repairing these patterns and joining label and value lines is the next OCR task. It must be developed on development scans, not on these held-back pages.
- Auto heights sends a page to OCR only when it has no text at all. Scans with a scanner text layer, and pages drawn in outlined text, are never sent. A per-page "text looks unusable, read with OCR" choice is needed.
- Rotated text, handwritten notes and very small text on large sheets may be missed.

## 4. Cross-sheet model

- Notes on other sheets are matched by room name and storey title only. Section callouts, grid lines and detail references are not followed. A building model that links plan, section and RCP views is the largest remaining recognition project.

## 5. 3D view

- The 3D preview was not improved in 0.2.3.2 (lower priority in the brief). Sloped ceilings still draw flat, and openings are not shown.

## 6. Speed on the contractor PC

- No timing has been made on the contractor's Windows 11 PC (i7 13th gen, RTX 4060 Ti, 16 GB). Timings in Performance-Benchmarks.csv come from a Linux development container and a GitHub Windows build machine. A one-click timing report inside the app would let the contractor measure it.

## 7. Housekeeping

- Drywall repository pull requests #1 to #3 (phases 1 to 3) are still open and unmerged; the 0.2.x line lives on the drywall-estimator-pro branch of the pie repository. Deciding where future work lives would simplify releases.
- The source package is rebuilt by the Windows job from the 0.1.0 source archive plus the 0.2.x overlay. A single self-contained source tree would be simpler to rebuild by hand.
- Code signing, cloud sync, accounts, contracts and signatures remain out of scope unless requested.
