@echo off
chcp 65001 >nul
title 黄砖路 地图页布局编辑器
cd /d "%~dp0"
where python >nul 2>nul
if %errorlevel%==0 (
    python server.py %*
) else (
    py -3 server.py %*
)
if errorlevel 1 pause
