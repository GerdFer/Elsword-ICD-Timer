@echo off
REM Builds the release: a single Epsilon.Alpha.exe (needs the .NET 8 Desktop Runtime to run,
REM same as the previous release) plus config.json, into .\release\
REM Requires the .NET 8 SDK:  https://dotnet.microsoft.com/download/dotnet/8.0

setlocal
cd /d "%~dp0"

if exist release rmdir /s /q release

dotnet publish Epsilon.Alpha\Epsilon.Alpha.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o release
if errorlevel 1 (
    echo.
    echo Build failed.
    exit /b 1
)

copy /y release-config\config.json release\config.json >nul

echo.
echo Done. Release is in "%~dp0release"
