@echo off
cd /d "%~dp0"
"tools\windows\python\python.exe" -B preparar.py
if errorlevel 1 echo Revisa el error mostrado y los archivos originales.
pause
