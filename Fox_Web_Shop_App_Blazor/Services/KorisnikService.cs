using System.Security.Cryptography;
using System.Text;
using Fox_Web_Shop_App_Blazor.Data;
using Fox_Web_Shop_App_Blazor.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Fox_Web_Shop_App_Blazor.Services
{
	/// <summary>
	/// Prijava, registracija i promena lozinke vlasnika.
	/// TEST FAZA: lozinke se čuvaju u čistom tekstu (kao u staroj aplikaciji) da bi bile vidljive u tabeli.
	/// Zapis koji je ranije upisan kao heš i dalje radi, a pri prijavi se vraća u čist tekst.
	/// </summary>
	public class KorisnikService
	{
		private readonly IDbContextFactory<ChainShopDbContext> _dbFactory;
		private readonly IPasswordHasher<Korisnik> _hasher;
		private readonly ILogger<KorisnikService> _logger;
		private readonly IConfiguration _configuration;

		public KorisnikService(IDbContextFactory<ChainShopDbContext> dbFactory, IPasswordHasher<Korisnik> hasher, ILogger<KorisnikService> logger, IConfiguration configuration)
		{
			_dbFactory = dbFactory;
			_hasher = hasher;
			_logger = logger;
			_configuration = configuration;
		}

		/// <summary>
		/// Administrator: ime i lozinka iz Aplikacija:Administrator (prazna lozinka = isključeno).
		/// TEST FAZA: lozinka je u čistom tekstu u appsettings.json.
		/// </summary>
		public bool JeAdministrator(string ime, string lozinka)
		{
			var adminIme = _configuration["Aplikacija:Administrator:Ime"];
			var adminLozinka = _configuration["Aplikacija:Administrator:Lozinka"];
			if (string.IsNullOrEmpty(adminIme) || string.IsNullOrEmpty(adminLozinka))
				return false;

			return string.Equals(ime, adminIme, StringComparison.OrdinalIgnoreCase)
				&& CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(lozinka), Encoding.UTF8.GetBytes(adminLozinka));
		}

		/// <summary>Vraća korisnika ako su ime i lozinka ispravni, inače null.</summary>
		public async Task<Korisnik?> PrijavaAsync(string ime, string lozinka)
		{
			await using var db = await _dbFactory.CreateDbContextAsync();

			var kandidati = await db.Korisnici.Where(k => k.Naziv == ime).ToListAsync();
			foreach (var korisnik in kandidati)
			{
				if (!ProveriLozinku(korisnik, lozinka))
					continue;

				if (IzgledaKaoHes(korisnik.Lozinka ?? ""))
					await VratiCistTekstAsync(db, korisnik, lozinka);

				return korisnik;
			}

			return null;
		}

		/// <summary>Registruje novog vlasnika. Vraća poruku o grešci ili null ako je uspešno.</summary>
		public async Task<string?> RegistracijaAsync(string ime, string lozinka)
		{
			await using var db = await _dbFactory.CreateDbContextAsync();

			if (await db.Korisnici.AnyAsync(k => k.Naziv == ime))
				return Jezik.T("Korisnik već postoji.");

			try
			{
				// Šifra se dodeljuje u zavisnosti od toga da li je kolona Sifra IDENTITY ili ne.
				var identity = await db.Database
					.SqlQuery<int?>($"SELECT CAST(COLUMNPROPERTY(OBJECT_ID('dbo.SifarnikVlasnika'), 'Sifra', 'IsIdentity') AS int) AS Value")
					.SingleAsync() == 1;

				if (identity)
				{
					await db.Database.ExecuteSqlAsync(
						$"INSERT INTO dbo.SifarnikVlasnika (Naziv, Lozinka) VALUES ({ime}, {lozinka})");
				}
				else
				{
					await db.Database.ExecuteSqlAsync(
						$@"INSERT INTO dbo.SifarnikVlasnika (Sifra, Naziv, Lozinka)
						   SELECT ISNULL(MAX(Sifra), 0) + 1, {ime}, {lozinka}
						   FROM dbo.SifarnikVlasnika WITH (UPDLOCK, HOLDLOCK)");
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Greška pri registraciji korisnika {Ime}", ime);
				return Jezik.T("Registracija nije uspela.");
			}

			return null;
		}

		/// <summary>Menja lozinku prijavljenog vlasnika (čist tekst). Vraća poruku o grešci ili null ako je uspešno.</summary>
		public async Task<string?> PromeniLozinkuAsync(int korisnikId, string trenutnaLozinka, string novaLozinka)
		{
			await using var db = await _dbFactory.CreateDbContextAsync();

			var korisnik = await db.Korisnici.FirstOrDefaultAsync(k => k.Sifra == korisnikId);
			if (korisnik is null)
				return Jezik.T("Korisnik nije pronađen.");

			if (!ProveriLozinku(korisnik, trenutnaLozinka))
				return Jezik.T("Trenutna lozinka je netačna.");

			try
			{
				await UpisiLozinkuAsync(db, korisnik.Sifra, novaLozinka);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Greška pri promeni lozinke korisnika {Sifra}", korisnikId);
				return Jezik.T("Promena lozinke nije uspela.");
			}

			return null;
		}

		private bool ProveriLozinku(Korisnik korisnik, string lozinka)
		{
			var sacuvano = korisnik.Lozinka ?? "";

			if (IzgledaKaoHes(sacuvano))
				return _hasher.VerifyHashedPassword(korisnik, sacuvano, lozinka) != PasswordVerificationResult.Failed;

			return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sacuvano), Encoding.UTF8.GetBytes(lozinka));
		}

		// Direktan UPDATE: ChainShopDbContext je podešen na NoTracking, pa SaveChanges ne bi ništa upisao.
		private static Task<int> UpisiLozinkuAsync(ChainShopDbContext db, int sifra, string lozinka)
			=> db.Korisnici.Where(k => k.Sifra == sifra).ExecuteUpdateAsync(s => s.SetProperty(k => k.Lozinka, lozinka));

		private async Task VratiCistTekstAsync(ChainShopDbContext db, Korisnik korisnik, string lozinka)
		{
			try
			{
				await UpisiLozinkuAsync(db, korisnik.Sifra, lozinka);
			}
			catch (Exception ex)
			{
				// Prijava i dalje uspeva; zapis ostaje heš.
				_logger.LogWarning(ex, "Nije moguće upisati lozinku za korisnika {Sifra}", korisnik.Sifra);
			}
		}

		/// <summary>Prepoznaje format ASP.NET Core PasswordHasher-a (V2: 0x00, 49 bajtova; V3: 0x01, najmanje 61 bajt).</summary>
		private static bool IzgledaKaoHes(string vrednost)
		{
			if (vrednost.Length < 60)
				return false;

			var bajtovi = new byte[vrednost.Length];
			if (!Convert.TryFromBase64String(vrednost, bajtovi, out var duzina))
				return false;

			return (bajtovi[0] == 0x00 && duzina == 49) || (bajtovi[0] == 0x01 && duzina >= 61);
		}
	}
}
