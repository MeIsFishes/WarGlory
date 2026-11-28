@echo off
setlocal
for %%I in ("%~dp0..\..\..\..\..\..") do set "project=%%~fI"
set "msbuild=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
set "logdir=%project%\Library\TransformerForecastConsole"
if not exist "%logdir%" mkdir "%logdir%"
"%msbuild%" "%~dp0CrownTransformerConsole.csproj" /nologo /v:minimal /p:Configuration=Release > "%logdir%\build.log" 2>&1
if errorlevel 1 (
    start "" notepad.exe "%logdir%\build.log"
    exit /b 1
)
start "" "%project%\Builds\TransformerForecastConsole\CrownTransformerConsole.exe" --project "%project%"
