@echo off
setlocal
cd /d "%~dp0.."

echo Obnavljam lokalni EF alat...
dotnet tool restore
if errorlevel 1 goto error

echo Primjenjujem migracije na localhost\SQLEXPRESS / TeretanaDb...
dotnet tool run dotnet-ef database update --project src\Teretana.Data --startup-project src\Teretana.Data
if errorlevel 1 goto error

echo Dodajem pocetne korisnike i pakete...
dotnet run --project src\Teretana.App -- --initialize-only
if errorlevel 1 goto error

echo.
echo Baza je spremna.
pause
exit /b 0

:error
echo.
echo DOSLO JE DO GRESKE. Procitaj poruku iznad.
pause
exit /b 1
