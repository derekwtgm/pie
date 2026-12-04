# Reporting the Defender false positive to Microsoft

Defender quarantined `mwcli.exe` of 5.22 and `eqtime.exe` of 5.23 on your PC. These are detections of unsigned
programs by Defender's machine-learning rules, not a signature for anything in the code. Microsoft takes reports of
wrongly detected files through its file-submission page. A report covers the exact file you send (its hash), so a new
build can be flagged again; only code signing would avoid that, and the programs are not signed.

## Steps (about 10 minutes)

1. **Get the detection name.** Windows Security, Virus & threat protection, Protection history. Open the entry for the
   EightMax program and write down the line "Detected:" (for example `Trojan:Win32/Wacatac...`) and the file path.
2. **Get the security intelligence version.** Windows Security, Settings, About: "Security intelligence version". Or in
   PowerShell: `Get-MpComputerStatus | Select AntivirusSignatureVersion`.
3. **Have the file.** If Defender removed it, take it again from the release ZIP (extract only that file into a folder
   you add to the exclusions, or run `Allow EightMax programs in Defender.bat`, which restores it). Check it: the
   SHA-256 must be the one in `SHA256SUMS.txt` (PowerShell: `Get-FileHash .\mwcli.exe`).
4. **Open the submission page:** <https://www.microsoft.com/en-us/wdsi/filesubmission>. Choose **Home customer** (you
   can submit without signing in; signing in lets you follow the result).
5. **Fill in the form:**
   * Product: **Microsoft Defender Antivirus (Windows 10/11)**.
   * File: upload the program (each program at most 500 MB; these are 3 to 7 MB). Upload one file per submission.
   * "What do you believe this file is?": **Incorrectly detected as malware/malicious**.
   * Detection name: from step 1. Definition version: from step 2.
   * Comment, for example: *"Open-source offline poker solver (EightMax 5.25, build <build>), built with MinGW-w64
     GCC 13 from the source in the release archive; not signed. SHA-256 <hash> as published in SHA256SUMS.txt."*
6. **Submit** and keep the submission ID. Microsoft's analysts review the submission; Microsoft does not promise a
   time for a home submission. You get the verdict on the page (and by e-mail if you
   signed in).
7. **After a "not malware" verdict**, refresh Defender's definitions so the change reaches your PC (PowerShell as
   administrator):
   ```
   & "$env:ProgramFiles\Windows Defender\MpCmdRun.exe" -RemoveDefinitions -DynamicSignatures
   & "$env:ProgramFiles\Windows Defender\MpCmdRun.exe" -SignatureUpdate
   ```
   Then remove the exclusion again if you want Defender to scan the program normally.

## What this does not do

It does not stop Defender flagging the next build (a new file). Until then, `Allow EightMax programs in
Defender.bat` remains the way to run the validation: it adds an exclusion only for files whose SHA-256 matches
`SHA256SUMS.txt` of the release.

Nothing in these steps was tested by me against Microsoft's page; it describes the page as Microsoft documents it.
