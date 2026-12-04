@echo off
cd /d "%~dp0"
python --version >nul 2>nul
if not errorlevel 1 goto run_python
py -3 --version >nul 2>nul
if not errorlevel 1 goto run_launcher
echo Python 3 was not found. Install Python and add it to PATH.
pause
exit /b 1

:run_python
python -B server.py
if errorlevel 1 pause
exit /b

:run_launcher
py -3 -B server.py
if errorlevel 1 pause
