# 0.2.3.1   /   Automatic heights: development progress

**Version.** 0.2.3 was already published when this work began, and the roadmap reserves 0.2.4 for specification reading. This work is therefore numbered 0.2.3.1: a fuller version of the 0.2.3 height work, not a new milestone.

**Starting point.** Commit 7f0baad (0.2.3), with 391 passing checks. The build now passes 564 checks on Linux and on the Windows runner. Windows validation run 50530237336 on commit cd53ce2 built with 0 warnings and 0 errors, passed all 564 checks, kept the worked example at 451 sq ft and read the text-recognition practice page. The release run repeats these checks on the published commit, and its results are in Windows-Validation-Results.txt. The worked example still gives 451 sq ft installed, 16 sheets and $383.35. A database saved by 0.2.3 opens with identical quantities. No change was made to the database layout: new fields are optional, and older projects read them as empty.

**What was built.**

- Auto heights reads the whole drawing set in the background. For each measured wall or ceiling it proposes a height, shows the notes it used and why, and gives a status: Confirmed, High, Medium, Low, Conflict or Missing. Nothing is applied until you keep the row ticked and press Apply. One Undo reverses the whole batch.
- Conflicting or missing heights are recorded on the measurement and left for you. The software never fills in an assumed height.
- Locked heights are never changed by Auto heights or Scan building.
- Gable faces above an eave, a simple 3D preview, colour-coded height labels and height status in the review queue.
- Level 4 finishing rate stays editable (default $0.85 per sq ft, unchanged). The optional high-work allowance above a chosen height is blank by default.

**Independent code review.** A separate review of the first draft reported 32 findings. A re-check confirmed 31 of them, and two pairs described the same problem, leaving 29 distinct problems. All 29 were fixed. 19 of the fixes concern how notes are read, matched to rooms and costed. 17 of these have a check that was run against the draft code and fails there. Of the other two, the high-work allowance unit was fixed by relabelling a screen field, which no check covers, and ceilings with no level have a check on the released code only. The other 10 (screen behaviour, packaging, Scan building) were checked by reading the code only. One fix is partial: sloped ceilings under the allowance height are counted as "not checked" rather than measured.

**Real drawings.** Two groups of public drawings were added: 29 PDF files from GitHub (153 pages), each page read by eye into an answer key, and 35 Canadian PDF files from municipal and tender sites (876 pages; 22 BC, 9 Alberta, 2 Manitoba, 1 Ontario, 1 unstated). Some files in each group are parts of the same project. Nine of the Canadian files were set aside before the software read them, and answer keys were made for those nine. Results, split rules and caveats are in Blueprint-Validation-Report.pdf. In short: on drawings used for tuning, the software finds 44% of printed height statements, and about 85% of what it reports agrees with the answer key. On the nine new Canadian files held back for testing it found only 44 of 564 statements (7.8%): 10% of ceiling notes, 9% of level markers and 2% of wall, plate and structure notes. The main gaps are level markers in metric or unusual forms (about 200 missed), bare dimension strings on elevations and sections (about 160), and metric ceiling tags such as ACT-1 2800 (77, all in one office set). 21 of its readings on one townhouse set were wrong: the storey line of a unit label (THIRD FLOOR) joined to a nearby door size or other value and read as a floor level. Level markers are never used as heights, so these change no quantity. These held-back results were not used to change the software. **Auto heights is a helper that must be checked, not a replacement for reading the drawings.**

**Not measured.** Whether notes are matched to the right room on real drawings (only synthetic pages are tested). Field accuracy against finished jobs. The specified customer workstation (Windows results come from a GitHub runner). The answer keys were made by AI reviewers reading the drawings, not by an estimator.

**Sources that need your decision.** Two public house-plan catalogues (CMHC and a BC catalogue) require accepting their terms before download. They were not used. Several Nanaimo files refused access (403), and some addresses redirected to hosts this session could not reach.

# 0.2.3   /   Validation and development progress

The verified starting point was 30229048232d3feef639493b76c7beaa8d85cb6d. The prior 275 checks passed. The new build passed 391 checks on Linux, including 116 additional checks. The synthetic suite reported 5.122 seconds and 387.9 MiB peak working set. See Windows-Validation-Results.txt for runner evidence.

Geometry examples A through D matched at the requested precision. Geometry-Validation-Results.csv covers measured examples. Tests exercise profiles, slopes, placed openings, layers, ordering, history, conversions and conflicts. These results do not measure field accuracy.

35 new Oakville municipal PDFs with distinct hashes supplied 338 pages. Nine files with 137 pages were reserved before text inspection. Previous splits remain unchanged. These are chiefly planning elevations. Building categories and units are tentative text cues. Submission codes are not verified revision dates. The requested geographic and category mix was not achieved.

The embedded text pass processed 338 pages in 19.004 seconds summed across files. Peak process working set reached 723.8 MiB on Linux. 17 pages were empty or failed. Four other candidates appeared in one file. No direct wall or ceiling height candidates were found. The CSV records candidates and cumulative process peak, not successful assignments.

On d841170a9c.pdf page 1 a printed 10 ft dimension reaches the finished ceiling. Four 10 ft ceiling datum candidates appeared. Their spatial correspondence and uniqueness remain unverified. On reserved d25270520b.pdf page 33, printed levels 02 to 05 read 110.560, 115.260, 119.460 and 123.660 m. The scanner missed all four level markers. The first difference of 4.700 m is a storey interval, insufficient to infer board coverage.

There is no representative ground truth for wall or ceiling accuracy, associations, false positives, duplicates, corrections, conflicts or quantity errors. No field target is established. The runner does not benchmark the specified Windows workstation. Next priorities are spatial datum recognition, reliable scope matching and independent room takeoffs before broader automation.


# Development checklist • 15 December 2026

## 0.2.2 • room geometry snapshot

Built from fe916ec on drywall-estimator-pro. Restore with the existing lock files and .NET SDK 10.0.405. A local Release build of all projects passed without warnings. The synthetic suite passed 275 checks, up from 201. Windows installation, OCR and application smoke results belong to the Windows log for the published commit. Earlier counts and roadmap notes below record prior checkpoints.

### Measurements and review

Scan building checks every orthogonal orientation and reflection of a rectangular entry next to a closet. It requires a clear threshold, wall return and supported partition, skips competing matches, and projects surviving gaps onto the revised faces. Gold marks a repair. Optional fine-line and 45-degree detection operate on the selected pages. Guide room fits angled lines near the sketch. Curved wall stores one additional point to measure one circular face. The arc is sampled for display only.

The review step measures the intersection of concave polygons in plan. Same-scope overlaps of 0.01 sq ft or more must be resolved before committing a scan. Review queue also flags projected ceiling overlaps, exactly coincident straight spans of at least 0.05 ft, mismatched scanned pairs and open runs of four or more points ending within one foot of the start. Opposing single-sided closed room faces remain separate. These checks are advisory for saved projects. Each issue must be resolved against the plan.

### Reproduction and evidence

Use --field, --scan, --schedules, --placements and --irregular followed by the drawing directory. Run the existing --salinas and --ventura cases and --corpus as described below. The 35 non-reserved inputs were verified against the manifest. The 23 development files with 600 pages produced the same schedule counts as before. The seven reserved PDFs were excluded. Public plans remain external. The new Oakville checks are development cases.

- Standard scan on six views found distinct shapes at all 33 marked points and six further proposals. Point coverage does not measure complete room detection. Eleven area comparisons yielded mean absolute error 1.581 sq ft (2.078% mean absolute percentage error), median 1.471 sq ft (1.424%) and maximum 2.681 sq ft (5.928%). Three fell within 1%. Different reference scopes preclude a direct average comparison with 0.2.1.
- B.C. catalogue p61. The prior east bedroom target covered the rectangular part only. The separate core check remains 105.200 vs 106.492 sq ft. The updated target adds the entry beside the closet, using (485.32 − 461.845) × (505.165 − 468.013) PDF points times (35 / 242.35)². Full east result 123.361 vs 124.682. The new middle reference uses the same scale on (417.061 − 352.837) × (582.925 − 505.165) plus (374.869 − 352.837) × (505.165 − 468.013). All three entries must lie inside their bedrooms, with the study remaining separate.
- Oakville external-30 p5. Calibrate 17,400 mm across 268.701 normalized units. The top W/C follows eight inside corners, excluding the toilet compartment and closet. The standard scan missed its marked location. Fine lines returned 119.6565 vs 120.3966 sq ft and 49.8547 vs 49.9046 ft. The 47 page proposals include non-room linework. Guided values were 120.5162 sq ft and 49.9055 ft.
- Oakville external-14 p12, A.303A. The guided 1B+D trapezoidal envelope below the balcony returned 522.4262 vs 511.3176 sq ft (+2.17%). The printed 1:200 scale on a 36-inch sheet and a straight-line approximation across a short jog limit the reference. It is not a finished room takeoff.
- Opening regressions retained 77 schedule matches and 25 of 25 tagged locations across Salinas and Ventura. Six locations still need a wall or span check. No new held-out accuracy claim.

Next priority is height resolution across sheets. Curved ceiling geometry, other oblique orientations in full-page detection, clipped voids and automatic stair and shaft interpretation remain open. No whole-job accuracy or production-readiness claim.

- [x] Recreate a659c88 Preview E by extracting the foundation archive and overlaying preview/0.2.0. Keep this path for backward compatibility with checkout scripts. The Results directory inherited from the foundation is historical and excluded from new distributions.
- [x] Build with SDK 10.0.405 and locked restore. Baseline on Debian x64 passed 135 checks, guided tests, six automatic floor scans and 77 schedule checks. Prior dedicated Windows run 49639082821 succeeded. The repository also has an unrelated Windows job.
- [x] Add schedule tag projection, swing evidence, editable thresholds and return area. Local build and 144 checks passed. All three drawing suites passed. Schedule row accuracy does not establish placement accuracy.
- [x] 0.2.1 Add reviewable opening locations and run tagged placement comparisons. See current results below.
- [ ] Expand specialty symbol and sill validation, correct missed placements on separate development fixtures and complete interactive Windows testing.
- [x] 0.2.2 Expand entry repair, angled geometry, curve measurement and overlap checks. See current results above.
- [ ] 0.2.3 Resolve heights and ceiling geometry across pages. Flat projections can understate slope.
- [ ] 0.2.4 Link specifications and wall faces without assuming compliance.
- [ ] 0.2.5 Optimize constrained layouts and accessories. Area rounding and pooled offcuts cannot guarantee feasible cuts.
- [ ] 0.2.6 Extend Level 4 pricing to individual finishing operations.
- [ ] 0.2.7 Expand public drawings, reserve independent cases and measure error.
- [ ] 0.2.8 Review overlays, undo, navigation and correction.
- [ ] 0.2.9 Integrate estimating, pricing and draft documents. Legal review pending.
- [ ] 0.3.0 Validate complete workflow, package and publish.

## 0.2.1 opening inventory

The current build passed 201 local checks. Windows outcomes are recorded separately in Windows-Validation-Results.txt. Earlier sections describing intermediate counts are historical. The reserved result falls short of the 98% identification target. The tests use residential plans and cover tagged instances only.

After the build, run Checks.dll with one flag and its matching PDF path. Use --salinas for external-31.pdf, --ventura for external-09.pdf and --reserved for external-02.pdf. Each command verifies SHA-256 before measuring. The first two are regression cases used to improve recognition. The third reports all misses without imposing a passing score. Its rotation prompted a schedule fallback tested with a rotated copy of external-09. Its placement results were withheld until the detector was frozen. These drawings share conventions and do not demonstrate general performance.

References were marked visually on page crops before scoring. A match consumes one suggestion with the same tag within nine inches of a reference centre. A correct location can still lack a usable wall. Of 25 matched development locations six require partition or span review. On the reserved plan four missed centres were B, C twice and door 3. One proposal had no matching reference. No manual corrections are included. Compare Opening-Benchmark.csv and the reference arrays in Checks. The seven remaining holdouts include this scored drawing. Do not tune against them.

## Reproduction

From the reconstructed source directory run dotnet build -c Release -m:1 -p:RestoreLockedMode=true. Run dotnet Checks/bin/Release/net10.0/Checks.dll alone and again with each of --field, --scan and --schedules followed by the external drawing folder. See FIELD-CHECKS.md, BUILDING-SCAN.md and SCHEDULES.md.

## Opening placement field work

The dedicated Windows job 49658698193 passed on dd6c05f. The separate repository-wide Windows workflow failed as it also did on the baseline. No unrelated product files changed.

Run --placements with the original drawing directory after checking the manifest hashes. On seven development floor views with ¼-inch scale, the initial gap-only matcher proposed 12 schedule links. Projecting nearby exterior window marks onto unambiguous wall faces increased the total to 79, including five strong links. The rest require review. These are proposal counts, including opposite faces. On Moreno Valley plan 3 page 3, nine manually marked windows matched by tag and location within 9 inches with zero extra window proposals. This case informed tuning. Door detection remains incomplete, including outlined marks on that page.

Run --corpus with the external folder and Blueprint-Test-Manifest.json as arguments. Download PDFs by URL using the file names in the manifest. Only the development subset is indexed. Two original holdouts now serve as regression cases. Seven remain outside placement tuning. The runner checks hash and page count, then indexes embedded text. Zero recognized rows does not imply absence of schedules. Timings include file copy and indexing. Memory is process peak through each row, not isolated per-file RAM. Only metadata and aggregate results are committed.

## Earlier geometry increment • 0.2.1 baseline

Corrected polygon containment and projected shared-wall lengths and opposite offsets along angled edges. A conservative upper-left entry detector checks an open threshold, closet return and partition ink before recomputing a six-corner outline. On BC page 61 this joined entries in two bedrooms. It also changes the middle bedroom, which lacks an independent reference. Check attached closets and missed openings manually. Other orientations, curved walls and general boundary repair remain open.

Automatic west bedroom changed from 151.96 to 170.045 sq ft against 171.596, reducing absolute relative error from 11.45% to 0.904%. Tightened the regression limit from 12% to 1%. Across ten automatic, uncorrected development comparisons, mean absolute error was 1.589 sq ft, median 1.421 and maximum 2.681. The corresponding percentage statistics were 2.180%, 1.765% and 5.928%. Three of ten fell within 1%. These residential cases are neither holdouts nor a population accuracy estimate. All 33 anchors were covered. Seven additional shapes have no exhaustive reference labels. False positive rates and actual correction rates remain unknown.

The development corpus index verified 23 additional hashes and 600 pages, yielding 71 schedule proposals and zero skipped pages. This is an ingestion test only. The nine reserved files add 193 pages. See the two observation CSVs and the manifest.

## Height and ceiling increment • 0.2.3 work in progress

Windows validation 49659516371 passed for the preceding window projection checkpoint. Indexing now exposes page-linked wall and ceiling heights (feet and inches or mm), acoustic cues and ceiling features across the package. Hover over a highlighted room height to see same-line references with matching names. Red flags competing values. Similar room names on different floors can collide. No automatic override. Confirm exposed faces and exclude suspended tile manually. Choose Board layers and enter rise per 12 to calculate surface area from horizontal projection. Trace unequal slopes separately. Section interpretation, variable-height walls and automatic pitch remain open.

## Specification increment • 0.2.4 work in progress

Filter assembly references in Scan building. The same-line text reader records product vocabulary, imperial and metric thicknesses, layer counts, assembly marks and UL or ULC identifiers with source page and original text. Review competing descriptions and missing data manually. Save the verified reference in Board layers and select each layer independently. Listings are unverified text. No regulatory compliance inference. Split text and image-only specifications need manual review. Complete build and 156 checks passed locally, with existing field, scan and schedule suites.

## Material increment • 0.2.5 work in progress

The geometry and height builds passed dedicated Windows jobs 49659868567 and 49660151947. Re-indexed all 600 development pages after adding specification search.

Open the wall layout comparison and choose Rank available sheet sizes. Select only approved equivalent products. Set the objective, permitted direction, stud spacing, site length limit and per-sheet and per-foot costs. Rankings include waste allowance, rectangular segment seams and repeated end-cut reuse within one layer. Costs exclude openings and additional labour beyond entered rates. This preliminary comparison leaves the order unchanged. Staggering, intersections, manufacturer-specific restrictions and mixed-size packing need review.

Production settings now expose specialty consumables by editable area coverage. The supplier CSV includes fractional and rounded package counts. Coverage is an allowance, not measured linear quantities. Full local build and 160 checks passed.

## Finishing increment • 0.2.6 work in progress

The specification checkpoint passed Windows job 49660440585. Local 167-check suite passes with the finishing worksheet. Open Labour, supplies and schedule → Compare finishing Levels 0–5. Edit rates and starting levels. Calculate, keep settings and apply the parent dialog. Labour and material allowances are separate. The Level 4 scenario initially uses the current contractor rate on exposed faces. Other prices need entries. Operations report crew hours only for supplied rates. The comparison does not alter quote pricing.

Joint estimates cover rectangular gross wall segments in the fewer-sheet orientation. They exclude ceiling seams, partial courses around openings, unmatched ceiling outlines and open-run corners. Check field cuts, edge types, bead applicability and return depths. Fastener counts use board area. Finishing covers exposed surfaces only.

## Review increment • 0.2.7 and 0.2.8 work in progress

Material checkpoint passed Windows job 49660643159. The local review build passed 170 checks, including undo, redo and a revision barrier. The prior validation increment covers 42 PDFs with independent validation still pending.

Review queue groups missing assembly references, uncertain/manual measurements, scanned measurements and individually checked traces. Locate takes you to the selected page and quantity. Toggle wall, ceiling and opening visibility. Use Review trace to record a measurement check. Green never certifies the whole project. Ctrl+Z and Ctrl+Y apply to saved edits in the open drawing, with up to 40 steps. Changing drawings or issuing documents or approvals clears edit history. Opening a different project also clears it. Keyboard shortcuts require a drawing.

## Integrated workflow increment • 0.2.9 work in progress

The package index proposes page types, building levels and printed scale references. Verify the selected view before calibration. Added separate delivery, insulation, framing, equipment, waste removal, travel and management costs to markup and margin jobs. Agreement variants are draft labels with editable scope and payment fields. They are not jurisdiction-specific templates. Qualified legal review is required. Electronic signature integration and progress invoicing remain pending. Complete local build passed 174 checks.

## Release decision

Keep the development build designation. The feature increments above are incomplete. Real placement coverage, specialty symbols, assembly assignments, general geometry and independent validation remain release blockers. No 0.3.0 package is approved by this evidence.

## Development distribution

Dedicated Windows runs 49660892287 and 49661196734 passed for finishing and review. The consolidated local application compiled without warnings or errors. 174 checks passed. Guided, scan, schedule, placement and development index runs completed. Final setup and portable smoke checks, OCR status and hashes are generated in Windows CI. Read Windows-Validation-Results.txt for the recorded outcome, including any OCR warnings. The Windows host is a GitHub runner, not the specified customer workstation.

The installer and portable application are built from the foundation plus overlay. The release source excludes legacy foundation test outputs. The historical 0.2.0 directory name is retained. Numeric milestones are development objectives. This prerelease does not assert completion of any milestone or professional takeoff accuracy.
