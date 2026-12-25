# The frame window, the scan review and Pick height used with a real mouse pointer and real keys, in a copy of the source that is thrown away afterwards.
# With -Broken the list of this copy may scroll while the mouse button is down, as in 0.2.3.7. Clicks are lost then, and the steps must notice it.
# For Windows with a desktop session. Do not touch the mouse or the keyboard while it runs. Nothing of this is in the app itself.
param([string]$Work, [switch]$Broken)
$ErrorActionPreference = 'Stop'
if (!$Work) { $Work = Join-Path ([IO.Path]::GetTempPath()) $(if ($Broken) { 'dep-mouse-trial-broken' } else { 'dep-mouse-trial' }) }
$root = Split-Path $PSScriptRoot -Parent
if (Test-Path $Work) { throw "Move the previous folder $Work first." }
New-Item -ItemType Directory -Path $Work | Out-Null
foreach ($item in 'Desktop','Engine','Infrastructure','Samples','Directory.Build.props','global.json') { Copy-Item "$root/$item" $Work -Recurse }
foreach ($item in 'Desktop','Engine','Infrastructure') { Remove-Item "$Work/$item/bin","$Work/$item/obj" -Recurse -Force -ErrorAction SilentlyContinue }
Copy-Item "$PSScriptRoot/MouseTrial.cs" "$Work/Desktop"
function Set-Line([string]$File, [string]$Old, [string]$New) {
    $text = [IO.File]::ReadAllText($File)
    if ($text.Length - $text.Replace($Old, '').Length -ne $Old.Length) { throw "The trial does not fit the code: $Old" }
    [IO.File]::WriteAllText($File, $text.Replace($Old, $New))
}
# The automatic test of the app stops where the trial has ended.
$next = '        SmokeFloorHeights();'
Set-Line "$Work/Desktop/Main.xaml.cs" $next "        if (await MouseTrial()) return;`n$next"
if ($Broken) { Set-Line "$Work/Desktop/Building.cs" 'both.RequestBringIntoView += (_, e) => e.Handled = System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Pressed;' '' }
dotnet build "$Work/Desktop" -c Release -m:1 -p:RestoreLockedMode=true -v:q -nologo | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'The copy does not build.' }
$log = Join-Path $env:TEMP 'DrywallEstimatorPro-smoke.log'; $steps = Join-Path $env:TEMP 'mouse-trial.txt'
Remove-Item $log, $steps -ErrorAction SilentlyContinue
$exe = Get-ChildItem "$Work/Desktop/bin/Release" -Recurse -Filter DrywallEstimatorPro.exe | Select-Object -First 1
$process = Start-Process -FilePath $exe.FullName -ArgumentList '--smoke' -PassThru
$ended = $process.WaitForExit(420000)
if (!$ended) { $process.Kill(); $process.WaitForExit() }
$lines = if (Test-Path $steps) { @(Get-Content $steps) } else { @() }
$frames = @($lines | Where-Object { $_ -like "*`tframe: *" }); $picks = @($lines | Where-Object { $_ -like "*`tpick: *" })
$name = if ($Broken) { 'BROKEN' } else { 'MOUSE' }
$lines | ForEach-Object { "$name`t$_" }
$failed = @($lines | Where-Object { $_ -notlike "OK`t*" })
if (!$ended) { throw 'The mouse trial did not end within 7 minutes.' }
# No steps, or too few, must never count as a pass.
$kinds = 'tick: a click sets it','tick: a double click sets it and takes it back','tick: two clicks set it and take it back','red line: a click sets it','red line: a double click sets it and takes it back','red line: two clicks set it and take it back','Gaps: a click opens the window'
if ($lines.Count -lt 112 -or $lines -like "BAD`tthe *") { throw "The mouse trial is not complete: $($lines.Count) steps. $(if (Test-Path $log) { Get-Content $log -TotalCount 1 })" }
if ($frames.Count -ne 5 -or $frames -like "BAD`t*") { throw "The frame window failed with a real mouse: $($frames -join ' / ')" }
if ($picks.Count -ne 7 -or $picks -like "BAD`t*") { throw "Pick height failed with a real mouse: $($picks -join ' / ')" }
# Only in a row that is cut off at the edge of the list can a click get lost, so every kind of click must have been tried in one.
foreach ($what in $kinds) { if (!($lines -like "*`t$what`t*cut off*")) { throw "No row that is cut off was tried: $what" } }
if ($Broken) {
    foreach ($what in $kinds) {
        if (!($failed -like "BAD`t$what`t*")) { throw "The mouse trial did not notice the lost clicks: $what" }
    }
    "$name`tPASS`tclicks are lost in this copy, and $($failed.Count) of $($lines.Count) steps noticed it"
} else {
    if ($process.ExitCode -ne 0 -or $failed.Count -gt 0) { throw "The mouse trial failed: $(if (Test-Path $log) { Get-Content $log -TotalCount 1 })" }
    "$name`tPASS`t$($lines.Count) steps with a real mouse pointer and real keys, 0 failed"
}
Remove-Item $Work -Recurse -Force -ErrorAction SilentlyContinue
