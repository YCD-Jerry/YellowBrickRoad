@echo off
chcp 65001 >nul
title 黄砖路 结尾致谢位置编辑器
cd /d "%~dp0"
where python >nul 2>nul
if %errorlevel%==0 goto usepython
py -3 server.py %*
goto done
:usepython
python server.py %*
:done
if errorlevel 1 pause
