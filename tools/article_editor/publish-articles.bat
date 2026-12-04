@echo off
cd /d "%~dp0"
python --version >nul 2>nul
if errorlevel 1 (
  py -3 -B publish_english.py --all
) else (
  python -B publish_english.py --all
)
pause
