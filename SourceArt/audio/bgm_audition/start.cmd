@echo off
rem Starts the BGM audition page at http://localhost:8790/
cd /d "%~dp0"
start "" http://localhost:8790/
python server.py
