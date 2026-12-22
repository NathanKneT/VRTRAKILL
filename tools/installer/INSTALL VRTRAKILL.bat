@echo off
rem Installs VRTRAKILL into the ULTRAKILL game folder: finds the game through Steam, copies the mod, keeps your settings.
rem The steps are in VRTRAKILL-install.ps1 next to this file (plain text, open it to read what it does).
rem Started from inside the zip, Windows extracts this file alone, without the script it needs.
if not exist "%~dp0VRTRAKILL-install.ps1" (
  echo Extract the whole zip first, then double-click this file in the extracted folder.
  pause
  exit /b 1
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0VRTRAKILL-install.ps1" %*
