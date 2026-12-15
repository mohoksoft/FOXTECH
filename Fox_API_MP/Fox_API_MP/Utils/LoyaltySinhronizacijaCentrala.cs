using Fox_API_MP.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Globalization;
using System.Text.Json;

namespace Fox_API_MP.Models
{
	// Paket koji salje API prodavnice (LoyaltySinhronizacija): redovi jedne tabele i/ili brisanja.
	// Redovi su parovi kolona -> vrednost (iste kolone kao u bazi prodavnice).
	public class LoyaltySinhPaket
	{
		public string? Tabela { get; set; }
		public List<Dictionary<string, JsonElement>> Redovi { get; set; } = new();
		public List<LoyaltySinhBrisanje> Brisanja { get; set; } = new();
	}

	public class LoyaltySinhBrisanje
	{
		public string Tabela { get; set; } = "";
		public string Kljuc { get; set; } = "";    // ID, LoyaltyKod ili Prodavnica|Kasa|Broj za racune
	}

	public class LoyaltySinhOdgovor
	{
		public string Status { get; set; } = "OK";
		public string? Message { get; set; }
		public int Upisano { get; set; }
		public int Obrisano { get; set; }
		public List<string> Greske { get; set; } = new();
	}

	// Kupac koji je registrovan ili je prihvatio novu saglasnost u aplikaciji, a prodavnica ga jos nije preuzela
	public class LoyaltySinhKupac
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
		public string Verzija { get; set; } = "";   // RV reda na centrali (hex); potvrda vazi samo za tu verziju
	}

	public class LoyaltySinhPotvrda
	{
		public string LoyaltyKod { get; set; } = "";
		public string Verzija { get; set; } = "";
	}
}

namespace Fox_API_MP.Utils
{
	// Uskladjivanje loyalty podataka prodavnice i centrale (strana centrale).
	// Prodavnica salje izmenjene redove (po rowversion-u) i brisanja; centrala ih upisuje u svoju kopiju (S_... baza).
	// Kupce iz aplikacije prodavnica preuzima sa DajKupceZaProdavnicu i potvrdjuje sa PotvrdiKupce.
	public class LoyaltySinhronizacijaCentrala
	{
		// Tabele koje se kopiraju: kljuc i kolone (bez ID-a kupca, koji je na centrali svoj)
		public static readonly Dictionary<string, (string[] Kljuc, string[] Kolone)> Tabele = new()
		{
			["LoyaltyPeriodi"] = (new[] { "ID" }, new[] { "ID", "Prodavnica", "DatumOd", "DatumDo", "Korisnik", "VremeUnosa", "VremeIzmene" }),
			["LoyaltyNivoi"] = (new[] { "ID" }, new[] { "ID", "Prodavnica", "PeriodID", "Redosled", "Naziv", "PragTokena", "Popust", "VaziOd", "Aktivan", "Korisnik", "VremeUnosa" }),
			["LoyaltySaglasnosti"] = (new[] { "ID" }, new[] { "ID", "Prodavnica", "Verzija", "Naslov", "Tekst", "VaziOd", "Korisnik", "VremeUnosa", "VremeIzmene" }),
			["LoyaltyUputstva"] = (new[] { "ID" }, new[] { "ID", "Prodavnica", "Naslov", "Tekst", "Redosled", "Aktivan", "Korisnik", "VremeUnosa", "VremeIzmene" }),
			["LoyaltyPromo"] = (new[] { "ID" }, new[] { "ID", "Prodavnica", "Naslov", "Opis", "Slika", "SlikaTip", "Sirina", "Visina", "Redosled", "VaziOd", "VaziDo", "Aktivan", "Korisnik", "VremeUnosa", "VremeIzmene" }),
			["LoyaltyKupci"] = (new[] { "LoyaltyKod" }, new[] { "LoyaltyKod", "Prodavnica", "Ime", "Prezime", "Telefon", "Email", "DatumRegistracije", "SaglasnostDatum", "SaglasnostVerzija", "Aktivan", "Anonimizovan", "Korisnik", "VremeIzmene" }),
			["LoyaltyRacuni"] = (new[] { "Prodavnica", "Kasa", "Broj" }, new[] { "Prodavnica", "Kasa", "Broj", "KupacID", "LoyaltyKod", "LoyaltyNivo", "LoyaltyPopust", "Datum", "Transakcija", "Iznos", "Tokeni", "Kasir" })
		};

		private readonly Func<string> glavnaKonekcija;
		private readonly Func<string, string> konekcijaBaze;

		public LoyaltySinhronizacijaCentrala() : this(Globals.DajKonekcijuZaGlavnuBazu, Globals.DajKonekcijuZaBazuProdavnice) { }

		public LoyaltySinhronizacijaCentrala(Func<string> glavnaKonekcija, Func<string, string> konekcijaBaze)
		{
			this.glavnaKonekcija = glavnaKonekcija;
			this.konekcijaBaze = konekcijaBaze;
		}

		// Baza mora biti jedna od baza prodavnica iz sifarnika i mora imati loyalty tabele (skript 11). null = ne moze.
		public async Task<string?> KonekcijaAsync(string? nazivBaze)
		{
			if (string.IsNullOrWhiteSpace(nazivBaze)) return null;
			try
			{
				await using (var con = new SqlConnection(glavnaKonekcija()))
				{
					await con.OpenAsync();
					var cmd = new SqlCommand("SELECT COUNT(*) FROM SifarnikProdavnica WHERE NazivBaze = @NazivBaze", con);
					cmd.Parameters.Add("@NazivBaze", SqlDbType.NVarChar, 128).Value = nazivBaze.Trim();
					if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 0) return null;
				}
				string kon = konekcijaBaze(nazivBaze.Trim());
				await using (var con = new SqlConnection(kon))
				{
					await con.OpenAsync();
					var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.LoyaltyKupci', 'U') IS NULL OR COL_LENGTH('dbo.LoyaltyKupci', 'ZaProdavnicu') IS NULL THEN 0 ELSE 1 END", con);
					if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 0) return null;
				}
				return kon;
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Loyalty sinhronizacija - baza {nazivBaze}: {ex.Message}");
				return null;
			}
		}

		// Tipovi kolona tabele na centrali (za pretvaranje JSON vrednosti)
		private static async Task<Dictionary<string, string>> TipoviKolonaAsync(SqlConnection con, string tabela)
		{
			var tipovi = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			var cmd = new SqlCommand(@"SELECT c.name, t.name FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
				WHERE c.object_id = OBJECT_ID(@Tabela)", con);
			cmd.Parameters.Add("@Tabela", SqlDbType.NVarChar, 128).Value = "dbo." + tabela;
			await using var r = await cmd.ExecuteReaderAsync();
			while (await r.ReadAsync()) tipovi[r.GetString(0)] = r.GetString(1);
			return tipovi;
		}

		private static object Vrednost(JsonElement e, string tip)
		{
			if (e.ValueKind == JsonValueKind.Null || e.ValueKind == JsonValueKind.Undefined) return DBNull.Value;
			string s() => e.ValueKind == JsonValueKind.String ? e.GetString()! : e.GetRawText();
			switch (tip)
			{
				case "int": return e.ValueKind == JsonValueKind.Number ? e.GetInt32() : int.Parse(s(), CultureInfo.InvariantCulture);
				case "tinyint": return e.ValueKind == JsonValueKind.Number ? e.GetByte() : byte.Parse(s(), CultureInfo.InvariantCulture);
				case "bit":
					if (e.ValueKind == JsonValueKind.True) return true;
					if (e.ValueKind == JsonValueKind.False) return false;
					return s() == "1" || s().Equals("true", StringComparison.OrdinalIgnoreCase);
				case "decimal": return e.ValueKind == JsonValueKind.Number ? e.GetDecimal() : decimal.Parse(s(), CultureInfo.InvariantCulture);
				case "date":
				case "datetime": return DateTime.Parse(s(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
				case "varbinary": return Convert.FromBase64String(s());
				default: return s();
			}
		}

		private static SqlCommand Komanda(SqlConnection con, string tabela, string[] kljuc, string[] kolone, Dictionary<string, JsonElement> red, Dictionary<string, string> tipovi)
		{
			var cmd = new SqlCommand { Connection = con };
			var prisutne = kolone.Where(k => red.ContainsKey(k) || red.Keys.Any(x => x.Equals(k, StringComparison.OrdinalIgnoreCase))).ToArray();
			foreach (var k in kljuc)
				if (!prisutne.Contains(k)) throw new Exception($"{tabela}: nedostaje kljuc {k}");
			foreach (var k in prisutne)
			{
				var e = red.First(x => x.Key.Equals(k, StringComparison.OrdinalIgnoreCase)).Value;
				cmd.Parameters.AddWithValue("@" + k, Vrednost(e, tipovi.TryGetValue(k, out var t) ? t : "nvarchar"));
			}
			string uslov = string.Join(" AND ", kljuc.Select(k => $"[{k}] = @{k}"));
			var izmene = prisutne.Where(k => !kljuc.Contains(k)).ToList();

			if (tabela == "LoyaltyKupci")
			{
				// dok prodavnica ne preuzme saglasnost prihvacenu u aplikaciji, saglasnost na centrali se ne menja
				string Set(string k) => k is "SaglasnostDatum" or "SaglasnostVerzija"
					? $"[{k}] = CASE WHEN ZaProdavnicu = 1 THEN [{k}] ELSE @{k} END"
					: $"[{k}] = @{k}";
				cmd.CommandText = $@"UPDATE LoyaltyKupci SET {string.Join(", ", izmene.Select(Set))} WHERE {uslov};
					IF @@ROWCOUNT = 0
						INSERT INTO LoyaltyKupci ({string.Join(", ", prisutne.Select(k => $"[{k}]"))}, Bekap, ZaProdavnicu)
						VALUES ({string.Join(", ", prisutne.Select(k => "@" + k))}, 0, 0);";
			}
			else
			{
				string set = izmene.Count == 0 ? $"[{kljuc[0]}] = [{kljuc[0]}]" : string.Join(", ", izmene.Select(k => $"[{k}] = @{k}"));
				cmd.CommandText = $@"UPDATE [{tabela}] SET {set} WHERE {uslov};
					IF @@ROWCOUNT = 0
						INSERT INTO [{tabela}] ({string.Join(", ", prisutne.Select(k => $"[{k}]"))})
						VALUES ({string.Join(", ", prisutne.Select(k => "@" + k))});";
			}
			return cmd;
		}

		// Prijem paketa iz prodavnice: prvo brisanja, pa redovi tabele.
		// Svaki red se upisuje posebno; red koji ne prodje ponavlja se jos jednom na kraju
		// (npr. dva kupca su zamenila e-mail adrese), a ako ni tada ne prodje - vraca se u Greske.
		public async Task<LoyaltySinhOdgovor> PrimiAsync(string konekcija, LoyaltySinhPaket paket)
		{
			var odg = new LoyaltySinhOdgovor();
			await using var con = new SqlConnection(konekcija);
			await con.OpenAsync();

			foreach (var b in paket.Brisanja ?? new())
			{
				if (!Tabele.TryGetValue(b.Tabela ?? "", out var spec)) { odg.Greske.Add($"Nepoznata tabela za brisanje: {b.Tabela}"); continue; }
				string[] delovi = (b.Kljuc ?? "").Split('|');
				if (delovi.Length != spec.Kljuc.Length) { odg.Greske.Add($"{b.Tabela}: neispravan kljuc {b.Kljuc}"); continue; }
				var cmd = new SqlCommand($"DELETE FROM [{b.Tabela}] WHERE {string.Join(" AND ", spec.Kljuc.Select(k => $"[{k}] = @{k}"))}", con);
				for (int i = 0; i < delovi.Length; i++)
					cmd.Parameters.AddWithValue("@" + spec.Kljuc[i], spec.Kljuc[i] == "LoyaltyKod" ? delovi[i] : int.Parse(delovi[i], CultureInfo.InvariantCulture));
				// kupci se ne brisu (prodavnica ih anonimizuje); ako ipak stigne, brise se samo kupac koji nije iz aplikacije na cekanju
				if (b.Tabela == "LoyaltyKupci") cmd.CommandText += " AND ZaProdavnicu = 0";
				odg.Obrisano += await cmd.ExecuteNonQueryAsync();
			}

			if (!string.IsNullOrEmpty(paket.Tabela) && paket.Redovi?.Count > 0)
			{
				if (!Tabele.TryGetValue(paket.Tabela, out var spec))
				{
					odg.Status = "Error";
					odg.Message = "Nepoznata tabela: " + paket.Tabela;
					return odg;
				}
				var tipovi = await TipoviKolonaAsync(con, paket.Tabela);
				var neuspeli = new List<Dictionary<string, JsonElement>>();
				for (int prolaz = 1; prolaz <= 2; prolaz++)
				{
					var redovi = prolaz == 1 ? paket.Redovi : neuspeli.ToList();
					neuspeli.Clear();
					foreach (var red in redovi)
					{
						try
						{
							await Komanda(con, paket.Tabela, spec.Kljuc, spec.Kolone, red, tipovi).ExecuteNonQueryAsync();
							odg.Upisano++;
						}
						catch (Exception ex)
						{
							neuspeli.Add(red);
							if (prolaz == 2)
							{
								string kljuc = string.Join("|", spec.Kljuc.Select(k => red.FirstOrDefault(x => x.Key.Equals(k, StringComparison.OrdinalIgnoreCase)).Value.ToString()));
								odg.Greske.Add($"{paket.Tabela} {kljuc}: {ex.Message}");
							}
						}
					}
					if (neuspeli.Count == 0) break;
				}
			}

			if (odg.Greske.Count > 0) odg.Message = $"Upisano {odg.Upisano}, obrisano {odg.Obrisano}, gresaka {odg.Greske.Count}";
			return odg;
		}

		// Kupci iz aplikacije koje prodavnica jos nije preuzela (nova registracija ili nova saglasnost)
		public async Task<List<LoyaltySinhKupac>> DajKupceZaProdavnicuAsync(string konekcija)
		{
			var lista = new List<LoyaltySinhKupac>();
			await using var con = new SqlConnection(konekcija);
			await con.OpenAsync();
			var cmd = new SqlCommand(@"SELECT TOP 500 LoyaltyKod, Prodavnica, Ime, Prezime, Telefon, Email, DatumRegistracije,
					SaglasnostDatum, SaglasnostVerzija, Aktivan, Korisnik, CONVERT(varchar(18), RV, 1) AS Verzija
				FROM LoyaltyKupci WHERE ZaProdavnicu = 1 AND Anonimizovan = 0 ORDER BY ID", con);
			await using var r = await cmd.ExecuteReaderAsync();
			while (await r.ReadAsync())
			{
				string? T(string k) => r[k] == DBNull.Value ? null : r[k].ToString();
				lista.Add(new LoyaltySinhKupac
				{
					LoyaltyKod = T("LoyaltyKod") ?? "",
					Prodavnica = Convert.ToInt32(r["Prodavnica"]),
					Ime = T("Ime"),
					Prezime = T("Prezime"),
					Telefon = T("Telefon"),
					Email = T("Email"),
					DatumRegistracije = Convert.ToDateTime(r["DatumRegistracije"]),
					SaglasnostDatum = r["SaglasnostDatum"] == DBNull.Value ? null : Convert.ToDateTime(r["SaglasnostDatum"]),
					SaglasnostVerzija = T("SaglasnostVerzija"),
					Aktivan = Convert.ToBoolean(r["Aktivan"]),
					Korisnik = T("Korisnik"),
					Verzija = T("Verzija") ?? ""
				});
			}
			return lista;
		}

		// Prodavnica je preuzela kupce: oznaka se skida samo ako se red u medjuvremenu nije menjao (ista verzija)
		public async Task<int> PotvrdiKupceAsync(string konekcija, List<LoyaltySinhPotvrda> potvrde)
		{
			int broj = 0;
			await using var con = new SqlConnection(konekcija);
			await con.OpenAsync();
			foreach (var p in potvrde ?? new())
			{
				var cmd = new SqlCommand(@"UPDATE LoyaltyKupci SET ZaProdavnicu = 0
					WHERE LoyaltyKod = @Kod AND ZaProdavnicu = 1 AND CONVERT(varchar(18), RV, 1) = @Verzija", con);
				cmd.Parameters.Add("@Kod", SqlDbType.NVarChar, 20).Value = p.LoyaltyKod ?? "";
				cmd.Parameters.Add("@Verzija", SqlDbType.VarChar, 18).Value = p.Verzija ?? "";
				broj += await cmd.ExecuteNonQueryAsync();
			}
			return broj;
		}
	}
}
