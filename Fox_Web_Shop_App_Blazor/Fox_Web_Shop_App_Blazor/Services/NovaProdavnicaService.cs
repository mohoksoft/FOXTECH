using System.Text.RegularExpressions;
using Fox_Web_Shop_App_Blazor.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Fox_Web_Shop_App_Blazor.Services
{
	/// <summary>
	/// Formira novu prodavnicu: pravi bazu S_&lt;Naziv&gt; iz SQL skripte (Aplikacija:SkriptaNoveBaze)
	/// i upisuje prodavnicu u SifarnikProdavnica za prijavljenog vlasnika.
	/// </summary>
	public class NovaProdavnicaService
	{
		private readonly IDbContextFactory<ChainShopDbContext> _chainShop;
		private readonly IConfiguration _configuration;
		private readonly ILogger<NovaProdavnicaService> _logger;

		public NovaProdavnicaService(IDbContextFactory<ChainShopDbContext> chainShop, IConfiguration configuration, ILogger<NovaProdavnicaService> logger)
		{
			_chainShop = chainShop;
			_configuration = configuration;
			_logger = logger;
		}

		/// <summary>Vraća (true, poruka) ako je prodavnica formirana, inače (false, razlog).</summary>
		public async Task<(bool uspeh, string poruka)> DodajAsync(int korisnikId, string naziv, string mesto, string adresa)
		{
			if (korisnikId <= 0)
				return (false, Jezik.T("Prodavnicu može formirati samo vlasnik."));

			naziv = naziv.Trim();
			var baza = "S_" + naziv.Replace(' ', '_');

			// Naziv baze ide u CREATE DATABASE i u skriptu, zato su dozvoljena samo slova, brojevi i _.
			if (!Regex.IsMatch(baza, @"^\w{3,128}$"))
				return (false, Jezik.T("Naziv prodavnice može sadržati samo slova, brojeve, razmak i znak _."));

			var skripta = _configuration["Aplikacija:SkriptaNoveBaze"];
			if (string.IsNullOrWhiteSpace(skripta) || !File.Exists(skripta))
				return (false, Jezik.T("Ne postoji SQL skripta za formiranje baze prodavnice: {0}", skripta));

			await using var db = await _chainShop.CreateDbContextAsync();

			if (await db.Prodavnice.AnyAsync(p => p.Naziv == naziv))
				return (false, Jezik.T("Prodavnica sa tim nazivom već postoji."));

			var bazaPostoji = await db.Database
				.SqlQuery<int>($"SELECT CASE WHEN DB_ID({baza}) IS NULL THEN 0 ELSE 1 END AS Value")
				.SingleAsync() == 1;
			if (bazaPostoji)
				return (false, Jezik.T("Baza {0} već postoji na SQL serveru.", baza));

			var nazivVlasnika = await db.Korisnici.Where(k => k.Sifra == korisnikId).Select(k => k.Naziv).FirstOrDefaultAsync();
			var adresaServera = _configuration["Aplikacija:AdresaWebServeraProdavnice"] ?? "";

			// 1) Baza i njeni objekti
			try
			{
				await db.Database.ExecuteSqlRawAsync("CREATE DATABASE " + Zagrade(baza));
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Nije moguće napraviti bazu {Baza}", baza);
				return (false, Jezik.T("Nije moguće napraviti bazu {0} (proverite da SQL nalog ima pravo CREATE DATABASE): {1}", baza, ex.GetBaseException().Message));
			}

			try
			{
				await IzvrsiSkriptuAsync(skripta, baza);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Greška u skripti za bazu {Baza}", baza);
				await ObrisiNovuBazuAsync(db, baza);
				return (false, Jezik.T("Formiranje objekata u bazi {0} nije uspelo: {1}", baza, ex.GetBaseException().Message));
			}

			// 2) Prodavnica u šifarniku (Sifra nije IDENTITY)
			await db.Database.ExecuteSqlAsync($@"
				INSERT INTO dbo.SifarnikProdavnica (Sifra, Naziv, SifraVlasnika, NazivVlasnika, IPAdresaWEBServera, Mesto, Adresa, NazivBaze)
				SELECT ISNULL(MAX(Sifra), 0) + 1, {naziv}, {korisnikId}, {nazivVlasnika}, {adresaServera}, {mesto.Trim()}, {adresa.Trim()}, {baza}
				FROM dbo.SifarnikProdavnica WITH (UPDLOCK, HOLDLOCK)");

			_logger.LogInformation("Formirana prodavnica {Naziv} (baza {Baza}) za vlasnika {Vlasnik}", naziv, baza, korisnikId);
			return (true, Jezik.T("Prodavnica {0} sa pripadajućim objektima je formirana.", naziv));
		}

		/// <summary>Izvršava skriptu (blokovi odvojeni sa GO) nad novom bazom, u jednoj transakciji.</summary>
		private async Task IzvrsiSkriptuAsync(string putanja, string baza)
		{
			var tekst = (await File.ReadAllTextAsync(putanja)).Replace("{DB_NAME}", baza);
			var komande = Regex.Split(tekst, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

			// Bez poolinga, da posle eventualne greške baza može odmah da se obriše.
			var csb = new SqlConnectionStringBuilder(_configuration.GetConnectionString("ChainShop")) { InitialCatalog = baza, Pooling = false };

			await using var konekcija = new SqlConnection(csb.ConnectionString);
			await konekcija.OpenAsync();
			await using var transakcija = (SqlTransaction)await konekcija.BeginTransactionAsync();

			foreach (var komanda in komande.Where(k => !string.IsNullOrWhiteSpace(k)))
			{
				await using var cmd = new SqlCommand(komanda, konekcija, transakcija) { CommandTimeout = 0 };
				await cmd.ExecuteNonQueryAsync();
			}

			await transakcija.CommitAsync();
		}

		/// <summary>Briše bazu koja je upravo napravljena u ovom pokušaju (prazna, bez podataka).</summary>
		private async Task ObrisiNovuBazuAsync(ChainShopDbContext db, string baza)
		{
			try
			{
				await db.Database.ExecuteSqlRawAsync("DROP DATABASE " + Zagrade(baza));
			}
			catch (Exception ex)
			{
				_logger.LogWarning(ex, "Nije moguće obrisati nepotpunu bazu {Baza}", baza);
			}
		}

		// Naziv baze ne može biti SQL parametar; validiran je regexom ^\w+$ u DodajAsync, pa se samo stavlja u [ ].
		private static string Zagrade(string naziv) => "[" + naziv.Replace("]", "]]") + "]";
	}
}
