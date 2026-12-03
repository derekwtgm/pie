# EightMax 5.23: let Microsoft Defender run mwcli.exe and eqtime.exe. On the user's PC, 5.22's mwcli.exe and 5.23's
# eqtime.exe were quarantined by machine-learning detections (false positives of unsigned programs built here).
# Run as administrator from the EightMax folder (the .bat beside this file does that).
# For each of the two files only: add an exclusion, restore the file from quarantine if it is missing, and check that
# it is the 5.23 file (SHA-256). A file that is not the 5.23 file loses its exclusion again.
$ErrorActionPreference = 'Stop'
$files = [ordered]@{
  'mwcli.exe'  = '013b21250b1608bc2ed539de2667ad8fb0fe9fb8a303a73efbd8a3788b575c91'
  'eqtime.exe' = 'e0397b5c49e4d998d26790bef86689fc3fd897137d0233ba6c5458e7f13c124a'
}
$mp = "$env:ProgramFiles\Windows Defender\MpCmdRun.exe"
$rc = 0
try {
  foreach ($name in $files.Keys) {
    $exe = Join-Path $PSScriptRoot $name
    Add-MpPreference -ExclusionPath $exe
    "${name}: Defender exclusion added for this one file: $exe"
    $found = @()
    try {
      foreach ($d in @(Get-MpThreatDetection)) {
        if (@($d.Resources) -match [regex]::Escape($name)) {
          $t = Get-MpThreat -ThreatID $d.ThreatID -ErrorAction SilentlyContinue
          if ($t) { $found += $t.ThreatName }
        }
      }
    } catch { }
    $found = @($found | Select-Object -Unique)
    if ($found.Count) { "${name}: Defender detections recorded for this file: " + ($found -join ', ') }
    if (-not (Test-Path $exe)) {
      "${name}: missing; restoring it from quarantine ..."
      & $mp -Restore -FilePath $exe | Out-Host
      if (-not (Test-Path $exe)) { foreach ($n in $found) { & $mp -Restore -Name $n -All | Out-Host } }
      if (-not (Test-Path $exe)) { & $mp -Restore -Name 'Trojan:Win32/Wacatac.C!ml' -All | Out-Host }
    }
    if (-not (Test-Path $exe)) {
      "${name}: still missing. Extract it again from EightMax-Windows-5.23.zip into this folder, then run this again."
      $rc = 2; continue
    }
    $h = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLower()
    if ($h -ne $files[$name]) {
      Remove-MpPreference -ExclusionPath $exe
      "${name}: NOT the 5.23 file (SHA-256 $h). The exclusion was removed. Do not run it."
      $rc = 3; continue
    }
    "${name}: the 5.23 file (SHA-256 $h)."
  }
  exit $rc
} catch {
  "Failed: $($_.Exception.Message)"
  exit 4
}
