@echo off
rem Removes VRTRAKILL from the ULTRAKILL game folder (asks first). It puts back the game's original globalgamemanagers
rem and removes BepInEx only when no other mod uses it. The steps are in VRTRAKILL-install.ps1 next to this file.
rem Started from inside the zip, Windows extracts this file alone, without the script it needs.
if not exist "%~dp0VRTRAKILL-install.ps1" (
  echo Extract the whole zip first, then double-click this file in the extracted folder.
  pause
  exit /b 1
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0VRTRAKILL-install.ps1" -Uninstall %*
