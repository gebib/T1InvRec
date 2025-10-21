@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET SDK is required. Install it from https://dotnet.microsoft.com/download
  pause
  exit /b 1
)

dotnet build Pipeline.csproj %*
