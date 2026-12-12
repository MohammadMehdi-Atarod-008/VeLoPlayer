@echo off
setlocal
cd /d "%~dp0"
echo.
echo ================================================
echo VeLo Player - Windows x64 Builder
echo ================================================
echo.
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Build-Windows.ps1" %*
set "BUILD_EXIT=%ERRORLEVEL%"
echo.
if not "%BUILD_EXIT%"=="0" (
  echo BUILD FAILED. Read the error above.
) else (
  echo BUILD FINISHED. Check the dist folder.
)
echo.
pause
exit /b %BUILD_EXIT%
