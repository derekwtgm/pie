# The scan review used with a real mouse pointer and real keys, in a copy of the source that is thrown away afterwards.
# For Windows with a desktop session. Do not touch the mouse or the keyboard while it runs. Nothing of this is in the app itself.
param([string]$Work = (Join-Path ([IO.Path]::GetTempPath()) 'dep-mouse-trial'))
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (Test-Path $Work) { throw "Move the previous folder $Work first." }
New-Item -ItemType Directory -Path $Work | Out-Null
foreach ($item in 'Desktop','Engine','Infrastructure','Samples','Directory.Build.props','global.json') { Copy-Item "$root/$item" $Work -Recurse }
foreach ($item in 'Desktop','Engine','Infrastructure') { Remove-Item "$Work/$item/bin","$Work/$item/obj" -Recurse -Force -ErrorAction SilentlyContinue }
Copy-Item "$PSScriptRoot/MouseTrial.cs" "$Work/Desktop"
# The automatic test of the app stops where the trial has ended.
$main = "$Work/Desktop/Main.xaml.cs"; $next = '        SmokeFloorHeights();'
$text = [IO.File]::ReadAllText($main)
if ($text.Length - $text.Replace($next, '').Length -ne $next.Length) { throw 'The trial does not fit the code.' }
[IO.File]::WriteAllText($main, $text.Replace($next, "        if (MouseTrial()) return;`n$next"))
dotnet build "$Work/Desktop" -c Release -m:1 -p:RestoreLockedMode=true -v:q -nologo | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'The copy does not build.' }
$log = Join-Path $env:TEMP 'DrywallEstimatorPro-smoke.log'; $steps = Join-Path $env:TEMP 'mouse-trial.txt'
Remove-Item $log, $steps -ErrorAction SilentlyContinue
$exe = Get-ChildItem "$Work/Desktop/bin/Release" -Recurse -Filter DrywallEstimatorPro.exe | Select-Object -First 1
$process = Start-Process -FilePath $exe.FullName -ArgumentList '--smoke' -PassThru
$ended = $process.WaitForExit(420000)
if (!$ended) { $process.Kill(); $process.WaitForExit() }
$lines = if (Test-Path $steps) { @(Get-Content $steps) } else { @() }
$lines | ForEach-Object { "MOUSE`t$_" }
$bad = @($lines | Where-Object { $_ -notlike "OK`t*" }).Count
if (!$ended) { throw 'The mouse trial did not end within 7 minutes.' }
if ($process.ExitCode -ne 0) { throw "The mouse trial failed: $(if (Test-Path $log) { Get-Content $log -TotalCount 1 })" }
# No steps, or a failed one, must never count as a pass.
if ($lines.Count -lt 100 -or $bad -gt 0) { throw "The mouse trial is not complete: $($lines.Count) steps, $bad failed." }
"MOUSE`tPASS`t$($lines.Count) steps with a real mouse pointer and real keys, 0 failed"
Remove-Item $Work -Recurse -Force
