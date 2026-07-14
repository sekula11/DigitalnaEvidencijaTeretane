$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

Write-Host "Obnavljam lokalni EF alat..."
dotnet tool restore --tool-manifest "$root\dotnet-tools.json"

Write-Host "Primjenjujem migracije na localhost\SQLEXPRESS / TeretanaDb..."
dotnet tool run dotnet-ef database update `
    --project "$root\src\Teretana.Data" `
    --startup-project "$root\src\Teretana.Data"

Write-Host "Dodajem pocetne korisnike i pakete..."
dotnet run --project "$root\src\Teretana.App" -- --initialize-only

Write-Host "Baza je spremna. Mozete pokrenuti aplikaciju iz Visual Studija."
