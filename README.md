# Fox Web Shop App (Blazor)

Blazor Web App (.NET 8, Visual Studio 2022 17.8+) koja zamenjuje `Fox_WEB_ChainShop_App` (MVC).
Pristup bazi je **direktan preko EF Core** (bez API servisa), jer su web aplikacija i SQL Server na istom serveru.

## Funkcije
- Prijava vlasnika (`/login`), registracija (`/signup`, može se isključiti), odjava
- Pregled prodavnica prijavljenog vlasnika (`/`)
- Izveštaj za prodavnicu (`/izvestaj/{sifra}`): **Računi** (dnevni promet po kasi), **Artikli** (zbir po artiklu), **Plaćanja**, sa filterom po datumu i „samo fiskalizovani“

## Struktura
| Folder | Sadržaj |
|---|---|
| `Data/` | `ChainShopDbContext` (centralna baza), `ProdavnicaDbFactory` (baza pojedinačne prodavnice) |
| `Services/` | `KorisnikService` (prijava, heš lozinki), `ProdajaService` (izveštaji + provera vlasništva) |
| `Components/Pages/` | `Login`, `SignUp` (statički SSR), `Prodavnice`, `Izvestaj` (Interactive Server) |
| `Database/` | SQL skripte za pokretanje pre puštanja u rad |

## Razlike u odnosu na staru aplikaciju (ispravke)
1. **Nema deljenja stanja između korisnika**: nema statičke `Globals.NazivBaze`; prodavnica je u URL-u, a baza se otvara posebno za svaki zahtev.
2. **Provera vlasništva**: svaki izveštaj proverava da prodavnica pripada prijavljenom vlasniku (`ProdajaService`).
3. **Prijava preko kolačića** (ASP.NET Core Cookie Authentication) umesto sesije; sve stranice osim prijave/registracije zahtevaju prijavu.
4. **Heširane lozinke** (`PasswordHasher`). Postojeće lozinke u čistom tekstu se automatski prevode u heš pri prvoj uspešnoj prijavi.
5. **Bez lozinki u kodu**: jedan konekcioni string u konfiguraciji, podrazumevano Windows autentifikacija.
6. **Connection pooling uključen** (ranije `Pooling=False`).
7. **Artikli** se sabiraju po artiklu (ranije su se grupisali i po količini/iznosu, pa nije bilo zbira).
8. **„Datum do“ je uključiv**, a „Plaćanja“ prikazuju i vrstu plaćanja.
9. Registracija je isključena u produkciji (`Aplikacija:DozvoliRegistraciju`), zahteva lozinku od najmanje 8 znakova i potvrdu.

## Pre puštanja u rad
1. **Pokrenuti `Database/01_Prosiri_kolonu_Lozinka.sql`** nad bazom ChainShop (kolona `Lozinka` je `nvarchar(50)`, a heš ima 84 znaka).
   Dok se skripta ne pokrene, prijava radi, ali lozinke ostaju u čistom tekstu, a registracija ne radi.
2. **Konekcija ka SQL-u**: izabrati jednu od dve opcije:
   - **Windows autentifikacija (preporučeno)**: u SQL Serveru napraviti login za identitet IIS app poola
     (npr. `IIS APPPOOL\Fox_Web_Shop_App_Blazor`) i dati mu `db_datareader` na `ChainShop` i svim `S_*` bazama
     (i `db_datawriter` na `ChainShop` zbog heša lozinki i registracije).
     Sve to radi skripta `Database/02_Prava_za_IIS_app_pool.sql` (upisati tačan naziv app poola).
   - **SQL login**: lozinku ne upisivati u `appsettings.json`, već je postaviti kao environment varijablu na serveru
     (IIS → Configuration Editor → `environmentVariables`, ili `web.config`):
     `ConnectionStrings__ChainShop = Server=MOHOK-SERVER\MOHOKSQL;Database=ChainShop;User ID=...;Password=...;TrustServerCertificate=True`
     Za razvoj: `dotnet user-secrets set "ConnectionStrings:ChainShop" "..."` u folderu projekta.
3. Server za razvoj je u `appsettings.Development.json` (`MOHOK-NINO\SQLEXPRESS`), a za produkciju u `appsettings.json` (`MOHOK-SERVER\MOHOKSQL`).
   Ako je SQL Server na istoj mašini kao IIS, može i `Server=.\MOHOKSQL` (u JSON-u `.\\MOHOKSQL`, **jedna** tačka).
4. Dijagnostika: ako prijava javi „greška pri povezivanju sa bazom“, privremeno postaviti
   `"Aplikacija": { "PrikaziDetaljeGreske": true }` da se na stranici vidi tačna SQL greška
   (posle provere vratiti na `false`). Greške se upisuju i u Event Viewer → Windows Logs → Application.
5. Na IIS-u uključiti **WebSockets** (Server Manager → Web Server → Application Development → WebSocket Protocol), jer ga Blazor Server koristi.
