@echo off
rem Level = this file name. Works next to any SquishyBump.exe, from tools\maps, or with SQUISHY_EXE=<path to exe>.
setlocal
set "EXE=%SQUISHY_EXE%"
if not defined EXE set "EXE=%~dp0SquishyBump.exe"
if not defined SQUISHY_EXE if not exist "%EXE%" set "EXE=%~dp0..\..\Builds\Windows\SquishyBump.exe"
if not exist "%EXE%" (echo Missing "%EXE%". Build first or set SQUISHY_EXE. & exit /b 1)
start "" "%EXE%" -level %~n0 %*
