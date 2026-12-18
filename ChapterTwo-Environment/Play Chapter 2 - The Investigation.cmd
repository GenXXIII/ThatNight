@echo off
cd /d "%~dp0"
if exist "Builds\ChapterTwo\THAT NIGHT - Chapter 2.exe" (
    start "THAT NIGHT - Chapter 2: The Investigation" "Builds\ChapterTwo\THAT NIGHT - Chapter 2.exe"
) else (
    echo Build not found at Builds\ChapterTwo\THAT NIGHT - Chapter 2.exe
    echo Run Tools\ChapterTwo\BuildChapterTwo.ps1 first.
    pause
)
