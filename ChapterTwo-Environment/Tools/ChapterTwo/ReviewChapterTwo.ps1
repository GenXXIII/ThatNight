param([switch]$ReviewInserts)
$ErrorActionPreference = 'Stop'
$projectFolder = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$exe = Join-Path $projectFolder 'Builds\ChapterTwo\THAT NIGHT - Chapter 2.exe'
$log = Join-Path $projectFolder 'Logs\review-chapter2.log'
$capDir = Join-Path $projectFolder 'Captures\MissingCousin'
if (-not (Test-Path -LiteralPath $exe)) { throw "Missing Chapter 2 build at $exe. Run BuildChapterTwo.ps1 first." }
New-Item -ItemType Directory -Path $capDir -Force | Out-Null
$started = Get-Date

$arguments = '-batchmode -chapter2Review -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile "{0}"' -f $log
if ($ReviewInserts) { $arguments += ' -reviewInserts' }
Write-Output "Running Chapter 2 full chapter review capture..."
$process = Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($process.ExitCode -ne 0) { throw "Chapter 2 review failed (exit $($process.ExitCode)). Check $log" }
if (-not (Select-String -LiteralPath $log -Pattern 'ROOTS finished' -Quiet) -or
    (Select-String -LiteralPath $log -Pattern 'Blocked |could not inspect|Missing dialogue|interaction out of reach|Save mismatch|Failed capture|Expected immediate save page|Cancelled offering consumed|Save did not start|Offering did not release|Offering was lost|Exception:' -Quiet)) {
    throw "Story review failed. Check $log"
}
if ($ReviewInserts) {
    foreach ($name in 'ReviewDial','ReviewOffering') {
        if (-not (Select-String -LiteralPath $log -Pattern "REVIEW_INSERT $name [1-9]" -Quiet)) {
            throw "Missing review footage for $name"
        }
    }
}
$caps = Get-ChildItem -LiteralPath $capDir -Filter '*.png' | Where-Object { $_.LastWriteTime -ge $started } | Sort-Object Name
Write-Output ("Captured {0} review frames in {1}:" -f $caps.Count, $capDir)
$caps | Select-Object Name, Length | Format-Table -AutoSize
