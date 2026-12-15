using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using System.Data;
using System.Text;

namespace Fox_API_MP_Local.Utils
{
	// Uskladjivanje loyalty podataka sa centralnim serverom (Cacak, API Fox_API_MP, endpointi api/lojalnost/sinhronizacija/...).
	// Pokrece ga LoyaltySinhronizacijaServis svakog minuta. Potreban je skript 12 u bazi prodavnice i skript 11 na centrali.
	//  1. od centrale preuzima kupce registrovane u aplikaciji za telefon i prihvacene nove saglasnosti
	//  2. centrali salje obrisane redove (LoyaltyBrisanja, upisuju ih okidaci)
	//  3. centrali salje izmenjene redove svake tabele (RV veci od poslednjeg poslatog)
	public class LoyaltySinhronizacija
	{
		private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

		// Tabele redom kojim se salju (periodi pre nivoa, saglasnosti pre kupaca...), kolone i velicina paketa
		private static readonly (string Tabela, string[] Kolone, int Paket)[] Tabele =
		{
			("LoyaltyPeriodi", new[] { "ID", "Prodavnica", "DatumOd", "DatumDo", "Korisnik", "VremeUnosa", "VremeIzmene" }, 500),
			("LoyaltyNivoi", new[] { "ID", "Prodavnica", "PeriodID", "Redosled", "Naziv", "PragTokena", "Popust", "VaziOd", "Aktivan", "Korisnik", "VremeUnosa" }, 500),
			("LoyaltySaglasnosti", new[] { "ID", "Prodavnica", "Verzija", "Naslov", "Tekst", "VaziOd", "Korisnik", "VremeUnosa", "VremeIzmene" }, 50),
			("LoyaltyUputstva", new[] { "ID", "Prodavnica", "Naslov", "Tekst", "Redosled", "Aktivan", "Korisnik", "VremeUnosa", "VremeIzmene" }, 100),
			("LoyaltyPromo", new[] { "ID", "Prodavnica", "Naslov", "Opis", "Slika", "SlikaTip", "Sirina", "Visina", "Redosled", "VaziOd", "VaziDo", "Aktivan", "Korisnik", "VremeUnosa", "VremeIzmene" }, 10),
			("LoyaltyKupci", new[] { "LoyaltyKod", "Prodavnica", "Ime", "Prezime", "Telefon", "Email", "DatumRegistracije", "SaglasnostDatum", "SaglasnostVerzija", "Aktivan", "Anonimizovan", "Korisnik", "VremeIzmene" }, 500),
			("LoyaltyRacuni", new[] { "Prodavnica", "Kasa", "Broj", "KupacID", "LoyaltyKod", "LoyaltyNivo", "LoyaltyPopust", "Datum", "Transakcija", "Iznos", "Tokeni", "Kasir" }, 500)
		};
		private const int NajvisePaketaPoTabeli = 20;   // u jednom krugu; ostatak ide u sledecem

		private readonly string konekcija;
		private readonly int prodavnica;
		private readonly string nazivBaze;
		private readonly string adresa;     // .../api/lojalnost/sinhronizacija/{nazivBaze}
		private readonly string kljuc;

		public LoyaltySinhronizacija(string konekcija, int prodavnica, string nazivBaze, string korenCentrale, string kljuc)
		{
			this.konekcija = konekcija;
			this.prodavnica = prodavnica;
			this.nazivBaze = nazivBaze;
			this.adresa = korenCentrale.TrimEnd('/') + "/api/lojalnost/sinhronizacija/" + Uri.EscapeDataString(nazivBaze);
			this.kljuc = kljuc;
		}

		// Koren centrale iz Globals.KonekcijaAPI ("http://x.x.x.x:7270/Maloprodaja/api" -> "http://x.x.x.x:7270")
		public static string? KorenCentrale(string? konekcijaApi)
		{
			if (string.IsNullOrWhiteSpace(konekcijaApi)) return null;
			string a = konekcijaApi.Trim().TrimEnd('/');
			const string kraj = "/Maloprodaja/api";
			return a.EndsWith(kraj, StringComparison.OrdinalIgnoreCase) ? a.Substring(0, a.Length - kraj.Length) : null;
		}

		public class Rezultat
		{
			public int PreuzetoKupaca;          // novi ili izmenjeni kupci iz aplikacije upisani u prodavnicu
			public int Poslato;                 // redova poslato centrali
			public int Obrisano;
			public List<string> Greske = new();
			public override string ToString() =>
				$"preuzeto kupaca {PreuzetoKupaca}, poslato redova {Poslato}, brisanja {Obrisano}" +
				(Greske.Count > 0 ? ", greske: " + string.Join(" | ", Greske) : "");
		}

		private class OdgovorCentrale
		{
			public string? Status { get; set; }
			public string? Message { get; set; }
			public int Upisano { get; set; }
			public int Obrisano { get; set; }
			public List<string> Greske { get; set; } = new();
		}

		public class KupacCentrale
		{
			public string LoyaltyKod { get; set; } = "";
			public int Prodavnica { get; set; }
			public string? Ime { get; set; }
			public string? Prezime { get; set; }
			public string? Telefon { get; set; }
			public string? Email { get; set; }
			public DateTime DatumRegistracije { get; set; }
			public DateTime? SaglasnostDatum { get; set; }
			public string? SaglasnostVerzija { get; set; }
			public bool Aktivan { get; set; }
			public string? Korisnik { get; set; }
			public string Verzija { get; set; } = "";
		}

		private async Task<T?> PozoviAsync<T>(HttpMethod metod, string putanja, object? telo)
		{
			using var zahtev = new HttpRequestMessage(metod, adresa + putanja);
			zahtev.Headers.Add("X-Fox-Kljuc", kljuc);
			if (telo != null)
				zahtev.Content = new StringContent(JsonConvert.SerializeObject(telo), Encoding.UTF8, "application/json");
			using var odgovor = await http.SendAsync(zahtev);
			string sadrzaj = await odgovor.Content.ReadAsStringAsync();
			if (!odgovor.IsSuccessStatusCode)
				throw new Exception($"centrala {putanja}: HTTP {(int)odgovor.StatusCode} {sadrzaj}");
			return JsonConvert.DeserializeObject<T>(sadrzaj);
		}

		public async Task<Rezultat> IzvrsiAsync()
		{
			var rez = new Rezultat();
			await using (var con = new SqlConnection(konekcija))
			{
				await con.OpenAsync();
				var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.LoyaltySinhronizacija', 'U') IS NULL THEN 0 ELSE 1 END", con);
				if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 0)
				{
					rez.Greske.Add("u bazi prodavnice nije pusten skript 12_Prodavnica_LoyaltySinhronizacija.sql");
					return rez;
				}
			}

			try { await PreuzmiKupceAsync(rez); }
			catch (Exception ex) { rez.Greske.Add("preuzimanje kupaca: " + ex.Message); }

			try
			{
				await PosaljiBrisanjaAsync(rez);
				foreach (var t in Tabele) await PosaljiTabeluAsync(t.Tabela, t.Kolone, t.Paket, rez);
			}
			catch (Exception ex) { rez.Greske.Add("slanje: " + ex.Message); }

			return rez;
		}

		// ===== centrala -> prodavnica: kupci iz aplikacije =====

		private async Task PreuzmiKupceAsync(Rezultat rez)
		{
			var kupci = await PozoviAsync<List<KupacCentrale>>(HttpMethod.Get, "/kupci", null) ?? new();
			var potvrde = new List<object>();
			foreach (var k in kupci.Where(x => x.Prodavnica == prodavnica && !string.IsNullOrWhiteSpace(x.LoyaltyKod)))
			{
				try
				{
					if (await UpisiKupcaAsync(k)) rez.PreuzetoKupaca++;
					potvrde.Add(new { k.LoyaltyKod, k.Verzija });
				}
				catch (Exception ex)
				{
					// npr. isti e-mail ili telefon je u medjuvremenu upisan u prodavnici - kupac ostaje na centrali za sledeci pokusaj
					rez.Greske.Add($"kupac {k.LoyaltyKod}: {ex.Message}");
				}
			}
			if (potvrde.Count > 0) await PozoviAsync<OdgovorCentrale>(HttpMethod.Post, "/kupci/potvrda", potvrde);
		}

		// Novi kupac iz aplikacije se upisuje sa svojim kodom (FXK + prodavnica + 5xxxxxx);
		// postojecem se upisuje samo novija saglasnost. true = nesto je upisano.
		private async Task<bool> UpisiKupcaAsync(KupacCentrale k)
		{
			await using var con = new SqlConnection(konekcija);
			await con.OpenAsync();
			await using var tran = (SqlTransaction)await con.BeginTransactionAsync(IsolationLevel.Serializable);

			var cit = new SqlCommand("SELECT ID, SaglasnostVerzija, SaglasnostDatum FROM LoyaltyKupci WITH (UPDLOCK) WHERE LoyaltyKod = @Kod", con, tran);
			cit.Parameters.Add("@Kod", SqlDbType.NVarChar, 20).Value = k.LoyaltyKod;
			int? id = null; string? verzija = null; DateTime? datum = null;
			await using (var r = await cit.ExecuteReaderAsync())
			{
				if (await r.ReadAsync())
				{
					id = r.GetInt32(0);
					verzija = r["SaglasnostVerzija"] == DBNull.Value ? null : r["SaglasnostVerzija"].ToString();
					datum = r["SaglasnostDatum"] == DBNull.Value ? null : Convert.ToDateTime(r["SaglasnostDatum"]);
				}
			}

			if (id == null)
			{
				var novi = new SqlCommand(@"INSERT INTO LoyaltyKupci
					(Prodavnica, LoyaltyKod, Ime, Prezime, Telefon, Email, DatumRegistracije, SaglasnostDatum, SaglasnostVerzija, Aktivan, Anonimizovan, Korisnik, VremeIzmene, Bekap)
					VALUES (@Prodavnica, @Kod, @Ime, @Prezime, @Telefon, @Email, @DatumRegistracije, @SaglasnostDatum, @SaglasnostVerzija, @Aktivan, 0, @Korisnik, GETDATE(), 0);
					DECLARE @ID int = SCOPE_IDENTITY();
					INSERT INTO LoyaltyKupciIstorija (KupacID, Prodavnica, VremeIzmene, VrstaIzmene, Opis, Korisnik)
					VALUES (@ID, @Prodavnica, GETDATE(), 'KREIRANJE', @Opis, @Korisnik);", con, tran);
				novi.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				novi.Parameters.Add("@Kod", SqlDbType.NVarChar, 20).Value = k.LoyaltyKod;
				novi.Parameters.Add("@Ime", SqlDbType.NVarChar, 50).Value = (object?)k.Ime ?? DBNull.Value;
				novi.Parameters.Add("@Prezime", SqlDbType.NVarChar, 50).Value = (object?)k.Prezime ?? DBNull.Value;
				novi.Parameters.Add("@Telefon", SqlDbType.NVarChar, 30).Value = (object?)k.Telefon ?? DBNull.Value;
				novi.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object?)k.Email ?? DBNull.Value;
				novi.Parameters.Add("@DatumRegistracije", SqlDbType.DateTime).Value = k.DatumRegistracije;
				novi.Parameters.Add("@SaglasnostDatum", SqlDbType.DateTime).Value = (object?)k.SaglasnostDatum ?? DBNull.Value;
				novi.Parameters.Add("@SaglasnostVerzija", SqlDbType.NVarChar, 20).Value = (object?)k.SaglasnostVerzija ?? DBNull.Value;
				novi.Parameters.Add("@Aktivan", SqlDbType.Bit).Value = k.Aktivan;
				novi.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = (object?)k.Korisnik ?? "Aplikacija";
				novi.Parameters.Add("@Opis", SqlDbType.NVarChar, 1000).Value =
					$"Novi kupac {k.LoyaltyKod} iz aplikacije za telefon: {k.Ime} {k.Prezime}, telefon {k.Telefon ?? "-"}, e-mail {k.Email ?? "-"}, saglasnost {k.SaglasnostVerzija}";
				await novi.ExecuteNonQueryAsync();
				await tran.CommitAsync();
				return true;
			}

			// saglasnost prihvacena u aplikaciji upisuje se samo ako je novija od one u prodavnici
			bool novija = k.SaglasnostVerzija != null && k.SaglasnostVerzija != verzija
				&& k.SaglasnostDatum != null && (datum == null || k.SaglasnostDatum > datum);
			if (!novija)
			{
				await tran.RollbackAsync();
				return false;
			}
			var izmena = new SqlCommand(@"UPDATE LoyaltyKupci SET SaglasnostVerzija = @Verzija, SaglasnostDatum = @Datum,
					Korisnik = N'Aplikacija', VremeIzmene = GETDATE(), Bekap = 0 WHERE ID = @ID;
				INSERT INTO LoyaltyKupciIstorija (KupacID, Prodavnica, VremeIzmene, VrstaIzmene, Opis, Korisnik)
				VALUES (@ID, @Prodavnica, GETDATE(), 'SAGLASNOST', @Opis, N'Aplikacija');", con, tran);
			izmena.Parameters.Add("@Verzija", SqlDbType.NVarChar, 20).Value = k.SaglasnostVerzija;
			izmena.Parameters.Add("@Datum", SqlDbType.DateTime).Value = k.SaglasnostDatum;
			izmena.Parameters.Add("@ID", SqlDbType.Int).Value = id;
			izmena.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
			izmena.Parameters.Add("@Opis", SqlDbType.NVarChar, 1000).Value =
				$"Kupac je u aplikaciji prihvatio saglasnost verzija {k.SaglasnostVerzija} (ranije {verzija ?? "-"})";
			await izmena.ExecuteNonQueryAsync();
			await tran.CommitAsync();
			return true;
		}

		// ===== prodavnica -> centrala =====

		private async Task<long> CitajOznakuAsync(SqlConnection con, string tabela)
		{
			var cmd = new SqlCommand("SELECT CAST(PoslednjiRV AS bigint) FROM LoyaltySinhronizacija WHERE Tabela = @Tabela", con);
			cmd.Parameters.Add("@Tabela", SqlDbType.NVarChar, 50).Value = tabela;
			object? o = await cmd.ExecuteScalarAsync();
			return o == null || o == DBNull.Value ? 0 : Convert.ToInt64(o);
		}

		private async Task UpisiOznakuAsync(SqlConnection con, string tabela, byte[] oznaka)
		{
			var cmd = new SqlCommand(@"UPDATE LoyaltySinhronizacija SET PoslednjiRV = @RV, VremeSlanja = GETDATE() WHERE Tabela = @Tabela;
				IF @@ROWCOUNT = 0 INSERT INTO LoyaltySinhronizacija (Tabela, PoslednjiRV, VremeSlanja) VALUES (@Tabela, @RV, GETDATE());", con);
			cmd.Parameters.Add("@Tabela", SqlDbType.NVarChar, 50).Value = tabela;
			cmd.Parameters.Add("@RV", SqlDbType.Binary, 8).Value = oznaka;
			await cmd.ExecuteNonQueryAsync();
		}

		private static byte[] BigintUBajtove(long v)
		{
			byte[] b = BitConverter.GetBytes(v);
			if (BitConverter.IsLittleEndian) Array.Reverse(b);
			return b;
		}

		private void ObradiOdgovor(OdgovorCentrale? o, string sta, Rezultat rez)
		{
			if (o == null) throw new Exception($"centrala nije odgovorila ({sta})");
			if (o.Status != "OK") throw new Exception($"centrala ({sta}): {o.Message}");
			// redovi koji ni posle ponovnog pokusaja nisu upisani na centrali - samo se prijavljuju
			foreach (var g in o.Greske) rez.Greske.Add(g);
		}

		private async Task PosaljiBrisanjaAsync(Rezultat rez)
		{
			await using var con = new SqlConnection(konekcija);
			await con.OpenAsync();
			for (int krug = 0; krug < NajvisePaketaPoTabeli; krug++)
			{
				long poslednji = await CitajOznakuAsync(con, "Brisanja");
				// racun sa kog je kupac uklonjen pa ponovo dodat opet postoji - njegovo brisanje se ne salje
				// (ostale tabele imaju ID koji se ne ponavlja)
				var cmd = new SqlCommand(@"SELECT TOP 1000 b.ID, b.Tabela,
						CASE WHEN b.Tabela = 'LoyaltyRacuni' AND EXISTS (SELECT 1 FROM LoyaltyRacuni r
							WHERE CONCAT(r.Prodavnica, '|', r.Kasa, '|', r.Broj) = b.Kljuc) THEN -1 ELSE b.Prodavnica END AS Prodavnica,
						b.Kljuc
					FROM LoyaltyBrisanja b WHERE b.ID > @Posl ORDER BY b.ID", con);
				cmd.Parameters.Add("@Posl", SqlDbType.BigInt).Value = poslednji;
				var brisanja = new List<object>();
				long najveci = poslednji;
				await using (var r = await cmd.ExecuteReaderAsync())
				{
					while (await r.ReadAsync())
					{
						najveci = r.GetInt32(0);
						if (r.GetInt32(2) == prodavnica)
							brisanja.Add(new { Tabela = r.GetString(1), Kljuc = r.GetString(3) });
					}
				}
				if (najveci == poslednji) return;
				if (brisanja.Count > 0)
				{
					var o = await PozoviAsync<OdgovorCentrale>(HttpMethod.Post, "/paket", new { Brisanja = brisanja });
					ObradiOdgovor(o, "brisanja", rez);
					rez.Obrisano += brisanja.Count;
				}
				await UpisiOznakuAsync(con, "Brisanja", BigintUBajtove(najveci));
			}
		}

		private async Task PosaljiTabeluAsync(string tabela, string[] kolone, int paket, Rezultat rez)
		{
			await using var con = new SqlConnection(konekcija);
			await con.OpenAsync();
			for (int krug = 0; krug < NajvisePaketaPoTabeli; krug++)
			{
				// RV < MIN_ACTIVE_ROWVERSION(): ne uzimaju se redovi iz transakcija koje jos traju (inace bi mogli da se preskoce)
				var cmd = new SqlCommand($@"SELECT TOP (@Paket) {string.Join(", ", kolone.Select(k => "[" + k + "]"))}, RV
					FROM [{tabela}]
					WHERE Prodavnica = @Prodavnica AND RV > (SELECT ISNULL(MAX(PoslednjiRV), 0x0) FROM LoyaltySinhronizacija WHERE Tabela = @Tabela)
					  AND RV < MIN_ACTIVE_ROWVERSION()
					ORDER BY RV", con);
				cmd.Parameters.Add("@Paket", SqlDbType.Int).Value = paket;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Tabela", SqlDbType.NVarChar, 50).Value = tabela;
				cmd.CommandTimeout = 120;

				var redovi = new List<Dictionary<string, object?>>();
				byte[]? poslednjiRv = null;
				await using (var r = await cmd.ExecuteReaderAsync())
				{
					while (await r.ReadAsync())
					{
						var red = new Dictionary<string, object?>();
						foreach (var k in kolone) red[k] = r[k] == DBNull.Value ? null : r[k];
						redovi.Add(red);
						poslednjiRv = (byte[])r["RV"];
					}
				}
				if (redovi.Count == 0) return;

				var o = await PozoviAsync<OdgovorCentrale>(HttpMethod.Post, "/paket", new { Tabela = tabela, Redovi = redovi });
				ObradiOdgovor(o, tabela, rez);
				rez.Poslato += redovi.Count;
				await UpisiOznakuAsync(con, tabela, poslednjiRv!);
				if (redovi.Count < paket) return;
			}
		}
	}
}
