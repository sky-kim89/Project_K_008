@echo off
start "" powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -STA -WindowStyle Hidden -File "%~dp0WindowsAutoPlay.ps1"

