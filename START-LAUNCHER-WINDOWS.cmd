@echo off
setlocal
REM First-party Tk launcher; Python 3 standard library only. No game downloads.
pushd "%~dp0" || exit /b 2
where pyw >nul 2>nul
if %errorlevel% equ 0 (
    start "" pyw -3 "%~dp0Launch-WoW-Singleplayer.pyw"
    popd
    exit /b 0
)
where pythonw >nul 2>nul
if %errorlevel% equ 0 (
    start "" pythonw "%~dp0Launch-WoW-Singleplayer.pyw"
    popd
    exit /b 0
)
echo Python 3 with Tkinter is required to open this launcher.
echo Use the official Python installer for Windows; all local Windows downloads must use BITS.
echo No game files will be downloaded or changed automatically.
pause
popd
exit /b 2