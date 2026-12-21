@echo off
setlocal
pushd "%~dp0" || exit /b 1
call build.cmd
if errorlevel 1 (
    echo Could not build WakeMe. Close any running copy in this folder and check .NET Framework 4.x.
    pause
    popd
    exit /b 1
)
start "" "%CD%\WakeMe.exe"
popd
