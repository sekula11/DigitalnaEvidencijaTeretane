@echo off
setlocal
cd /d "%~dp0"

dotnet run --project src\Teretana.App
if errorlevel 1 (
    echo.
    echo Aplikacija se nije pokrenula. Provjerite da je SQL Server Express aktivan.
    pause
)
