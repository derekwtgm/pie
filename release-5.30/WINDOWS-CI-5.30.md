# EightMax 5.30 on a hosted Windows runner: NOT RUN YET

Workflow `.github/workflows/eightmax-5.30-windows.yml`. Its steps are those of 5.29:
* the validation launcher;
* `Run 5.29 three-way check on this PC.bat -Quick -Threads 2`, shipped unchanged and run with the 5.30 build;
* `Run 5.23 measurement check.bat`.

**What happened:**
* **On the push of the delivery commit** (`013c38c`), run 47900160072 ended at once with **startup_failure**. No job was
  created, and GitHub gave no reason through the API.
  * The workflow file parses as YAML.
  * It differs from the 5.29 workflow, which ran successfully this morning, only in release names and paths.
* **Started again by hand** (workflow_dispatch), run 47900203918 was accepted. It then stayed **queued with no job and
  no runner**. It was still queued, with no job, 2 hours later (19:21 to 21:22 UTC), when this file was last updated.

Both runs point to something on GitHub's side or in the account's Actions settings, not in the archive:
* a GitHub incident;
* the account's Actions minutes;
* its spending limit.

This session cannot see the account's billing settings.

**So, for 5.30:**
* **Not shown:** that the delivered archive runs on a Windows machine other than under Wine.
* **What did run:** packaging ran the Windows programs from the delivered archive under Wine 9.0 and checked them
  (VALIDATION-5.30.md, section 5; `EightMax-Windows-5.30.identity.json`).
* **What the job would add:** PowerShell itself, so the section "5.30" of `validate_windows530.ps1` has not yet run
  anywhere.
* **On your PC,** `Run 5.11 to 5.30 validation.bat` runs that section too.

If the queued run starts and finishes later, its result replaces this file in a later commit. Nothing in this file is
evidence about your PC.
