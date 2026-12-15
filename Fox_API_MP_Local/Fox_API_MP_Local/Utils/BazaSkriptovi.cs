using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Fox_API_MP_Local.Models;
using Microsoft.Data.SqlClient;

namespace Fox_API_MP_Local.Utils
{
	// Automatsko pustanje SQL skriptova na bazi prodavnice pri pokretanju API-ja
	// (umesto rucnog pustanja iz SSMS-a). Skriptovi su ugradjeni u API (folder SqlSkripte, EmbeddedResource).
	//
	// Svaki skript se pusta JEDNOM PO VERZIJI: posle uspesnog pustanja naziv i SHA-256 sadrzaja se upisuju
	// u dbo.IzvrseniSkriptovi. Kad se skript izmeni (drugi hash), pusta se ponovo pri sledecem pokretanju.
	// Skriptovi prave samo ono sto nedostaje, pa je bezbedno i na bazi gde su vec pusteni rucno.
	// Ako neki deo skripta padne, verzija se ne upisuje - skript se pusta ponovo pri sledecem pokretanju.
	public static class BazaSkriptovi
	{
		// redosled pustanja (prvo tabele, pa prevodi - kao kod rucnog pustanja)
		private static readonly string[] Skriptovi =
		{
			"21_Prodavnica_SVE_Tabele.sql",
			"20_Prevodi_SVI_Prodavnica.sql"
		};

		// GO sam u redu (kao u SSMS-u / sqlcmd-u) deli skript na delove (batch)
		private static readonly Regex GoRed = new Regex(@"^\s*GO\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline);

		public static void PustiSkriptove(string konekcija)
		{
			try
			{
				NapraviTabeluIzvrsenih(konekcija);
			}
			catch (Exception ex)
			{
				LoggerFile.Error("SQL skriptovi: tabela IzvrseniSkriptovi nije napravljena, skriptovi se ne pustaju.", ex);
				return;
			}

			foreach (string naziv in Skriptovi)
			{
				try
				{
					string tekst = ProcitajSkript(naziv);
					string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(tekst)));

					if (VecPusten(konekcija, naziv, hash))
						continue;

					LoggerFile.Log($"SQL skript {naziv}: pustanje (hash {hash[..12]})...");
					if (PustiSkript(konekcija, naziv, tekst))
					{
						UpisiPusten(konekcija, naziv, hash);
						LoggerFile.Log($"SQL skript {naziv}: uspesno pusten.");
					}
					// ako skript padne, ostali se ipak pustaju (svaki je samostalan); ovaj se ponavlja pri sledecem pokretanju
				}
				catch (Exception ex)
				{
					LoggerFile.Error($"SQL skript {naziv}: greska.", ex);
				}
			}
		}

		private static string ProcitajSkript(string naziv)
		{
			Assembly asm = typeof(BazaSkriptovi).Assembly;
			string resurs = "SqlSkripte." + naziv;
			using Stream? s = asm.GetManifestResourceStream(resurs);
			if (s == null)
				throw new FileNotFoundException("Skript nije ugradjen u API: " + resurs);
			using StreamReader r = new StreamReader(s, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
			return r.ReadToEnd();
		}

		private static bool PustiSkript(string konekcija, string naziv, string tekst)
		{
			string[] delovi = GoRed.Split(tekst);

			using SqlConnection con = new SqlConnection(konekcija);
			// PRINT poruke iz skripta idu u log
			con.InfoMessage += (s, e) => LoggerFile.Log($"SQL skript {naziv}: {e.Message}");
			con.Open();

			for (int i = 0; i < delovi.Length; i++)
			{
				string deo = delovi[i].Trim();
				if (deo.Length == 0) continue;

				try
				{
					using SqlCommand cmd = new SqlCommand(deo, con) { CommandTimeout = 600 };
					cmd.ExecuteNonQuery();
				}
				catch (Exception ex)
				{
					string pocetak = deo.Length > 300 ? deo[..300] + "..." : deo;
					LoggerFile.Error($"SQL skript {naziv}: greska u delu {i + 1} od {delovi.Length}:\n{pocetak}", ex);
					return false;
				}
			}
			return true;
		}

		private static void NapraviTabeluIzvrsenih(string konekcija)
		{
			using SqlConnection con = new SqlConnection(konekcija);
			con.Open();
			using SqlCommand cmd = new SqlCommand(@"
IF OBJECT_ID('dbo.IzvrseniSkriptovi', 'U') IS NULL
	CREATE TABLE dbo.IzvrseniSkriptovi (
		Naziv           nvarchar(200) NOT NULL,
		Hash            char(64)      NOT NULL,
		VremeIzvrsenja  datetime      NOT NULL CONSTRAINT DF_IzvrseniSkriptovi_Vreme DEFAULT (GETDATE()),
		VerzijaAPI      nvarchar(50)  NULL,
		CONSTRAINT PK_IzvrseniSkriptovi PRIMARY KEY (Naziv, Hash)
	);", con);
			cmd.ExecuteNonQuery();
		}

		private static bool VecPusten(string konekcija, string naziv, string hash)
		{
			using SqlConnection con = new SqlConnection(konekcija);
			con.Open();
			using SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.IzvrseniSkriptovi WHERE Naziv = @Naziv AND Hash = @Hash", con);
			cmd.Parameters.AddWithValue("@Naziv", naziv);
			cmd.Parameters.AddWithValue("@Hash", hash);
			return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
		}

		private static void UpisiPusten(string konekcija, string naziv, string hash)
		{
			using SqlConnection con = new SqlConnection(konekcija);
			con.Open();
			using SqlCommand cmd = new SqlCommand("INSERT INTO dbo.IzvrseniSkriptovi (Naziv, Hash, VerzijaAPI) VALUES (@Naziv, @Hash, @Verzija)", con);
			cmd.Parameters.AddWithValue("@Naziv", naziv);
			cmd.Parameters.AddWithValue("@Hash", hash);
			cmd.Parameters.AddWithValue("@Verzija", Globals.TekucaVerzijaAplikacije ?? "");
			cmd.ExecuteNonQuery();
		}
	}
}
