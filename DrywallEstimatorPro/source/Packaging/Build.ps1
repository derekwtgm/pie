# Developer build. Run from a clean source checkout with the SDK and NSIS.
param([switch]$VerifyInstall)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
function Confirm-ExitCode {
    if ($LASTEXITCODE -ne 0) { throw "Build tool failed with code $LASTEXITCODE" }
}
function Invoke-CheckedProcess([string]$Path, [string]$Arguments) {
    Remove-Item "$env:TEMP\DrywallEstimatorPro-steps.log" -ErrorAction SilentlyContinue
    $process = Start-Process -FilePath $Path -ArgumentList $Arguments -PassThru
    if (!$process.WaitForExit(300000)) { $process.Kill(); Get-Content "$env:TEMP\DrywallEstimatorPro-steps.log" -ErrorAction SilentlyContinue; throw "Timeout in $Path" }
    if ($process.ExitCode -ne 0) {
        Get-Content "$env:TEMP\DrywallEstimatorPro-steps.log" -ErrorAction SilentlyContinue
        Get-Content "$env:TEMP\DrywallEstimatorPro-smoke.log" -ErrorAction SilentlyContinue
        throw "$Path returned $($process.ExitCode)"
    }
}
function Write-FileHashes([string]$Dir, [string[]]$Files) {
    $prefix = (Get-Item $Dir).FullName + '\'
    $Files | Sort-Object | ForEach-Object {
        $item = Get-Item -LiteralPath $_
        (Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash.ToLower() + '  ' + $item.FullName.Substring($prefix.Length).Replace('\','/')
    } | Set-Content "$Dir\SHA256SUMS.txt" -Encoding ascii
}
if (Test-Path out) { throw 'Use a clean checkout or move the previous out folder first.' }
$nsis = "${env:ProgramFiles(x86)}\NSIS\makensis.exe"
if (!(Test-Path $nsis)) { $nsis = (Get-Command makensis.exe).Source }
$dir = Join-Path $PWD 'out'
$folder = Join-Path $dir 'portable'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
dotnet restore DrywallPro.slnx --locked-mode -m:1
Confirm-ExitCode
dotnet build Checks -c Release --no-restore -m:1
Confirm-ExitCode
dotnet Checks/bin/Release/net10.0/Checks.dll | Tee-Object -FilePath "$dir\Windows-tests.txt"
Confirm-ExitCode
dotnet publish Desktop -c Release -m:1 --no-restore -o $folder -p:DebugType=None
Confirm-ExitCode
Copy-Item -Path 'Start-Here.txt','Samples\Practice.pdf','Licenses' -Destination $folder -Recurse
foreach ($doc in 'Release\DrywallEstimatorPro-0.2.3.9-UserManual.pdf','Release\Known-Limitations.md') {
    if (Test-Path $doc) { Copy-Item -Path $doc -Destination $folder } else { Write-Warning "Not yet written: $doc" }
}
Write-FileHashes $folder ((Get-ChildItem $folder -Recurse -File).FullName)
$zip = Join-Path $dir 'DrywallEstimatorPro-0.2.3.9-Portable.zip'
Compress-Archive -Path "$folder\*" -DestinationPath $zip
& $nsis 'Packaging\Setup.nsi'
Confirm-ExitCode
$setup = Join-Path $dir 'DrywallEstimatorPro-0.2.3.9-Setup.exe'
$check = Join-Path $dir 'expanded'
Expand-Archive $zip $check
Invoke-CheckedProcess "$check\DrywallEstimatorPro.exe" '--smoke'
Get-Content "$env:TEMP\DrywallEstimatorPro-ocr.log" | Tee-Object -FilePath "$dir\Windows-tests.txt" -Append
'PASS  extracted portable app' | Add-Content "$dir\Windows-tests.txt"
if ($VerifyInstall) {
    $installed = Join-Path $env:LOCALAPPDATA 'Programs\DrywallEstimatorPro'
    if (Test-Path $installed) { throw 'Refusing to overwrite an existing installation in CI.' }
    Invoke-CheckedProcess $setup '/S'
    $exe = Join-Path $installed 'DrywallEstimatorPro.exe'
    if ((Get-FileHash $exe).Hash -ne (Get-FileHash "$folder\DrywallEstimatorPro.exe").Hash) { throw 'Installed hash mismatch' }
    Invoke-CheckedProcess $exe '--smoke'
    'PASS  installed app' | Add-Content "$dir\Windows-tests.txt"
    Invoke-CheckedProcess "$installed\Uninstall.exe" '/S'
    for ($i=0; $i -lt 30 -and (Test-Path $exe); $i++) { Start-Sleep -Seconds 1 }
    if (Test-Path $exe) { throw 'The uninstaller left the application behind.' }
    'PASS  uninstall removed executable' | Add-Content "$dir\Windows-tests.txt"
}
Write-FileHashes $dir @($setup, $zip, "$dir\Windows-tests.txt")
