using Fox_Web_Shop_App_Blazor.Data;
using Fox_Web_Shop_App_Blazor.Models;
using Microsoft.EntityFrameworkCore;

namespace Fox_Web_Shop_App_Blazor.Services
{
	/// <summary>
	/// Pregled prodavnica i izveštaji o prodaji. Svaka metoda proverava da prodavnica pripada
	/// prijavljenom vlasniku, pa nijedan vlasnik ne može da vidi tuđe podatke.
	/// </summary>
	public class ProdajaService
	{
		private readonly IDbContextFactory<ChainShopDbContext> _chainShop;
		private readonly ProdavnicaDbFactory _prodavnicaDb;

		public ProdajaService(IDbContextFactory<ChainShopDbContext> chainShop, ProdavnicaDbFactory prodavnicaDb)
		{
			_chainShop = chainShop;
			_prodavnicaDb = prodavnicaDb;
		}

		/// <summary>Prodavnice vlasnika; administrator dobija sve prodavnice.</summary>
		public async Task<List<Prodavnica>> ProdavniceVlasnikaAsync(int korisnikId)
		{
			await using var db = await _chainShop.CreateDbContextAsync();
			return await db.Prodavnice.AsNoTracking()
				.Where(p => korisnikId == KorisnikClaims.AdministratorId || p.SifraVlasnika == korisnikId)
				.OrderBy(p => p.Naziv)
				.ToListAsync();
		}

		/// <summary>Vraća prodavnicu samo ako pripada datom vlasniku (administratoru svaku).</summary>
		public async Task<Prodavnica?> ProdavnicaVlasnikaAsync(int korisnikId, int sifraProdavnice)
		{
			await using var db = await _chainShop.CreateDbContextAsync();
			return await db.Prodavnice.AsNoTracking()
				.FirstOrDefaultAsync(p => p.Sifra == sifraProdavnice
					&& (korisnikId == KorisnikClaims.AdministratorId || p.SifraVlasnika == korisnikId));
		}

		public async Task<List<RacunPregled>> RacuniAsync(int korisnikId, int sifraProdavnice, DateTime datumOd, DateTime datumDo, bool samoFiskalizovani)
		{
			var (od, doIskljucivo) = Period(datumOd, datumDo);
			await using var db = await OtvoriBazuProdavniceAsync(korisnikId, sifraProdavnice);

			// Jedan red po računu. Vrste plaćanja računa se spajaju zarezom (račun može biti plaćen na više načina).
			// FOR XML PATH umesto STRING_AGG radi kompatibilnosti sa SQL Serverom starijim od 2017.
			var (kasirKolona, kasirSpoj) = await KasirSqlAsync(db);
			var sql = $@"
				SELECT ISNULL(r.Kasa, 0) AS Kasa, MAX({kasirKolona}) AS Kasir, ISNULL(r.Broj, 0) AS Broj, r.Datum, r.VremeFiskalizacije,
				       ISNULL(STUFF((
				           SELECT DISTINCT ', ' + ISNULL(v.Naziv, CAST(p.VrstaPlacanja AS nvarchar(20)))
				           FROM dbo.FiskalniRacunVrstePlacanja p
				           LEFT JOIN dbo.SifarnikVrstaPlacanja v ON v.Sifra = p.VrstaPlacanja
				           WHERE p.Prodavnica = r.Prodavnica AND p.Kasa = r.Kasa AND p.Broj = r.Broj
				           FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, ''), '') AS VrstaPlacanja,
				       ISNULL(SUM(s.Iznos), 0) AS Iznos
				FROM dbo.FiskalniRacun r
				INNER JOIN dbo.FiskalniRacunStavke s
					ON r.Prodavnica = s.Prodavnica AND r.Kasa = s.Kasa AND r.Broj = s.Broj
				{kasirSpoj}
				WHERE r.Datum >= {{0}} AND r.Datum <= {{1}}
				  AND ({{2}} = 0 OR r.Fiskalizovano = 1)
				  AND ISNULL(s.Brisanje, 0) = 0  -- stornirane stavke se ne računaju
				GROUP BY r.Prodavnica, r.Kasa, r.Broj, r.Datum, r.VremeFiskalizacije
				ORDER BY r.VremeFiskalizacije DESC";
			return await db.Database.SqlQueryRaw<RacunPregled>(sql, od, doIskljucivo, samoFiskalizovani).ToListAsync();
		}

		public async Task<List<PrometStavka>> TrenutniPrometAsync(int korisnikId, int sifraProdavnice, DateTime datumOd, DateTime datumDo, bool samoFiskalizovani)
		{
			var (od, doIskljucivo) = Period(datumOd, datumDo);
			await using var db = await OtvoriBazuProdavniceAsync(korisnikId, sifraProdavnice);

			// Pojedinačne stavke, uključujući i stornirane (Brisanje = 1, F2-F3), koje se prikazuju ali ne ulaze u ukupan iznos.
			var (kasirKolona, kasirSpoj) = await KasirSqlAsync(db);
			var sql = $@"
				SELECT ISNULL(r.Kasa, 0) AS Kasa,
				       {kasirKolona} AS Kasir,
				       s.VremeUnosa,
				       ISNULL(s.SifraArtikla, 0) AS SifraArtikla,
				       ISNULL(s.NazivArtikla, '') AS NazivArtikla,
				       ISNULL(s.Kolicina, 0) AS Kolicina,
				       ISNULL(s.ProdajnaCena, 0) AS ProdajnaCena,
				       ISNULL(s.Iznos, 0) AS Iznos,
				       ISNULL(s.Brisanje, 0) AS Brisanje,
				       ISNULL(r.Fiskalizovano, 0) AS Fiskalizovano
				FROM dbo.FiskalniRacun r
				INNER JOIN dbo.FiskalniRacunStavke s
					ON r.Prodavnica = s.Prodavnica AND r.Kasa = s.Kasa AND r.Broj = s.Broj
				{kasirSpoj}
				WHERE r.Datum >= {{0}} AND r.Datum <= {{1}}
				  AND ({{2}} = 0 OR r.Fiskalizovano = 1)
				ORDER BY s.VremeUnosa DESC";
			return await db.Database.SqlQueryRaw<PrometStavka>(sql, od, doIskljucivo, samoFiskalizovani).ToListAsync();
		}

		/// <summary>
		/// Početna, kao u staroj aplikaciji (pogledi SumaPoVrstamaPlacanja i SumaNefiskalizovanih, ovde direktno nad tabelama
		/// jer starije baze prodavnica nemaju te poglede): po kasi zbir plaćanja po vrstama (1 gotovina, 2 kartica, 3 ček,
		/// ostale vrste = ostalo) i iznos nefiskalizovanih računa (NF) bez storniranih stavki.
		/// </summary>
		public async Task<List<PlacanjePregled>> PlacanjaAsync(int korisnikId, int sifraProdavnice, DateTime datumOd, DateTime datumDo)
		{
			var od = datumOd.Date;
			var dO = datumDo.Date;
			await using var db = await OtvoriBazuProdavniceAsync(korisnikId, sifraProdavnice);

			return await db.Database.SqlQuery<PlacanjePregled>($@"
				SELECT x.Kasa,
				       SUM(x.NF) AS NF, SUM(x.Gotovina) AS Gotovina, SUM(x.Kartica) AS Kartica,
				       SUM(x.Cekovi) AS Cekovi, SUM(x.Ostalo) AS Ostalo,
				       SUM(x.NF + x.Gotovina + x.Kartica + x.Cekovi + x.Ostalo) AS UkupnoZaKasu
				FROM (
					SELECT ISNULL(p.Kasa, 0) AS Kasa,
					       CAST(0 AS decimal(18, 2)) AS NF,
					       CASE WHEN p.VrstaPlacanja = 1 THEN ISNULL(p.Iznos, 0) ELSE 0 END AS Gotovina,
					       CASE WHEN p.VrstaPlacanja = 2 THEN ISNULL(p.Iznos, 0) ELSE 0 END AS Kartica,
					       CASE WHEN p.VrstaPlacanja = 3 THEN ISNULL(p.Iznos, 0) ELSE 0 END AS Cekovi,
					       CASE WHEN p.VrstaPlacanja NOT IN (1, 2, 3) THEN ISNULL(p.Iznos, 0) ELSE 0 END AS Ostalo
					FROM dbo.FiskalniRacunVrstePlacanja p
					WHERE p.Datum BETWEEN {od} AND {dO}
					UNION ALL
					SELECT ISNULL(r.Kasa, 0), ISNULL(s.Iznos, 0), 0, 0, 0, 0
					FROM dbo.FiskalniRacun r
					INNER JOIN dbo.FiskalniRacunStavke s
						ON r.Prodavnica = s.Prodavnica AND r.Kasa = s.Kasa AND r.Broj = s.Broj
					WHERE r.Datum BETWEEN {od} AND {dO}
					  AND r.Fiskalizovano = 0 AND s.Brisanje = 0
				) x
				GROUP BY x.Kasa
				ORDER BY x.Kasa").ToListAsync();
		}

		/// <summary>
		/// Lokacije: ulaz artikala po lokaciji (Nalepnica) za period nabavke, uz prodatu količinu
		/// za period prodaje (funkcija dbo.ProdajaZaPeriod u bazi prodavnice). Prazna lokacija = sve lokacije.
		/// </summary>
		public async Task<List<LokacijaPregled>> LokacijeAsync(int korisnikId, int sifraProdavnice,
			DateTime nabavkaOd, DateTime nabavkaDo, DateTime prodajaOd, DateTime prodajaDo, string? lokacija)
		{
			await using var db = await OtvoriBazuProdavniceAsync(korisnikId, sifraProdavnice);

			var nOd = nabavkaOd.Date;
			var nDo = nabavkaDo.Date;
			var pOd = prodajaOd.Date;
			var pDo = prodajaDo.Date;
			var lok = lokacija?.Trim() ?? "";

			return await db.Database.SqlQuery<LokacijaPregled>($@"
				SELECT ISNULL(n.SifraArtikla, 0) AS SifraArtikla,
				       ISNULL(n.NazivArtikla, '') AS NazivArtikla,
				       ISNULL(n.Lokacija, '') AS Lokacija,
				       ISNULL(SUM(n.KolicinaUlaz), 0) AS KolicinaUlaz,
				       ISNULL(p.KolicinaProdaja, 0) AS KolicinaProdaja
				FROM dbo.Nalepnica n
				LEFT OUTER JOIN dbo.ProdajaZaPeriod({pOd}, {pDo}) p ON n.SifraArtikla = p.SifraArtikla
				WHERE n.Datum BETWEEN {nOd} AND {nDo}
				  AND ({lok} = '' OR n.Lokacija = {lok})
				GROUP BY n.SifraArtikla, n.NazivArtikla, n.Lokacija, p.KolicinaProdaja
				ORDER BY KolicinaUlaz DESC").ToListAsync();
		}

		/// <summary>
		/// Ime kasira iz SifarnikKasira (FiskalniRacun.Kasir). Kasir 0 ili NULL nema ime, pa ostaje prazno.
		/// Starije baze prodavnica nemaju kolonu FiskalniRacun.Kasir ili tabelu SifarnikKasira; tada je kolona prazna.
		/// Vraćeni delovi su fiksan SQL tekst (bez korisničkog unosa); parametri upita idu kao {0}, {1}...
		/// </summary>
		private static async Task<(string kolona, string spoj)> KasirSqlAsync(ProdavnicaDbContext db)
		{
			var imaKasira = await db.Database.SqlQuery<int>($@"
				SELECT CASE WHEN COL_LENGTH('dbo.FiskalniRacun', 'Kasir') IS NOT NULL
				             AND OBJECT_ID('dbo.SifarnikKasira') IS NOT NULL THEN 1 ELSE 0 END AS Value")
				.SingleAsync() == 1;

			return imaKasira
				? ("ISNULL(k.Ime, '')", "LEFT JOIN dbo.SifarnikKasira k ON k.Prodavnica = r.Prodavnica AND k.Sifra = r.Kasir AND r.Kasir <> 0")
				: ("CAST('' AS nvarchar(50))", "");
		}

		private async Task<ProdavnicaDbContext> OtvoriBazuProdavniceAsync(int korisnikId, int sifraProdavnice)
		{
			var prodavnica = await ProdavnicaVlasnikaAsync(korisnikId, sifraProdavnice)
				?? throw new UnauthorizedAccessException("Prodavnica ne postoji ili ne pripada prijavljenom korisniku.");

			return _prodavnicaDb.Kreiraj(prodavnica.NazivBaze ?? "");
		}

		/// <summary>"Datum do" je uključiv: obuhvata ceo taj dan (do ponoći sledećeg dana).</summary>
		private static (DateTime od, DateTime doIskljucivo) Period(DateTime datumOd, DateTime datumDo)
			=> (datumOd.Date, datumDo.Date.AddDays(1));
	}
}
