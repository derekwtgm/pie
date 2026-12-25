# Drywall Estimator Pro 0.2.3.9

Development preview for Windows 11 x64 • 25 December 2026 • unsigned

**Click a printed height, bring ceiling heights to the rooms, and scan only the floor plan.** Pick height uses a height you click on the drawing for the walls and ceilings you tick, or the difference of two level marks. Auto heights brings a ceiling height from a room finish schedule or a ceiling plan to the room with the same number and name, or to the room at the same place; these rows start unticked. Of the heights from other sheets only a note that names the room together with its height (BEDROOM 2 9'-0" CLG) can start ticked: check it. Before a scan you can drag a frame around each floor plan. In the scan review you can go back to a page, and Esc, Cancel and the X ask before reviewed pages are lost. More doubtful outlines are marked, also some that are right. In the test the new bathroom warnings found nothing that 0.2.3.8 had missed.

The app was tested once on 35 projects it had never seen. 29 of 165 rooms with a printed ceiling height got it (0.2.3.8: 16), 3 got a wrong one, and most of the new ones were for tile ceilings. 61 of 71 clicks on a ceiling height filled in the right one. No full wall height was in the test. Room outlines did not improve: Find room was within 10% of the area on 62 of 87 rooms, as before, and Scan building on 52 (51). 8 of 33 bathrooms were cut off, 2 of them with no warning. After the test eight things were changed, among them how Pick height reads fractions. The figures are from before that. Check every room and every height against the drawing.

**From 0.2.3.8.** Scan building uses the outline of Find room where that one has nothing to warn about, and adds rooms the scan missed (you tick each of those yourself). It lists some of the room names that no outline holds. The select button no longer takes title block boxes at the right or lower edge of a sheet with a drawn frame. On plans with drawn lines and text, Find room no longer stops at a dimension line whose printed size is true at the page scale, or at most coloured mark-ups (navy and dark red still count as black). Auto heights offers GWB heights on ceiling plans and no longer offers a height whose note says it is the peak or ridge of a ceiling. Ceilings of 7'-0" or less start unticked, and so do heights with no finish where the same page names acoustic tile, or other pages do in three places or more.

**From 0.2.3.7.** 0.2.3.7 added Floor heights: type the wall and ceiling height of a drawing page once, and see the effect on area, sheets and price before you apply it. Find room compares several readings of a room and warns when it cannot settle which is right. No warning does not mean that they agreed. The manual was compared with the app, and 78 places that did not match were corrected.

**From 0.2.3.6.** 0.2.3.6 marked doubtful outlines in Scan building and asked for a tick on each one before it could be saved. Auto heights read tags on ceiling plans and no longer took a dimension lettered as a window, door or guard for a wall height.

**From 0.2.3.5.** 0.2.3.5 gave Find room the drawing scale. A doubtful outline comes with a red warning and a box you must tick before saving. It also reads more level markers, including values printed in feet and metres together.

**From 0.2.3.4.** 0.2.3.4 read ceiling tags marked +/-, stopped mistaking a metric set for an imperial one because of its door sizes, kept thin walls in Scan building and looked past furniture in Find room.

**From 0.2.3.3.** 0.2.3.3 added a 3D model of each page whose areas are checked against the estimate, a review dashboard that shows what a corrected height would do to area, sheets and price, a project hierarchy (project, building, floor, suite, room, wall, face, layer and opening), vertical dimension lines on sections and elevations, OCR correction suggestions that you confirm, and an in-app Run Performance Test. Read Release/Known-Limitations.md before using the quantities: most heights on a new drawing set are still not found automatically.

**Source.** DrywallEstimatorPro/source in the Git branch is the complete source tree: open DrywallPro.slnx or run `dotnet build -c Release` there. It is checked file by file on every Windows build against the older reconstruction (DrywallEstimatorPro/releases/0.1.0/DrywallEstimatorPro-0.1.0-Source.zip with DrywallEstimatorPro/preview/0.2.0 copied over it), which is kept until the new tree has been verified for a full release. The source ZIP contains the same tree. The dedicated CI workflow is .github/workflows/drywall-preview.yml at the repository root.

Start with Start-Here.txt. The installer and portable ZIP are separate prerelease assets. Read Release/Known-Limitations.md and the User Manual in the Release folder before use. The files Known-Limitations.md and CHANGELOG.md beside this one are from 0.2.3.1; the current ones are in Release. This archive contains the complete project sources, build definitions, test fixtures and release evidence. No Git hosting is required to use the desktop app.

## Move a saved point

Select a wall or ceiling from This page, click Move point, then click a marker on the trace.
Click the new location to save, or press Esc to cancel. Zoom in to separate nearby points.
The estimate updates after a valid move. Closed walls stay closed and existing opening deductions
stay attached to the wall. If the edit fails validation, choose a different location or press Esc.

## Position an opening

Select a wall and choose + Opening. S1 starts at the first traced point. Each label sits
near the start of its segment. Select the segment, enter the distance to the near edge
and the sill height in feet, and save. Purple lines show the opening spans. To reposition,
remove the old deduction through Edit before adding its replacement. Older and grouped
deductions remain unplaced and require manual overlap checks. Offsets stay fixed in feet
when points move or the scale changes. Check placement after edits.

## Current preview

See FIELD-CHECKS.md for the guided room benchmark and reference PDF locations.

Start-Here.txt describes layered assemblies, catalogue, costing, scheduling, drawing assistance and draft revisions.
Project JSON adds optional fields with defaults. Older applications can discard new data. Back up before upgrading.
The inherited foundation report and any historical Results directory describe the original release only. See the Windows run for current test results.

Remaining release work includes independent field benchmarks, more reliable schedule matching, more reliable recognition of nonrectangular rooms,
whole-job cut planning, legal review of Alberta templates, verified electronic signatures, accessibility and high-DPI checks,
long-duration and large-plan testing, and installer signing. Windows OCR depends on local language support and policy.
Approval entries record external evidence hashes. They do not authenticate signers or prevent database edits.

## Project structure

- Engine contains geometry, page scale, wall and ceiling traces, openings, crew profile, sheet allowance and monetary calculations. No Windows or storage references.
- Infrastructure owns SQLite persistence, backup and recovery, PDFium rendering, font resources and PDFsharp documents.
- Desktop is the WPF application. Main.xaml and its partial classes separate shell, dialogs and tracing. The executable embeds the practice drawing. The normal launch path has no web client, remote accounts or cloud transfers.
- Checks is a console test runner for developers. It uses the same engine, PDF and SQLite implementation as Desktop. The process exits unsuccessfully on any failed assertion.
- Samples contains the synthetic PDF and a sample customer estimate. The example's explicit 0% tax is a test input. New projects start with unknown tax and unknown internal expenses.
- The assembled source archive omits legacy Results. Current Windows checks and package checksums are produced under out.
- Packaging and .github/workflows contain automated Windows build and test definitions. Licenses contains the dependency inventory and redistribution notices.
- See PROGRESS.md for the feature ledger, limitations and release gates.

## Build on Windows

Only developers need the following build tools. Use Windows x64 with .NET SDK 10.0.405, PowerShell 7, NuGet access and NSIS 3.11. Use a clean source folder. The app itself is published with its own runtime. Neither Visual Studio nor a signing certificate is required to build the unsigned test packages.

Run from the extracted source root in PowerShell.

```powershell
./Packaging/Build.ps1
```

The script uses the SDK in global.json and restores packages from lock files. It runs the cross-platform checks, publishes a self-contained GUI bundle, creates the portable ZIP and NSIS setup, expands the ZIP, runs an isolated WPF smoke test and records checksums under out. Move any prior out folder aside before repeating. For installer testing in a disposable Windows environment use the -VerifyInstall switch. This creates shortcuts and a per-user installation and invokes the uninstaller. Do not run this switch on a contractor's workstation with existing installs or shortcuts.

For this repository run **Drywall preview Windows validation** from Actions. A successful job publishes the new ZIP, installer and Windows log to that run. Hosted runner smoke tests supplement clean Windows 11 testing.

## Independent developer checks

```text
dotnet restore DrywallPro.slnx --locked-mode -m:1
dotnet build Checks -c Release --no-restore -m:1
dotnet Checks/bin/Release/net10.0/Checks.dll
dotnet build Desktop -c Release --no-restore -m:1
dotnet publish Desktop -c Release --no-restore -m:1 -o out/portable -p:DebugType=None
```

The independent checks also run on Linux x64 with the SDK. Optionally add --sample to the Checks invocation from the root to regenerate the fixtures and test estimate. PDF IDs, dates and test project IDs can change. Publish again after updating the embedded fixture. To cross-package, copy Start-Here.txt, Samples/Practice.pdf, the User Manual PDF and Known-Limitations.md from Release, and the entire Licenses directory beside the executable, write SHA256SUMS.txt for those files, zip the folder contents and run makensis Packaging/Setup.nsi. Update RemoveNotices.nsh if the notice inventory changes.

The packaged executable's --smoke option is for CI. It creates an isolated temporary database, shows the WPF window, imports the worked fixture, checks page 1, saves, reopens, renders page 2, verifies the selected ceiling and exports an estimate. It exits with code 0 on success or 1 on failure. Check the temporary folder for DrywallEstimatorPro-smoke.log on failure. No real projects are opened by that option.

Packaging/MouseTrial.ps1 uses the frame window, the scan review and Pick height with a real mouse pointer and real keys, in a temporary copy of the source. It runs at every Windows validation, and once more with -Broken in a copy where clicks get lost, which the steps must notice. Run it yourself only on Windows with a desktop session, and do not touch the mouse meanwhile. It is not part of the app.

## Continuation

Retain this entire archive and the published package checksums. Schema user_version 3 stores per-project JSON and immutable PDF bytes in separate SQLite tables. Run the current checks before modifying either schema or pricing. Add an explicit migration with rollback tests before changing persisted records. Keep v0.1.0 backups as compatibility fixtures after obtaining permission for any customer data.

Scan building • Calibrate each floor plan, choose Scan building and verify each proposed room and opening before saving. See BUILDING-SCAN.md for limitations and test results.

See [opening schedules and field checks](SCHEDULES.md) for the schedule baseline.
