 Digitalna evidencija teretane

Desktop aplikacija za evidenciju članova, paketa članarine, uplata i korisničkih naloga u teretani. Aplikacija razlikuje administratora i recepciju, automatski računa trajanje članarine i pravi PDF račun nakon uplate.

Autor: Boris Sekulić, broj indeksa 101/24.

 Instalacija i pokretanje

1. Instalirati [.NET 10 SDK za Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Nakon instalacije u Command Promptu provjeriti:

   
   dotnet --version
   

   Verzija treba da počinje brojem `10`.

2. Instalirati [SQL Server 2025 Express](https://www.microsoft.com/en-us/sql-server/sql-server-downloads). Tokom instalacije izabrati:

   
   Custom
   New SQL Server standalone installation
   Database Engine Services
   Named instance: SQLEXPRESS
   Windows Authentication
   Add Current User
   Install
   

3. Pritisnuti `Windows + R`, upisati `services.msc` i provjeriti da je servis SQL Server (SQLEXPRESS) pokrenut.

4. Raspakovati projekat, otvoriti folder `Database` i dvaput kliknuti na:

   
   Setup-Database.cmd
 

   Sačekati poruku Baza je spremna.

5. Vratiti se u glavni folder projekta i dvaput kliknuti na:

   
   Pokreni-Aplikaciju.cmd
   
6. Prijava:

   
   Administrator
   Korisničko ime: admin
   Lozinka: Admin123!

   Recepcija
   Korisničko ime: recepcija
   Lozinka: Recepcija123!
   

Pri prvom pokretanju potrebna je internet veza radi preuzimanja NuGet paketa i alata.

Alternative i dodatni koraci

- Baza se može podesiti i pokretanjem `Database\Setup-Database.ps1` iz PowerShella.
- [Visual Studio](https://visualstudio.microsoft.com/downloads/) je opcionalan. Potreban je samo za pregled i izmjenu koda; pri instalaciji treba označiti **.NET Desktop Development**.
- [SQL Server Management Studio](https://learn.microsoft.com/en-us/ssms/install/install) je opcionalan i služi za pregled baze `TeretanaDb`.
- Ako SQL Server instanca nije nazvana `SQLEXPRESS`, potrebno je promijeniti connection string u `src\Teretana.App\appsettings.json` i `src\Teretana.Data\TeretanaDbContextFactory.cs`.
