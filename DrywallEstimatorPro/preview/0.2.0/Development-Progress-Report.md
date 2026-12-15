# Development checklist • 15 December 2026

- [x] Recreate a659c88 Preview E by extracting the foundation archive and overlaying preview/0.2.0. Keep this path for backward compatibility with checkout scripts. The Results directory inherited from the archive is historical.
- [x] Build with SDK 10.0.405 and locked restore. Baseline on Debian x64 passed 135 checks, guided tests, six automatic floor scans and 77 schedule checks. Prior dedicated Windows run 49639082821 succeeded. The repository also has an unrelated Windows job.
- [x] Add schedule tag projection, swing evidence, editable thresholds and return area. Local build and 144 checks passed. All three drawing suites passed. Schedule row accuracy does not establish placement accuracy.
- [ ] 0.2.1 Verify actual placements, specialized door and window symbols, sill extraction, shared faces and UI. Windows CI pending.
- [ ] 0.2.2 Reconcile irregular outlines, including the 11.45% BC west bedroom shortfall. Current shared-face logic assumes axis alignment.
- [ ] 0.2.3 Resolve heights and ceiling geometry across pages. Flat projections can understate slope.
- [ ] 0.2.4 Link specifications and wall faces without assuming compliance.
- [ ] 0.2.5 Optimize constrained layouts and accessories. Area rounding and pooled offcuts cannot guarantee feasible cuts.
- [ ] 0.2.6 Extend Level 4 pricing to individual finishing operations.
- [ ] 0.2.7 Expand public drawings, reserve independent cases and measure error.
- [ ] 0.2.8 Review overlays, undo, navigation and correction.
- [ ] 0.2.9 Integrate estimating, pricing and draft documents. Legal review pending.
- [ ] 0.3.0 Validate complete workflow, package and publish.

## Reproduction

From the reconstructed source directory run dotnet build -c Release -m:1 -p:RestoreLockedMode=true. Run dotnet Checks/bin/Release/net10.0/Checks.dll alone and again with each of --field, --scan and --schedules followed by the external drawing folder. See FIELD-CHECKS.md, BUILDING-SCAN.md and SCHEDULES.md.
