@echo off
rem Starts the new-sounds listening page at http://localhost:8791/
cd /d "%~dp0"
start "" http://localhost:8791/
python server.py
