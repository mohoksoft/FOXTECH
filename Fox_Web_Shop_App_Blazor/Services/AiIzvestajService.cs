using Fox_Web_Shop_App_Blazor.Data;
using Fox_Web_Shop_App_Blazor.Models;
using Microsoft.EntityFrameworkCore;

namespace Fox_Web_Shop_App_Blazor.Services
{
	/// <summary>
	/// Sačuvani AI izveštaji: korisnik čuva pitanje zajedno sa SQL upitom koji je AI napravio, pa izveštaj kasnije
	/// pokreće bez AI. Svaka operacija je ograničena na izveštaje prijavljenog korisnika.
	/// Upit dolazi samo iz stanja stranice na serveru (nikad od korisnika) i pre upisa prolazi AsistentService.ProveriUpit.
	/// </summary>
	public class AiIzvestajService
	{
		public const int MaksNaziv = 200;
		public const int MaksPitanje = 1000;
		public const int MaksIzvestaja = 100;

		private readonly IDbContextFactory<ChainShopDbContext> _dbFactory;

		public AiIzvestajService(IDbContextFactory<ChainShopDbContext> dbFactory)
		{
			_dbFactory = dbFactory;
		}

		/// <summary>Izveštaji korisnika: najčešće pokretani prvi, pa po nazivu.</summary>
		public async Task<List<AiIzvestaj>> SpisakAsync(int korisnikId)
		{
			await using var db = await _dbFactory.CreateDbContextAsync();
			return await db.AiIzvestaji.AsNoTracking()
				.Where(i => i.Korisnik == korisnikId)
				.OrderByDescending(i => i.BrojPokretanja).ThenBy(i => i.Naziv)
				.ToListAsync();
		}

		/// <summary>Čuva novi izveštaj. Vraća sačuvan izveštaj ili baca InvalidOperationException sa porukom za korisnika.</summary>
		public async Task<AiIzvestaj> SacuvajAsync(int korisnikId, string naziv, string pitanje, string upit)
		{
			naziv = ProveriNaziv(naziv);
			if (AsistentService.ProveriUpit(upit) is { } razlog)
				throw new InvalidOperationException(razlog);

			await using var db = await _dbFactory.CreateDbContextAsync();
			if (await db.AiIzvestaji.CountAsync(i => i.Korisnik == korisnikId) >= MaksIzvestaja)
				throw new InvalidOperationException(Jezik.T("Možete sačuvati najviše {0} izveštaja.", MaksIzvestaja));

			var izvestaj = new AiIzvestaj
			{
				Korisnik = korisnikId,
				Naziv = naziv,
				Pitanje = Skrati(pitanje.Trim(), MaksPitanje),
				Upit = upit,
				Kreiran = DateTime.Now
			};
			db.AiIzvestaji.Add(izvestaj);
			await db.SaveChangesAsync();
			return izvestaj;
		}

		public async Task PromeniNazivAsync(int korisnikId, int id, string naziv)
		{
			naziv = ProveriNaziv(naziv);
			await using var db = await _dbFactory.CreateDbContextAsync();
			await db.AiIzvestaji.Where(i => i.Id == id && i.Korisnik == korisnikId)
				.ExecuteUpdateAsync(s => s.SetProperty(i => i.Naziv, naziv));
		}

		/// <summary>Novi upit za postojeći izveštaj (kad je stari prestao da radi, pa je napravljen ponovo preko AI).</summary>
		public async Task ZameniUpitAsync(int korisnikId, int id, string upit)
		{
			if (AsistentService.ProveriUpit(upit) is { } razlog)
				throw new InvalidOperationException(razlog);

			await using var db = await _dbFactory.CreateDbContextAsync();
			await db.AiIzvestaji.Where(i => i.Id == id && i.Korisnik == korisnikId)
				.ExecuteUpdateAsync(s => s.SetProperty(i => i.Upit, upit));
		}

		public async Task ObrisiAsync(int korisnikId, int id)
		{
			await using var db = await _dbFactory.CreateDbContextAsync();
			await db.AiIzvestaji.Where(i => i.Id == id && i.Korisnik == korisnikId).ExecuteDeleteAsync();
		}

		public async Task ZabeleziPokretanjeAsync(int korisnikId, int id)
		{
			await using var db = await _dbFactory.CreateDbContextAsync();
			await db.AiIzvestaji.Where(i => i.Id == id && i.Korisnik == korisnikId)
				.ExecuteUpdateAsync(s => s
					.SetProperty(i => i.BrojPokretanja, i => i.BrojPokretanja + 1)
					.SetProperty(i => i.PoslednjePokretanje, DateTime.Now));
		}

		/// <summary>Predlog naziva od pitanja: prvi red, skraćen na dozvoljenu dužinu.</summary>
		public static string PredlogNaziva(string pitanje)
		{
			var prviRed = pitanje.Trim().Split('\n')[0].Trim();
			return Skrati(prviRed, MaksNaziv);
		}

		private static string ProveriNaziv(string naziv)
		{
			naziv = naziv.Trim();
			if (naziv.Length == 0)
				throw new InvalidOperationException(Jezik.T("Unesite naziv."));
			if (naziv.Length > MaksNaziv)
				throw new InvalidOperationException(Jezik.T("Naziv može imati najviše {0} znakova.", MaksNaziv));
			return naziv;
		}

		private static string Skrati(string tekst, int duzina) => tekst.Length <= duzina ? tekst : tekst[..duzina];
	}
}
