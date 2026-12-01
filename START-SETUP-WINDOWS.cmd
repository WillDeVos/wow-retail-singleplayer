@echo off
setlocal
REM Safe source-only planning wizard. No changes to WoW or server files.
where py >nul 2>nul
if %errorlevel% equ 0 (
    py -3 "%~dp0tools\setup_wizard.py" --interactive --browse-client
    exit /b %errorlevel%
)
where python >nul 2>nul
if %errorlevel% equ 0 (
    python "%~dp0tools\setup_wizard.py" --interactive --browse-client
    exit /b %errorlevel%
)
echo Python 3 is required for the visitor planner. Install using trusted official instructions.
echo https://www.python.org/downloads/windows/
echo Any Windows file download must use BITS. No automatic download is performed here.
exit /b 2