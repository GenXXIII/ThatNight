@echo off
cd /d "%~dp0"
if exist "ChapterTwo-Environment\Builds\ChapterTwo\THAT NIGHT - Chapter 2.exe" (
    start "THAT NIGHT - Chapter 2: The Investigation" "ChapterTwo-Environment\Builds\ChapterTwo\THAT NIGHT - Chapter 2.exe"
) else (
    echo Build not found at ChapterTwo-Environment\Builds\ChapterTwo\THAT NIGHT - Chapter 2.exe
    echo Run ChapterTwo-Environment\Tools\ChapterTwo\BuildChapterTwo.ps1 first.
    pause
)
