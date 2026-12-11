@echo off
setlocal
set "PROJECT=%~dp0"

where unity >nul 2>nul
if not errorlevel 1 (
    unity open "%PROJECT%"
    exit /b %errorlevel%
)

set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe"
if exist "%EDITOR%" (
    start "Unity Chapter One" "%EDITOR%" -projectPath "%PROJECT%"
    exit /b 0
)

echo Unity 6000.3.28f1 was not found. Open Unity Hub and add this folder:
echo %PROJECT%
pause
exit /b 1
