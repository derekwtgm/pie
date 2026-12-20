# Development progress • 0.1.0

11 December 2026 | Development build | Windows acceptance pending

## What was built

One unsigned, self-contained Windows x64 GUI executable, a per-user NSIS installer with uninstall support, and a portable ZIP were built from C# on Debian Linux. All 31 application and support files matched between staging, the ZIP and the extracted installer. The loader and 402 embedded files were inspected. No placeholder Windows executables were used. The WPF desktop compiled with zero errors and zero warnings. The Windows-specific paths remain unverified at runtime.

| Assignment | Implemented behaviour | Evidence and remaining work |
|---|---|---|
| 1 | Self-contained startup, single-user lock, first-run SQLite creation | Bundle inspected. First Windows launch, offline runtime extraction, install and uninstall pending |
| 2–3 | New project, business, customer, contact and address fields, search and edits | SQLite index and edits exercised. Windows forms pending |
| 4–6 | Local multipage import, page jump, previous and next, pan, wheel zoom, fit | Both pages rendered with Linux PDFium. Windows navigation and mouse input pending |
| 7–12 | Per-page two-point calibration, open or closed walls, height, one or two sides, flat ceiling polygons, attached opening sets | Geometry and rejection paths exercised with exact coordinates. Live pointing accuracy pending |
| 13–16 | Gross and net wall area, ceiling and installed area, board sizes, waste and preliminary count | Arithmetic checked for standard sizes and 54-inch board |
| 17–18 | Finishing labour, optional board supply, overhead, price by fixed rate, markup or target margin, tax, profit and crew weeks | Cost and rounding checks passed. Actual job rates remain the contractor's responsibility |
| 19 | Transactional saves, immutable original PDF, database check, backup, restore and prior copy | Save, reopen, original-byte match, rollback and changed-hash rejection exercised |
| 20 | Customer PDF for Level 4 finishing with optional board supply | Two estimates rendered. Customer totals and exclusion of tested private values checked. Windows file picker pending |

## Evidence

The 71 automated checks in Results/Checks.txt ran on .NET 10.0.16 on Linux x64. The measured process peak was 231.5 MiB over 674 ms for that small suite. Timing starts inside the runner and excludes compilation. This gives no Windows performance or large-plan guarantee. Results/Inspection.txt records packaging checks separately. The Windows workflow YAML and PowerShell syntax were parsed. No workflow or client job was run.

| Exact reference | Expected | Computed |
|---|---:|---:|
| Wall runs | 44 ft | 44 ft |
| Gross walls | 352 sq ft | 352 sq ft |
| Door deduction | 21 sq ft | 21 sq ft |
| Net walls | 331 sq ft | 331 sq ft |
| Flat ceiling | 120 sq ft | 120 sq ft |
| Installed | 451 sq ft | 451 sq ft |
| Finishing before tax | CAD 383.35 | CAD 383.35 |

Arithmetic difference was zero for these inputs. PDFium correctly located the four marked corners and the door gap on the first drawing. The example uses exact synthetic points. Independent measurement error, material error, missed elements, false detections and performance on real architectural packages have not been measured. There is no automatic recognition. The under-1% measurement target remains open.

For a separate costing test only, the runner enters $10 per sheet, $0.40 per installed sq ft internal labour, 10% overhead, 20% target margin and 5% tax. This produces $374.44 cost, $468.05 subtotal and $491.45 total. Those numbers are fictional test inputs. No supplier prices or tax advice are provided.

## Limits and outstanding defects

- Windows 11 x64 launch, DPI handling, drag and zoom behaviour, PDF drawing alignment, installer integration and removal are outstanding acceptance checks. The app and installer are unsigned. Windows may warn or block execution.
- One unlocked PDF up to 512 MiB per project. One calibrated scale per page. Decimal feet, CAD, one layer, walls and flat ceilings. No rotation controls, OCR, automatic extraction or comparison between revisions. Native PDF decoding happens locally in process. Use trusted drawings.
- The longest raster side is capped at 4,800 pixels, with a 14-million-pixel budget per render. Highly detailed pages may blur at high zoom. The original file is mapped from a temporary local copy. A PDF can require additional decoder memory and free disk space.
- Exact duplicate traces on the same page are blocked, including reversed copies. Partial overlap, slightly different points and duplicate views across pages can double-count work. A wall run's opening checks use total length, height and gross area. Verify placement on individual segments and avoid overlapping deductions.
- Saved geometry is corrected by removing and redrawing. Only wall height, faces and openings have direct edits. Openings have no drawn position. Recalibration updates all traces on a page. No per-point editing of saved shapes.
- Preliminary sheets are rounded up after waste using installed area divided by sheet area. No cut optimization, orientation, offcut reuse, assembly check or final purchase list. The selling rate covers finishing only. Board supply is optional in cost-based modes. No hanging, accessories, drying schedule or other trades.
- Customer data is project-specific. No central address book. No encryption, multi-user sync, versioned quote ledger or automated backup schedule. Backups are manual. Integrity checks detect corruption and do not authenticate a hostile replacement.
- The estimate is a one-page budget document with a limited font set. Long text may need shortening. Choose a new output filename. No contract, signature, legal approval or enforceability representation.
- No failures remained in the exercised tests. Unknown defects can remain in the unexercised Windows paths.

## Acceptance before the next milestone

1. Test both downloads on a clean Windows 11 x64 account without a separately installed .NET runtime, with the network disconnected. Verify no console window appears and inspect the first-run database.
2. Repeat the manual practice instructions at 100% and 150% display scaling. Compare calibration against the 10 ft side. Check the page while zooming and panning. Record the actual deviation.
3. Import an authorized multipage PDF. Quit and reopen. Change height, faces, deductions, board length, costs, margin and tax. Verify the exported scope, price and absence of private costs.
4. Back up, change a disposable project and restore. Repeat after uninstall and reinstall. Confirm data preservation and removal of installed shortcuts. Monitor memory and disk use with large packages before raising limits.

## Version history and roadmap

0.1.0 is the first foundation checkpoint. Resolve Windows acceptance findings before adding capabilities. No commercial validation has occurred.

| Version | Next work |
|---|---|
| 0.2.0 | Editable overlays, located openings, mixed wall assemblies, layers and material catalogue |
| 0.3.0 | Vector geometry, dimensions, rooms, candidate walls, confidence and review |
| 0.4.0 | Scanned plans, OCR and cross-referencing schedules |
| 0.5.0 | Layout optimization, buy lists, finishing supplies and supplier prices |
| 0.6.0 | Additional crews, costs, productivity, sequencing and sensitivity |
| 0.7.0 | Branded, versioned quotations and approvals |
| 0.8.0 | Alberta questionnaire, authoritative legal research, reviewed templates and change orders |
| 0.9.0 | Signatures, audit history, independent benchmarks and optimization |
| 1.0.0 | Conditional on accuracy, licensing, legal review, security, deployment and field validation |
