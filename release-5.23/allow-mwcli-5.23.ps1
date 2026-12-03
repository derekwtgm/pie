# EightMax 5.23: let Microsoft Defender run mwcli.exe if it is flagged (5.22's was: Trojan:Win32/Wacatac.C!ml, a
# machine-learning detection). Run as administrator from the EightMax folder (the .bat beside this file does that).
# It excludes this one file only, restores it from quarantine if needed, and checks that it is the 5.23 file.
$ErrorActionPreference = 'Stop'
$expected = '013b21250b1608bc2ed539de2667ad8fb0fe9fb8a303a73efbd8a3788b575c91'
$exe = Join-Path $PSScriptRoot 'mwcli.exe'
$mp = "$env:ProgramFiles\Windows Defender\MpCmdRun.exe"
try {
  Add-MpPreference -ExclusionPath $exe
  "Defender exclusion added for this one file: $exe"
  if (-not (Test-Path $exe)) {
    "mwcli.exe is missing; restoring it from quarantine ..."
    & $mp -Restore -FilePath $exe | Out-Host
  }
  if (-not (Test-Path $exe)) {
    & $mp -Restore -Name 'Trojan:Win32/Wacatac.C!ml' -All | Out-Host
  }
  if (-not (Test-Path $exe)) {
    "mwcli.exe is still missing. Extract it again from EightMax-Windows-5.23.zip into this folder, then run this again."
    exit 2
  }
  $h = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLower()
  if ($h -ne $expected) {
    Remove-MpPreference -ExclusionPath $exe
    "mwcli.exe is NOT the 5.23 file (SHA-256 $h). The exclusion was removed. Do not run it."
    exit 3
  }
  "mwcli.exe is the 5.23 file (SHA-256 $h)."
  exit 0
} catch {
  "Failed: $($_.Exception.Message)"
  exit 4
}
