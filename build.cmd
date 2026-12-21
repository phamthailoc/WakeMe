@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%compiler%" /nologo /target:winexe /codepage:65001 /win32icon:WakeMe.ico /out:WakeMe.exe /r:Microsoft.CSharp.dll WakeMe.cs
set "result=%errorlevel%"
popd
exit /b %result%
