$ErrorActionPreference = 'Stop'
$projectFolder = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$editor = @(
    'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe',
    (Join-Path $env:LOCALAPPDATA 'Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe')
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $editor) { throw 'Install Unity 6000.3.28f1 or update the editor path in Tools/ChapterTwo/BuildChapterTwo.ps1.' }

$log = Join-Path $projectFolder 'Logs/build-chapter2.log'
New-Item -ItemType Directory -Path (Join-Path $projectFolder 'Logs') -Force | Out-Null

$arguments = '-batchmode -nographics -quit -projectPath "{0}" -buildTarget StandaloneWindows64 -executeMethod ThatNight.ChapterTwo.Editor.ChapterTwoBuild.Build -logFile "{1}"' -f $projectFolder, $log
Write-Output "Building THAT NIGHT Chapter 2 via Unity batchmode..."
$process = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($process.ExitCode -ne 0) {
    Write-Error "Unity Chapter 2 build failed (exit $($process.ExitCode)). Tail of $log :"
    if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 80 }
    exit $process.ExitCode
}
$exe = Join-Path $projectFolder 'Builds/ChapterTwo/THAT NIGHT - Chapter 2.exe'
Write-Output "BUILD OK: $exe"
