using Fox_API_MP.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Fox_API_MP.Utils
{
	// Slanje koda mejlom (u radu: LoyaltyMejl preko SMTP naloga iz appsettings.json, sekcija Email)
	public interface ILoyaltyMejl
	{
		Task PosaljiAsync(string zaKoga, string naslov, string html);
	}

	// Prijavljen kupac (iz tokena)
	public class LoyaltyAppKorisnik
	{
		public int Prodavnica { get; set; }
		public string Konekcija { get; set; } = "";
		public int KupacId { get; set; }
		public int UredjajId { get; set; }
	}

	// Pravila aplikacije za telefon (FOX_Loyalty_Android) na centralnom serveru.
	// Podaci su u bazi prodavnice na centrali (S_..., naziv u ChainShop.SifarnikProdavnica.NazivBaze),
	// tabele iz skripta 11_Centrala_Loyalty.sql. Pravila za kupca su ista kao u API-ju prodavnice
	// (SnimiLoyaltyKupca, IzracunajStanjeKupca).
	public class LoyaltyAppServis
	{
		public const int KodVaziMinuta = 10;
		public const int NajviseGresaka = 5;          // pogresnih unosa koda po zahtevu
		public const int NajviseSlanja = 3;           // slanja koda po zahtevu (prvo + 2 ponovljena)
		public const int ZahtevaPoEmailuNaSat = 5;
		public const int ZahtevaPoIpNaSat = 20;
		public const int SekundiIzmedjuSlanja = 30;
		public const int PomakKodaAplikacije = 5000000;   // kod kupca iz aplikacije = FXK + prodavnica + (5000000 + ID)
		public const string KorisnikAplikacija = "Aplikacija";

		private const string PorukaPrijavaNeVazi = "Prijava više ne važi. Prijavite se ponovo.";

		private readonly Func<string> glavnaKonekcija;
		private readonly Func<string, string> konekcijaBaze;
		private readonly ILoyaltyMejl mejl;

		public LoyaltyAppServis(ILoyaltyMejl mejl)
			: this(Globals.DajKonekcijuZaGlavnuBazu, Globals.DajKonekcijuZaBazuProdavnice, mejl) { }

		public LoyaltyAppServis(Func<string> glavnaKonekcija, Func<string, string> konekcijaBaze, ILoyaltyMejl mejl)
		{
			this.glavnaKonekcija = glavnaKonekcija;
			this.konekcijaBaze = konekcijaBaze;
			this.mejl = mejl;
		}

		// ===================== Prodavnica =====================

		private class ProdavnicaZapis
		{
			public int Sifra;
			public string Naziv = "";
			public string? Mesto;
			public string Konekcija = "";
		}

		// Prodavnica je u programu lojalnosti ako postoji u sifarniku, ima bazu na centrali i u njoj loyalty tabele
		private async Task<ProdavnicaZapis?> NadjiProdavnicuAsync(int sifra)
		{
			if (sifra <= 0) return null;
			ProdavnicaZapis? p = null;
			try
			{
				await using (var con = new SqlConnection(glavnaKonekcija()))
				{
					await con.OpenAsync();
					var cmd = new SqlCommand("SELECT Naziv, Mesto, NazivBaze FROM SifarnikProdavnica WHERE Sifra = @Sifra", con);
					cmd.Parameters.Add("@Sifra", SqlDbType.Int).Value = sifra;
					await using var r = await cmd.ExecuteReaderAsync();
					if (await r.ReadAsync() && r["NazivBaze"] != DBNull.Value && r["NazivBaze"].ToString()!.Trim() != "")
					{
						p = new ProdavnicaZapis
						{
							Sifra = sifra,
							Naziv = r["Naziv"]?.ToString() ?? "",
							Mesto = r["Mesto"] == DBNull.Value ? null : r["Mesto"].ToString(),
							Konekcija = konekcijaBaze(r["NazivBaze"].ToString()!.Trim())
						};
					}
				}
				if (p == null) return null;

				await using (var con = new SqlConnection(p.Konekcija))
				{
					await con.OpenAsync();
					var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.LoyaltyKupci', 'U') IS NULL OR OBJECT_ID('dbo.LoyaltyAppUredjaji', 'U') IS NULL THEN 0 ELSE 1 END", con);
					if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 0) return null;
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Loyalty app - prodavnica {sifra}: {ex.Message}");
				return null;
			}
			return p;
		}

		private static LoyaltyRezultat<T> NemaProdavnice<T>() =>
			LoyaltyRezultat<T>.Greska(404, "Prodavnica ne postoji ili nije u programu lojalnosti.");

		public async Task<LoyaltyRezultat<LoyaltyProdavnicaInfo>> DajProdavnicuAsync(int sifra)
		{
			var p = await NadjiProdavnicuAsync(sifra);
			if (p == null) return NemaProdavnice<LoyaltyProdavnicaInfo>();
			return LoyaltyRezultat<LoyaltyProdavnicaInfo>.Ok(new LoyaltyProdavnicaInfo { Sifra = p.Sifra, Naziv = p.Naziv, Mesto = p.Mesto });
		}

		// ===================== Saglasnost =====================

		// Vazeca verzija: najveci VaziOd koji je vec nastupio (isto kao DajVazecuLoyaltySaglasnost u prodavnici)
		private static async Task<LoyaltyAppSaglasnost?> VazecaSaglasnostAsync(SqlConnection con, int prodavnica, SqlTransaction? tran = null)
		{
			var cmd = new SqlCommand(@"SELECT TOP 1 Verzija, Naslov, Tekst, VaziOd FROM LoyaltySaglasnosti
				WHERE Prodavnica = @Prodavnica AND VaziOd <= GETDATE() ORDER BY VaziOd DESC, ID DESC", con, tran);
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
			await using var r = await cmd.ExecuteReaderAsync();
			return await r.ReadAsync() ? CitajSaglasnost(r) : null;
		}

		private static LoyaltyAppSaglasnost CitajSaglasnost(SqlDataReader r) => new LoyaltyAppSaglasnost
		{
			Verzija = r["Verzija"].ToString() ?? "",
			Naslov = r["Naslov"].ToString() ?? "",
			Tekst = r["Tekst"].ToString() ?? "",
			VaziOd = Convert.ToDateTime(r["VaziOd"])
		};

		public async Task<LoyaltyRezultat<LoyaltyAppSaglasnost>> DajSaglasnostAsync(int prodavnica)
		{
			var p = await NadjiProdavnicuAsync(prodavnica);
			if (p == null) return NemaProdavnice<LoyaltyAppSaglasnost>();
			await using var con = new SqlConnection(p.Konekcija);
			await con.OpenAsync();
			var s = await VazecaSaglasnostAsync(con, prodavnica);
			if (s == null) return LoyaltyRezultat<LoyaltyAppSaglasnost>.Greska(404, "Prodavnica još nema tekst saglasnosti. Registracija trenutno nije moguća.");
			return LoyaltyRezultat<LoyaltyAppSaglasnost>.Ok(s);
		}

		// ===================== Pomocne =====================

		// Telefon kao cifre (sa + ako je unet). null = nije unet; "" = neispravan. Isto kao u API-ju prodavnice.
		public static string? NormalizujTelefon(string? telefon)
		{
			if (string.IsNullOrWhiteSpace(telefon)) return null;
			string t = telefon.Trim();
			string cifre = new string(t.Where(char.IsDigit).ToArray());
			if (cifre.Length < 6 || cifre.Length > 15) return "";
			return (t.StartsWith("+") ? "+" : "") + cifre;
		}

		// E-mail malim slovima. null = nije unet; "" = neispravan. Isto kao u API-ju prodavnice.
		public static string? NormalizujEmail(string? email)
		{
			if (string.IsNullOrWhiteSpace(email)) return null;
			string e = email.Trim().ToLowerInvariant();
			return Regex.IsMatch(e, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") ? e : "";
		}

		public static string KodKupcaIzAplikacije(int prodavnica, int id) =>
			"FXK" + prodavnica.ToString("D3") + (PomakKodaAplikacije + id).ToString("D7");

		// a****@primer.rs
		public static string MaskirajEmail(string email)
		{
			int at = email.IndexOf('@');
			if (at <= 0) return "****";
			return email.Substring(0, 1) + "****" + email.Substring(at);
		}

		private static string Hash(string tekst) =>
			Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(tekst)));

		private static string HashKoda(string zahtevId, string kod) => Hash(zahtevId + ":" + kod);

		private static string NoviKod() => RandomNumberGenerator.GetInt32(0, 1000000).ToString("D6");

		// Token i ZahtevId pocinju sifrom prodavnice (101.xxxx), da server zna u kojoj bazi da ih trazi
		private static string NoviToken(int prodavnica) =>
			prodavnica + "." + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

		private static string NoviZahtevId(int prodavnica) => prodavnica + "." + Guid.NewGuid().ToString("N");

		private static int ProdavnicaIz(string? vrednost)
		{
			if (string.IsNullOrWhiteSpace(vrednost)) return 0;
			int tacka = vrednost.IndexOf('.');
			return tacka > 0 && int.TryParse(vrednost.Substring(0, tacka), out int p) ? p : 0;
		}

		private static string Skrati(string? tekst, int duzina)
		{
			string t = (tekst ?? "").Trim();
			return t.Length > duzina ? t.Substring(0, duzina) : t;
		}

		private async Task<bool> PosaljiKodAsync(string email, string kod)
		{
			try
			{
				await mejl.PosaljiAsync(email, "FOX Lojalnost – kod za potvrdu",
					$"<p>Vaš kod je <b style=\"font-size:20px\">{kod}</b>.</p>" +
					$"<p>Važi {KodVaziMinuta} minuta. Ako niste tražili kod, zanemarite ovu poruku.</p>");
				return true;
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Loyalty app - slanje koda na {email}: {ex.Message}");
				return false;
			}
		}

		// ===================== Registracija i prijava (bez tokena) =====================

		// Ogranicenje broja zahteva po e-mailu i po IP adresi (poslednjih sat vremena). null = moze.
		private static async Task<string?> PrevisezahtevaAsync(SqlConnection con, int prodavnica, string email, string? ip)
		{
			var cmd = new SqlCommand(@"SELECT
				(SELECT COUNT(*) FROM LoyaltyAppZahtevi WHERE Prodavnica = @Prodavnica AND Email = @Email AND Vreme > DATEADD(HOUR, -1, GETDATE())),
				(SELECT COUNT(*) FROM LoyaltyAppZahtevi WHERE @IP IS NOT NULL AND IP = @IP AND Vreme > DATEADD(HOUR, -1, GETDATE()))", con);
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
			cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
			cmd.Parameters.Add("@IP", SqlDbType.NVarChar, 50).Value = (object?)ip ?? DBNull.Value;
			await using var r = await cmd.ExecuteReaderAsync();
			await r.ReadAsync();
			if (r.GetInt32(0) >= ZahtevaPoEmailuNaSat) return "Previše zahteva za ovu e-mail adresu. Pokušajte ponovo za sat vremena.";
			if (r.GetInt32(1) >= ZahtevaPoIpNaSat) return "Previše zahteva. Pokušajte ponovo kasnije.";
			return null;
		}

		// Telefon / e-mail vec postoje kod nekog kupca prodavnice -> poruka, inace null
		private static async Task<string?> DuplikatAsync(SqlConnection con, SqlTransaction? tran, int prodavnica, string email, string? telefon)
		{
			var cmd = new SqlCommand(@"SELECT TOP 1 CASE WHEN Email = @Email THEN 1 ELSE 0 END AS IstiEmail
				FROM LoyaltyKupci
				WHERE Prodavnica = @Prodavnica AND (Email = @Email OR (@Telefon IS NOT NULL AND Telefon = @Telefon))
				ORDER BY CASE WHEN Email = @Email THEN 0 ELSE 1 END", con, tran);
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
			cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
			cmd.Parameters.Add("@Telefon", SqlDbType.NVarChar, 30).Value = (object?)telefon ?? DBNull.Value;
			object? o = await cmd.ExecuteScalarAsync();
			if (o == null || o == DBNull.Value) return null;
			return Convert.ToInt32(o) == 1
				? "Ova e-mail adresa je već registrovana. Izaberite Prijava postojećeg kupca."
				: "Ovaj broj telefona je već registrovan. Izaberite Prijava postojećeg kupca.";
		}

		private async Task<LoyaltyRezultat<LoyaltyAppKodPoslat>> UpisiZahtevISaljiAsync(SqlConnection con, string vrsta, int prodavnica,
			int? kupacId, string ime, string prezime, string? telefon, string email, string? verzija, string? uredjaj, string? ip)
		{
			string zahtevId = NoviZahtevId(prodavnica);
			string kod = NoviKod();
			var cmd = new SqlCommand(@"INSERT INTO LoyaltyAppZahtevi
				(ZahtevId, Vrsta, Prodavnica, KupacID, Ime, Prezime, Telefon, Email, SaglasnostVerzija, Uredjaj, KodHash, VaziDo, BrojPokusaja, BrojSlanja, Iskoriscen, Vreme, IP)
				VALUES (@ZahtevId, @Vrsta, @Prodavnica, @KupacID, @Ime, @Prezime, @Telefon, @Email, @Verzija, @Uredjaj, @KodHash,
				        DATEADD(MINUTE, @Minuta, GETDATE()), 0, 1, 0, GETDATE(), @IP)", con);
			cmd.Parameters.Add("@ZahtevId", SqlDbType.NVarChar, 64).Value = zahtevId;
			cmd.Parameters.Add("@Vrsta", SqlDbType.NVarChar, 20).Value = vrsta;
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
			cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = (object?)kupacId ?? DBNull.Value;
			cmd.Parameters.Add("@Ime", SqlDbType.NVarChar, 50).Value = ime;
			cmd.Parameters.Add("@Prezime", SqlDbType.NVarChar, 50).Value = prezime;
			cmd.Parameters.Add("@Telefon", SqlDbType.NVarChar, 30).Value = (object?)telefon ?? DBNull.Value;
			cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
			cmd.Parameters.Add("@Verzija", SqlDbType.NVarChar, 20).Value = (object?)verzija ?? DBNull.Value;
			cmd.Parameters.Add("@Uredjaj", SqlDbType.NVarChar, 200).Value = (object?)uredjaj ?? DBNull.Value;
			cmd.Parameters.Add("@KodHash", SqlDbType.NVarChar, 64).Value = HashKoda(zahtevId, kod);
			cmd.Parameters.Add("@Minuta", SqlDbType.Int).Value = KodVaziMinuta;
			cmd.Parameters.Add("@IP", SqlDbType.NVarChar, 50).Value = (object?)ip ?? DBNull.Value;
			await cmd.ExecuteNonQueryAsync();

			if (!await PosaljiKodAsync(email, kod))
			{
				var brisi = new SqlCommand("DELETE FROM LoyaltyAppZahtevi WHERE ZahtevId = @ZahtevId", con);
				brisi.Parameters.Add("@ZahtevId", SqlDbType.NVarChar, 64).Value = zahtevId;
				await brisi.ExecuteNonQueryAsync();
				return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(503, "Kod nije mogao da se pošalje na e-mail. Pokušajte ponovo malo kasnije.");
			}

			return LoyaltyRezultat<LoyaltyAppKodPoslat>.Ok(new LoyaltyAppKodPoslat
			{
				ZahtevId = zahtevId,
				Email = MaskirajEmail(email),
				VaziMinuta = KodVaziMinuta
			});
		}

		// Registracija: proverava podatke kao snimiloyaltykupca u prodavnici, pamti zahtev i salje kod.
		// Kupac se upisuje tek posle tacnog koda (Verifikacija).
		public async Task<LoyaltyRezultat<LoyaltyAppKodPoslat>> RegistracijaAsync(LoyaltyAppRegistracija? model, string? ip)
		{
			if (model == null) return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Nisu poslati podaci za registraciju.");
			var p = await NadjiProdavnicuAsync(model.Prodavnica);
			if (p == null) return NemaProdavnice<LoyaltyAppKodPoslat>();

			string ime = (model.Ime ?? "").Trim();
			string prezime = (model.Prezime ?? "").Trim();
			string? telefon = NormalizujTelefon(model.Telefon);
			string? email = NormalizujEmail(model.Email);

			if (ime == "" || prezime == "") return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Ime i prezime su obavezni.");
			if (ime.Length > 50 || prezime.Length > 50) return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Ime i prezime mogu imati najviše 50 znakova.");
			if (email == null) return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Unesite e-mail adresu. Na nju stiže kod za potvrdu.");
			if (email == "") return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "E-mail nije ispravan.");
			if (email.Length > 100) return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "E-mail može imati najviše 100 znakova.");
			if (telefon == "") return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Telefon nije ispravan (treba da ima od 6 do 15 cifara).");
			if (string.IsNullOrWhiteSpace(model.SaglasnostVerzija))
				return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Za registraciju je potrebno da prihvatite saglasnost za obradu podataka o ličnosti.");

			await using var con = new SqlConnection(p.Konekcija);
			await con.OpenAsync();

			var vazeca = await VazecaSaglasnostAsync(con, p.Sifra);
			if (vazeca == null)
				return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Prodavnica još nema tekst saglasnosti. Registracija trenutno nije moguća.");
			if (vazeca.Verzija != model.SaglasnostVerzija.Trim())
				return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Uslovi korišćenja su u međuvremenu izmenjeni. Vratite se korak nazad i pročitajte ih ponovo.");

			string? previse = await PrevisezahtevaAsync(con, p.Sifra, email, ip);
			if (previse != null) return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(429, previse);

			string? duplikat = await DuplikatAsync(con, null, p.Sifra, email, telefon);
			if (duplikat != null) return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(409, duplikat);

			return await UpisiZahtevISaljiAsync(con, "REGISTRACIJA", p.Sifra, null, ime, prezime, telefon, email,
				vazeca.Verzija, Skrati(model.Uredjaj, 200), ip);
		}

		// Prijava postojeceg kupca (upisan u prodavnici ili na drugom telefonu) po prodavnici i e-mailu
		public async Task<LoyaltyRezultat<LoyaltyAppKodPoslat>> PrijavaAsync(LoyaltyAppPrijava? model, string? ip)
		{
			if (model == null) return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Nisu poslati podaci za prijavu.");
			var p = await NadjiProdavnicuAsync(model.Prodavnica);
			if (p == null) return NemaProdavnice<LoyaltyAppKodPoslat>();

			string? email = NormalizujEmail(model.Email);
			if (email == null) return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Unesite e-mail adresu.");
			if (email == "") return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "E-mail nije ispravan.");

			await using var con = new SqlConnection(p.Konekcija);
			await con.OpenAsync();

			string? previse = await PrevisezahtevaAsync(con, p.Sifra, email, ip);
			if (previse != null) return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(429, previse);

			var cmd = new SqlCommand(@"SELECT TOP 1 ID, Ime, Prezime FROM LoyaltyKupci
				WHERE Prodavnica = @Prodavnica AND Email = @Email AND Anonimizovan = 0", con);
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = p.Sifra;
			cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
			int kupacId; string ime, prezime;
			await using (var r = await cmd.ExecuteReaderAsync())
			{
				if (!await r.ReadAsync())
				{
					// i neuspela prijava se broji (ogranicenje pokusaja po e-mailu / IP adresi)
					r.Close();
					var zapis = new SqlCommand(@"INSERT INTO LoyaltyAppZahtevi (ZahtevId, Vrsta, Prodavnica, Email, KodHash, VaziDo, Iskoriscen, IP)
						VALUES (@ZahtevId, 'PRIJAVA', @Prodavnica, @Email, '', GETDATE(), 1, @IP)", con);
					zapis.Parameters.Add("@ZahtevId", SqlDbType.NVarChar, 64).Value = NoviZahtevId(p.Sifra);
					zapis.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = p.Sifra;
					zapis.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
					zapis.Parameters.Add("@IP", SqlDbType.NVarChar, 50).Value = (object?)ip ?? DBNull.Value;
					await zapis.ExecuteNonQueryAsync();
					return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(404, "Ne postoji kupac sa ovom e-mail adresom u prodavnici.");
				}
				kupacId = r.GetInt32(0);
				ime = r["Ime"] == DBNull.Value ? "" : r["Ime"].ToString()!;
				prezime = r["Prezime"] == DBNull.Value ? "" : r["Prezime"].ToString()!;
			}

			return await UpisiZahtevISaljiAsync(con, "PRIJAVA", p.Sifra, kupacId, ime, prezime, null, email, null, Skrati(model.Uredjaj, 200), ip);
		}

		private class ZahtevZapis
		{
			public string ZahtevId = "";
			public string Vrsta = "";
			public int Prodavnica;
			public int? KupacId;
			public string Ime = "", Prezime = "", Email = "";
			public string? Telefon, SaglasnostVerzija, Uredjaj;
			public string KodHash = "";
			public DateTime VaziDo;
			public int BrojPokusaja, BrojSlanja;
			public bool Iskoriscen;
			public bool Istekao;
		}

		private static async Task<ZahtevZapis?> CitajZahtevAsync(SqlConnection con, SqlTransaction? tran, string zahtevId)
		{
			var cmd = new SqlCommand(@"SELECT *, CASE WHEN VaziDo < GETDATE() THEN 1 ELSE 0 END AS Istekao
				FROM LoyaltyAppZahtevi WITH (UPDLOCK, ROWLOCK) WHERE ZahtevId = @ZahtevId", con, tran);
			cmd.Parameters.Add("@ZahtevId", SqlDbType.NVarChar, 64).Value = zahtevId;
			await using var r = await cmd.ExecuteReaderAsync();
			if (!await r.ReadAsync()) return null;
			string? T(string k) => r[k] == DBNull.Value ? null : r[k].ToString();
			return new ZahtevZapis
			{
				ZahtevId = zahtevId,
				Vrsta = T("Vrsta") ?? "",
				Prodavnica = Convert.ToInt32(r["Prodavnica"]),
				KupacId = r["KupacID"] == DBNull.Value ? null : Convert.ToInt32(r["KupacID"]),
				Ime = T("Ime") ?? "",
				Prezime = T("Prezime") ?? "",
				Telefon = T("Telefon"),
				Email = T("Email") ?? "",
				SaglasnostVerzija = T("SaglasnostVerzija"),
				Uredjaj = T("Uredjaj"),
				KodHash = T("KodHash") ?? "",
				VaziDo = Convert.ToDateTime(r["VaziDo"]),
				BrojPokusaja = Convert.ToInt32(r["BrojPokusaja"]),
				BrojSlanja = Convert.ToInt32(r["BrojSlanja"]),
				Iskoriscen = Convert.ToBoolean(r["Iskoriscen"]),
				Istekao = Convert.ToInt32(r["Istekao"]) == 1
			};
		}

		private async Task<(ProdavnicaZapis? p, LoyaltyRezultat<T>? greska)> ProdavnicaZahtevaAsync<T>(string? zahtevId)
		{
			int prodavnica = ProdavnicaIz(zahtevId);
			var p = prodavnica > 0 ? await NadjiProdavnicuAsync(prodavnica) : null;
			if (p == null) return (null, LoyaltyRezultat<T>.Greska(400, "Zahtev ne postoji ili je istekao. Počnite ponovo."));
			return (p, null);
		}

		// Novi kod za isti zahtev (najvise 3 slanja po zahtevu, najmanje 30 sekundi izmedju slanja)
		public async Task<LoyaltyRezultat<LoyaltyAppKodPoslat>> PonoviKodAsync(string? zahtevId)
		{
			var (p, greska) = await ProdavnicaZahtevaAsync<LoyaltyAppKodPoslat>(zahtevId);
			if (p == null) return greska!;

			await using var con = new SqlConnection(p.Konekcija);
			await con.OpenAsync();
			var z = await CitajZahtevAsync(con, null, zahtevId!);
			if (z == null || z.Iskoriscen || z.KodHash == "")
				return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(400, "Zahtev ne postoji ili je istekao. Počnite ponovo.");
			if (z.BrojSlanja >= NajviseSlanja)
				return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(429, "Kod je već poslat tri puta. Vratite se na početak i pokušajte ponovo.");
			DateTime poslednjeSlanje = z.VaziDo.AddMinutes(-KodVaziMinuta);
			var sada = Convert.ToDateTime(await new SqlCommand("SELECT GETDATE()", con).ExecuteScalarAsync());
			if (sada < poslednjeSlanje.AddSeconds(SekundiIzmedjuSlanja))
				return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(429, "Sačekajte malo pre novog slanja koda.");

			string kod = NoviKod();
			var cmd = new SqlCommand(@"UPDATE LoyaltyAppZahtevi
				SET KodHash = @KodHash, VaziDo = DATEADD(MINUTE, @Minuta, GETDATE()), BrojPokusaja = 0, BrojSlanja = BrojSlanja + 1
				WHERE ZahtevId = @ZahtevId", con);
			cmd.Parameters.Add("@KodHash", SqlDbType.NVarChar, 64).Value = HashKoda(z.ZahtevId, kod);
			cmd.Parameters.Add("@Minuta", SqlDbType.Int).Value = KodVaziMinuta;
			cmd.Parameters.Add("@ZahtevId", SqlDbType.NVarChar, 64).Value = z.ZahtevId;
			await cmd.ExecuteNonQueryAsync();

			if (!await PosaljiKodAsync(z.Email, kod))
				return LoyaltyRezultat<LoyaltyAppKodPoslat>.Greska(503, "Kod nije mogao da se pošalje na e-mail. Pokušajte ponovo malo kasnije.");

			return LoyaltyRezultat<LoyaltyAppKodPoslat>.Ok(new LoyaltyAppKodPoslat
			{
				ZahtevId = z.ZahtevId,
				Email = MaskirajEmail(z.Email),
				VaziMinuta = KodVaziMinuta
			});
		}

		// Potvrda koda: za registraciju upisuje kupca, za prijavu samo izdaje token
		public async Task<LoyaltyRezultat<LoyaltyAppPotvrdaOdgovor>> VerifikacijaAsync(LoyaltyAppPotvrda? model)
		{
			string kod = new string((model?.Kod ?? "").Where(char.IsDigit).ToArray());
			var (p, greska) = await ProdavnicaZahtevaAsync<LoyaltyAppPotvrdaOdgovor>(model?.ZahtevId);
			if (p == null) return greska!;

			int kupacId;
			string token;
			await using (var con = new SqlConnection(p.Konekcija))
			{
				await con.OpenAsync();
				await using var tran = (SqlTransaction)await con.BeginTransactionAsync(IsolationLevel.Serializable);

				var z = await CitajZahtevAsync(con, tran, model!.ZahtevId!);
				if (z == null || z.KodHash == "")
					return LoyaltyRezultat<LoyaltyAppPotvrdaOdgovor>.Greska(400, "Zahtev ne postoji ili je istekao. Počnite ponovo.");
				if (z.Iskoriscen)
					return LoyaltyRezultat<LoyaltyAppPotvrdaOdgovor>.Greska(400, "Ovaj kod je već iskorišćen. Počnite ponovo.");
				if (z.BrojPokusaja >= NajviseGresaka)
					return LoyaltyRezultat<LoyaltyAppPotvrdaOdgovor>.Greska(429, "Previše pogrešnih pokušaja. Zatražite novi kod.");
				if (z.Istekao)
					return LoyaltyRezultat<LoyaltyAppPotvrdaOdgovor>.Greska(400, "Kod je istekao. Zatražite novi.");

				bool tacan = kod.Length == 6 && CryptographicOperations.FixedTimeEquals(
					Encoding.ASCII.GetBytes(HashKoda(z.ZahtevId, kod)), Encoding.ASCII.GetBytes(z.KodHash));
				if (!tacan)
				{
					var pogresan = new SqlCommand("UPDATE LoyaltyAppZahtevi SET BrojPokusaja = BrojPokusaja + 1 WHERE ZahtevId = @ZahtevId", con, tran);
					pogresan.Parameters.Add("@ZahtevId", SqlDbType.NVarChar, 64).Value = z.ZahtevId;
					await pogresan.ExecuteNonQueryAsync();
					await tran.CommitAsync();
					return LoyaltyRezultat<LoyaltyAppPotvrdaOdgovor>.Greska(400, "Pogrešan kod.");
				}

				if (z.Vrsta == "REGISTRACIJA")
				{
					// izmedju zahteva i potvrde neko je mogao da upise isti e-mail ili telefon
					string? duplikat = await DuplikatAsync(con, tran, z.Prodavnica, z.Email, z.Telefon);
					if (duplikat != null) return LoyaltyRezultat<LoyaltyAppPotvrdaOdgovor>.Greska(409, duplikat);

					var novi = new SqlCommand(@"INSERT INTO LoyaltyKupci
						(Prodavnica, LoyaltyKod, Ime, Prezime, Telefon, Email, DatumRegistracije, SaglasnostDatum, SaglasnostVerzija, Aktivan, Anonimizovan, Korisnik, Bekap, ZaProdavnicu)
						OUTPUT inserted.ID
						VALUES (@Prodavnica, @TmpKod, @Ime, @Prezime, @Telefon, @Email, GETDATE(), GETDATE(), @Verzija, 1, 0, @Korisnik, 0, 1)", con, tran);
					novi.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = z.Prodavnica;
					novi.Parameters.Add("@TmpKod", SqlDbType.NVarChar, 20).Value = "TMP" + Guid.NewGuid().ToString("N").Substring(0, 17);
					novi.Parameters.Add("@Ime", SqlDbType.NVarChar, 50).Value = z.Ime;
					novi.Parameters.Add("@Prezime", SqlDbType.NVarChar, 50).Value = z.Prezime;
					novi.Parameters.Add("@Telefon", SqlDbType.NVarChar, 30).Value = (object?)z.Telefon ?? DBNull.Value;
					novi.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = z.Email;
					novi.Parameters.Add("@Verzija", SqlDbType.NVarChar, 20).Value = (object?)z.SaglasnostVerzija ?? DBNull.Value;
					novi.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = KorisnikAplikacija;
					kupacId = Convert.ToInt32(await novi.ExecuteScalarAsync());
					string loyaltyKod = KodKupcaIzAplikacije(z.Prodavnica, kupacId);

					var kodCmd = new SqlCommand(@"UPDATE LoyaltyKupci SET LoyaltyKod = @Kod, VremeIzmene = GETDATE() WHERE ID = @ID;
						INSERT INTO LoyaltyKupciIstorija (KupacID, Prodavnica, VremeIzmene, VrstaIzmene, Opis, Korisnik)
						VALUES (@ID, @Prodavnica, GETDATE(), 'KREIRANJE', @Opis, @Korisnik);", con, tran);
					kodCmd.Parameters.Add("@Kod", SqlDbType.NVarChar, 20).Value = loyaltyKod;
					kodCmd.Parameters.Add("@ID", SqlDbType.Int).Value = kupacId;
					kodCmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = z.Prodavnica;
					kodCmd.Parameters.Add("@Opis", SqlDbType.NVarChar, 1000).Value =
						$"Novi kupac {loyaltyKod} (aplikacija): {z.Ime} {z.Prezime}, telefon {z.Telefon ?? "-"}, e-mail {z.Email}, saglasnost {z.SaglasnostVerzija}";
					kodCmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = KorisnikAplikacija;
					await kodCmd.ExecuteNonQueryAsync();
				}
				else
				{
					var postoji = new SqlCommand("SELECT COUNT(*) FROM LoyaltyKupci WHERE ID = @ID AND Prodavnica = @Prodavnica AND Anonimizovan = 0", con, tran);
					postoji.Parameters.Add("@ID", SqlDbType.Int).Value = z.KupacId ?? 0;
					postoji.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = z.Prodavnica;
					if (Convert.ToInt32(await postoji.ExecuteScalarAsync()) == 0)
						return LoyaltyRezultat<LoyaltyAppPotvrdaOdgovor>.Greska(404, "Ne postoji kupac sa ovom e-mail adresom u prodavnici.");
					kupacId = z.KupacId!.Value;
				}

				token = NoviToken(z.Prodavnica);
				var uredjaj = new SqlCommand(@"UPDATE LoyaltyAppZahtevi SET Iskoriscen = 1 WHERE ZahtevId = @ZahtevId;
					INSERT INTO LoyaltyAppUredjaji (KupacID, Prodavnica, TokenHash, Uredjaj, VremePrijave, PoslednjiPristup, Aktivan)
					VALUES (@KupacID, @Prodavnica, @TokenHash, @Uredjaj, GETDATE(), GETDATE(), 1);", con, tran);
				uredjaj.Parameters.Add("@ZahtevId", SqlDbType.NVarChar, 64).Value = z.ZahtevId;
				uredjaj.Parameters.Add("@KupacID", SqlDbType.Int).Value = kupacId;
				uredjaj.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = z.Prodavnica;
				uredjaj.Parameters.Add("@TokenHash", SqlDbType.NVarChar, 64).Value = Hash(token);
				uredjaj.Parameters.Add("@Uredjaj", SqlDbType.NVarChar, 200).Value = (object?)z.Uredjaj ?? DBNull.Value;
				await uredjaj.ExecuteNonQueryAsync();

				await tran.CommitAsync();
			}

			var korisnik = new LoyaltyAppKorisnik { Prodavnica = p.Sifra, Konekcija = p.Konekcija, KupacId = kupacId };
			var nalog = await MojNalogAsync(korisnik);
			if (!nalog.Uspeh) return LoyaltyRezultat<LoyaltyAppPotvrdaOdgovor>.Greska(nalog.Status, nalog.Poruka ?? "");
			return LoyaltyRezultat<LoyaltyAppPotvrdaOdgovor>.Ok(new LoyaltyAppPotvrdaOdgovor { Token = token, Nalog = nalog.Podaci! });
		}

		// ===================== Prijavljen kupac (token) =====================

		// Kupac iz tokena (Authorization: Bearer ...). null = token ne vazi (odjavljen, obrisan, anonimizovan kupac).
		public async Task<LoyaltyAppKorisnik?> AutorizacijaAsync(string? token)
		{
			int prodavnica = ProdavnicaIz(token);
			if (prodavnica <= 0 || token!.Length > 200) return null;
			var p = await NadjiProdavnicuAsync(prodavnica);
			if (p == null) return null;

			await using var con = new SqlConnection(p.Konekcija);
			await con.OpenAsync();
			var cmd = new SqlCommand(@"SELECT u.ID, u.KupacID FROM LoyaltyAppUredjaji u
				INNER JOIN LoyaltyKupci k ON k.ID = u.KupacID AND k.Prodavnica = u.Prodavnica
				WHERE u.TokenHash = @TokenHash AND u.Prodavnica = @Prodavnica AND u.Aktivan = 1 AND k.Anonimizovan = 0;
				UPDATE LoyaltyAppUredjaji SET PoslednjiPristup = GETDATE() WHERE TokenHash = @TokenHash AND Aktivan = 1;", con);
			cmd.Parameters.Add("@TokenHash", SqlDbType.NVarChar, 64).Value = Hash(token);
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
			await using var r = await cmd.ExecuteReaderAsync();
			if (!await r.ReadAsync()) return null;
			return new LoyaltyAppKorisnik { Prodavnica = prodavnica, Konekcija = p.Konekcija, UredjajId = r.GetInt32(0), KupacId = r.GetInt32(1) };
		}

		private class PeriodZapis
		{
			public int Id;
			public DateTime DatumOd, DatumDo;
			public List<LoyaltyAppNivo> Nivoi = new();
			public List<int> Redosledi = new();
		}

		// Tekuci period (u koji pada danas) sa vazecim nivoima (poslednja verzija, aktivni), null = danas nije ni u jednom periodu
		private static async Task<PeriodZapis?> TekuciPeriodAsync(SqlConnection con, int prodavnica)
		{
			var cmd = new SqlCommand(@"DECLARE @PeriodID int = (SELECT TOP 1 ID FROM LoyaltyPeriodi
					WHERE Prodavnica = @Prodavnica AND CAST(GETDATE() AS date) BETWEEN DatumOd AND DatumDo ORDER BY DatumOd DESC);
				SELECT ID, DatumOd, DatumDo FROM LoyaltyPeriodi WHERE ID = @PeriodID;
				SELECT Redosled, Naziv, PragTokena, Popust FROM LoyaltyNivoi
				WHERE PeriodID = @PeriodID AND Aktivan = 1
				  AND VaziOd = (SELECT MAX(VaziOd) FROM LoyaltyNivoi WHERE PeriodID = @PeriodID)
				ORDER BY Redosled;", con);
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = prodavnica;
			await using var r = await cmd.ExecuteReaderAsync();
			if (!await r.ReadAsync()) return null;
			var p = new PeriodZapis { Id = r.GetInt32(0), DatumOd = r.GetDateTime(1), DatumDo = r.GetDateTime(2) };
			await r.NextResultAsync();
			while (await r.ReadAsync())
			{
				p.Redosledi.Add(Convert.ToInt32(r["Redosled"]));
				p.Nivoi.Add(new LoyaltyAppNivo
				{
					Naziv = r["Naziv"].ToString() ?? "",
					PragTokena = Convert.ToInt32(r["PragTokena"]),
					Popust = Convert.ToDecimal(r["Popust"])
				});
			}
			return p;
		}

		// Nalog kupca sa stanjem - isto pravilo kao IzracunajStanjeKupca u API-ju prodavnice:
		// vaze samo tokeni tekuceg perioda, nivo = najvisi nivo ciji je prag <= tokeni, neaktivan kupac nema popust.
		// Tokeni se racunaju po kodu kupca (LoyaltyRacuni.LoyaltyKod), jer je KupacID u racunima ID iz prodavnice.
		public async Task<LoyaltyRezultat<LoyaltyAppNalog>> MojNalogAsync(LoyaltyAppKorisnik korisnik)
		{
			await using var con = new SqlConnection(korisnik.Konekcija);
			await con.OpenAsync();

			LoyaltyAppNalog n;
			var cmd = new SqlCommand("SELECT * FROM LoyaltyKupci WHERE ID = @ID AND Prodavnica = @Prodavnica AND Anonimizovan = 0", con);
			cmd.Parameters.Add("@ID", SqlDbType.Int).Value = korisnik.KupacId;
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = korisnik.Prodavnica;
			await using (var r = await cmd.ExecuteReaderAsync())
			{
				if (!await r.ReadAsync()) return LoyaltyRezultat<LoyaltyAppNalog>.Greska(401, PorukaPrijavaNeVazi);
				string? T(string k) => r[k] == DBNull.Value ? null : r[k].ToString();
				n = new LoyaltyAppNalog
				{
					KupacId = Convert.ToInt32(r["ID"]),
					LoyaltyKod = T("LoyaltyKod") ?? "",
					Ime = T("Ime"),
					Prezime = T("Prezime"),
					Telefon = T("Telefon"),
					Email = T("Email"),
					Prodavnica = korisnik.Prodavnica,
					Aktivan = Convert.ToBoolean(r["Aktivan"]),
					SaglasnostVerzija = T("SaglasnostVerzija")
				};
			}

			var prodavnica = await NadjiProdavnicuAsync(korisnik.Prodavnica);
			n.ProdavnicaNaziv = prodavnica?.Naziv;
			n.VazecaSaglasnostVerzija = (await VazecaSaglasnostAsync(con, korisnik.Prodavnica))?.Verzija;

			var tekuci = await TekuciPeriodAsync(con, korisnik.Prodavnica);
			if (tekuci != null)
			{
				n.TekuciPeriodOd = tekuci.DatumOd;
				n.TekuciPeriodDo = tekuci.DatumDo;

				var tok = new SqlCommand(@"SELECT ISNULL(SUM(Tokeni), 0) FROM LoyaltyRacuni
					WHERE Prodavnica = @Prodavnica AND LoyaltyKod = @Kod AND Datum BETWEEN @Od AND @Do", con);
				tok.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = korisnik.Prodavnica;
				tok.Parameters.Add("@Kod", SqlDbType.NVarChar, 20).Value = n.LoyaltyKod;
				tok.Parameters.Add("@Od", SqlDbType.Date).Value = tekuci.DatumOd.Date;
				tok.Parameters.Add("@Do", SqlDbType.Date).Value = tekuci.DatumDo.Date;
				n.TokeniTekuci = Convert.ToInt32(await tok.ExecuteScalarAsync());

				// nivoi su poredjani po Redosled: dostignut = poslednji ciji je prag <= tokeni
				int dostignut = -1;
				for (int i = 0; i < tekuci.Nivoi.Count; i++)
					if (tekuci.Nivoi[i].PragTokena <= n.TokeniTekuci) dostignut = i;

				if (dostignut >= 0)
				{
					n.Nivo = tekuci.Nivoi[dostignut].Naziv;
					n.Popust = n.Aktivan ? tekuci.Nivoi[dostignut].Popust : 0;
					n.NivoVaziDo = tekuci.DatumDo;
				}
				if (dostignut + 1 < tekuci.Nivoi.Count)
				{
					var sledeci = tekuci.Nivoi[dostignut + 1];
					n.SledeciNivo = sledeci.Naziv;
					n.SledeciNivoPrag = sledeci.PragTokena;
					n.DoSledecegNivoa = Math.Max(0, sledeci.PragTokena - n.TokeniTekuci);
				}
			}
			return LoyaltyRezultat<LoyaltyAppNalog>.Ok(n);
		}

		// Racuni kupca (prodaje i refundacije), najnoviji prvi, najvise 100
		public async Task<LoyaltyRezultat<List<LoyaltyAppKupovina>>> KupovineAsync(LoyaltyAppKorisnik korisnik)
		{
			var lista = new List<LoyaltyAppKupovina>();
			await using var con = new SqlConnection(korisnik.Konekcija);
			await con.OpenAsync();
			var cmd = new SqlCommand(@"SELECT TOP 100 r.Datum, r.Transakcija, r.Iznos, r.Tokeni
				FROM LoyaltyRacuni r
				INNER JOIN LoyaltyKupci k ON k.LoyaltyKod = r.LoyaltyKod AND k.Prodavnica = r.Prodavnica
				WHERE k.ID = @KupacID AND r.Prodavnica = @Prodavnica AND r.Datum IS NOT NULL
				ORDER BY r.Datum DESC, r.Kasa, r.Broj DESC", con);
			cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = korisnik.KupacId;
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = korisnik.Prodavnica;
			await using var r = await cmd.ExecuteReaderAsync();
			while (await r.ReadAsync())
			{
				lista.Add(new LoyaltyAppKupovina
				{
					Datum = Convert.ToDateTime(r["Datum"]),
					Iznos = Math.Abs(Convert.ToDecimal(r["Iznos"])),
					Tokeni = Math.Abs(Convert.ToInt32(r["Tokeni"])),
					Refundacija = Convert.ToInt32(r["Transakcija"]) == 2
				});
			}
			return LoyaltyRezultat<List<LoyaltyAppKupovina>>.Ok(lista);
		}

		// Reklame koje se sada prikazuju (Aktivan, u periodu od - do ako je unet), po redosledu
		public async Task<LoyaltyRezultat<List<LoyaltyAppNovost>>> NovostiAsync(LoyaltyAppKorisnik korisnik)
		{
			var lista = new List<LoyaltyAppNovost>();
			await using var con = new SqlConnection(korisnik.Konekcija);
			await con.OpenAsync();
			var cmd = new SqlCommand(@"SELECT ID, Naslov, Opis, Slika, Sirina, Visina FROM LoyaltyPromo
				WHERE Prodavnica = @Prodavnica AND Aktivan = 1
				  AND (VaziOd IS NULL OR VaziOd <= CAST(GETDATE() AS date))
				  AND (VaziDo IS NULL OR VaziDo >= CAST(GETDATE() AS date))
				ORDER BY Redosled, ID", con);
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = korisnik.Prodavnica;
			await using var r = await cmd.ExecuteReaderAsync();
			while (await r.ReadAsync())
			{
				lista.Add(new LoyaltyAppNovost
				{
					Id = Convert.ToInt32(r["ID"]),
					Naslov = r["Naslov"].ToString() ?? "",
					Opis = r["Opis"] == DBNull.Value ? null : r["Opis"].ToString(),
					Slika = r["Slika"] == DBNull.Value ? null : Convert.ToBase64String((byte[])r["Slika"]),
					Sirina = r["Sirina"] == DBNull.Value ? 0 : Convert.ToInt32(r["Sirina"]),
					Visina = r["Visina"] == DBNull.Value ? 0 : Convert.ToInt32(r["Visina"])
				});
			}
			return LoyaltyRezultat<List<LoyaltyAppNovost>>.Ok(lista);
		}

		// Odeljci uputstava (aktivni, po redosledu) i nivoi tekuceg perioda (od njih aplikacija pravi odeljak Nivoi)
		public async Task<LoyaltyRezultat<LoyaltyAppUputstva>> UputstvaAsync(LoyaltyAppKorisnik korisnik)
		{
			var u = new LoyaltyAppUputstva();
			await using var con = new SqlConnection(korisnik.Konekcija);
			await con.OpenAsync();
			var cmd = new SqlCommand(@"SELECT Naslov, Tekst FROM LoyaltyUputstva
				WHERE Prodavnica = @Prodavnica AND Aktivan = 1 ORDER BY Redosled, ID", con);
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = korisnik.Prodavnica;
			await using (var r = await cmd.ExecuteReaderAsync())
			{
				while (await r.ReadAsync())
					u.Odeljci.Add(new LoyaltyAppOdeljak { Naslov = r["Naslov"].ToString() ?? "", Tekst = r["Tekst"].ToString() ?? "" });
			}
			var tekuci = await TekuciPeriodAsync(con, korisnik.Prodavnica);
			if (tekuci != null)
			{
				u.Nivoi = tekuci.Nivoi;
				u.PeriodOd = tekuci.DatumOd;
				u.PeriodDo = tekuci.DatumDo;
			}
			return LoyaltyRezultat<LoyaltyAppUputstva>.Ok(u);
		}

		// Tekst saglasnosti na koju je kupac pristao
		public async Task<LoyaltyRezultat<LoyaltyAppSaglasnost>> MojaSaglasnostAsync(LoyaltyAppKorisnik korisnik)
		{
			await using var con = new SqlConnection(korisnik.Konekcija);
			await con.OpenAsync();
			var cmd = new SqlCommand(@"SELECT s.Verzija, s.Naslov, s.Tekst, s.VaziOd FROM LoyaltySaglasnosti s
				INNER JOIN LoyaltyKupci k ON k.Prodavnica = s.Prodavnica AND k.SaglasnostVerzija = s.Verzija
				WHERE k.ID = @KupacID AND k.Prodavnica = @Prodavnica", con);
			cmd.Parameters.Add("@KupacID", SqlDbType.Int).Value = korisnik.KupacId;
			cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = korisnik.Prodavnica;
			await using var r = await cmd.ExecuteReaderAsync();
			if (!await r.ReadAsync()) return LoyaltyRezultat<LoyaltyAppSaglasnost>.Greska(404, "Tekst saglasnosti koju ste prihvatili nije pronađen.");
			return LoyaltyRezultat<LoyaltyAppSaglasnost>.Ok(CitajSaglasnost(r));
		}

		// Prihvatanje nove verzije uslova (mora biti verzija koja sada vazi); upis sa istorijom
		public async Task<LoyaltyRezultat<LoyaltyAppNalog>> PrihvatiSaglasnostAsync(LoyaltyAppKorisnik korisnik, LoyaltyAppPrihvati? model)
		{
			string verzija = (model?.Verzija ?? "").Trim();
			await using (var con = new SqlConnection(korisnik.Konekcija))
			{
				await con.OpenAsync();
				var vazeca = await VazecaSaglasnostAsync(con, korisnik.Prodavnica);
				if (vazeca == null || vazeca.Verzija != verzija)
					return LoyaltyRezultat<LoyaltyAppNalog>.Greska(400, "Ova verzija uslova više nije važeća. Osvežite ekran i pročitajte uslove ponovo.");

				var cmd = new SqlCommand(@"SET XACT_ABORT ON;
					BEGIN TRAN;
					UPDATE LoyaltyKupci SET SaglasnostVerzija = @Verzija, SaglasnostDatum = GETDATE(), Korisnik = @Korisnik, VremeIzmene = GETDATE(), Bekap = 0, ZaProdavnicu = 1
					WHERE ID = @ID AND Prodavnica = @Prodavnica AND Anonimizovan = 0 AND ISNULL(SaglasnostVerzija, '') <> @Verzija;
					IF @@ROWCOUNT > 0
						INSERT INTO LoyaltyKupciIstorija (KupacID, Prodavnica, VremeIzmene, VrstaIzmene, Opis, Korisnik)
						VALUES (@ID, @Prodavnica, GETDATE(), 'SAGLASNOST', @Opis, @Korisnik);
					COMMIT;", con);
				cmd.Parameters.Add("@Verzija", SqlDbType.NVarChar, 20).Value = verzija;
				cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = KorisnikAplikacija;
				cmd.Parameters.Add("@ID", SqlDbType.Int).Value = korisnik.KupacId;
				cmd.Parameters.Add("@Prodavnica", SqlDbType.Int).Value = korisnik.Prodavnica;
				cmd.Parameters.Add("@Opis", SqlDbType.NVarChar, 1000).Value = $"Kupac je u aplikaciji prihvatio saglasnost verzija {verzija}";
				await cmd.ExecuteNonQueryAsync();
			}
			return await MojNalogAsync(korisnik);
		}

		// Odjava: token ovog uredjaja vise ne vazi
		public async Task OdjavaAsync(LoyaltyAppKorisnik korisnik)
		{
			await using var con = new SqlConnection(korisnik.Konekcija);
			await con.OpenAsync();
			var cmd = new SqlCommand("UPDATE LoyaltyAppUredjaji SET Aktivan = 0 WHERE ID = @ID", con);
			cmd.Parameters.Add("@ID", SqlDbType.Int).Value = korisnik.UredjajId;
			await cmd.ExecuteNonQueryAsync();
		}
	}
}
