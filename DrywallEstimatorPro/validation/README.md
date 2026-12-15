# Independent placement check after the development snapshot

Tested frozen application commit b4b9d2066f00289f7abd9ffc64d3c37ad865147e on 15 December 2026. This addendum follows the packaged report. One of the nine reserved sources was evaluated with no subsequent tuning. Eight remain unscored. The source is an unseen plan in a municipality with related development drawings. This is a limited layout check, not validation across unrelated project types.

## Salinas 1A

Download external-31.pdf from the [municipal plan link](https://www.salinas.gov/files/sharedassets/city/v/1/community-development/current-planning/plan-1a.pdf). Retain privately. The runner requires the exact SHA-256 in the manifest. The assessor visually transcribed widths and heights from page 9 and marked centres on page 10 before running the application. The floor view is printed at 1/4 inch per foot. The reference crop begins at (1220,50) PDF points from the upper left and is rendered at 0.68 pixels per point. No application-derived coordinates formed the reference. The alternative side entry appears in the schedule but is excluded from the instance list.

| Automatic result before corrections | Observed |
|---|---:|
| Exact page, tag, kind and dimension schedule matches | 11 / 11 |
| Extra schedule rows | 0 |
| Window centres and tags within 9 inches | 6 / 8 |
| Door centres and tags within 9 inches | 3 / 5 |
| Matched opening instances | 9 / 13 (69.23%) |
| Missing instances | 4 |
| Unmatched face proposals | 2 |
| Strong matches | 0 |
| Matched instances requiring review | 9 / 9 |

One-to-one matching consumes the closest remaining same-tag candidate within 0.75 ft. Two A windows, the closet door 4 and the water heater door 6 were missed. A missed detection receives no credit. The two unassigned proposals may include opposite faces. If scored as extras, face-proposal precision is 9/11 (81.82%). A review prompt is not necessarily a correction. No corrected test was run. Actual correction time, final quantities, wall lengths, material and labour costs remain unscored. The 98% opening objective was missed.

## Reproduce

In a disposable copy of the extracted development source, copy Salinas.cs into Checks. Insert this line immediately before the first command-line options in Checks/Program.cs.

```csharp
if(args is ["--salinas",var salinasFile]) {await Salinas.Score(salinasFile); return;}
```

Build with SDK 10.0.405 and the locked packages. Run the following from that source directory. This isolated evaluator needs no changes to the desktop or estimating libraries.

```sh
dotnet build Checks -c Release -m:1 -p:RestoreLockedMode=true
dotnet Checks/bin/Release/net10.0/Checks.dll --salinas external-31.pdf
```

See Salinas-result.txt for raw observations. Elapsed time includes copying, hash verification, page indexing and recognition. Peak working set is measured by the test process on Debian x64.
