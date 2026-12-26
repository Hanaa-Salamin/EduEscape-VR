@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0laptop\start.ps1"
if errorlevel 1 echo. & echo It did not work. Read the message above.
pause
