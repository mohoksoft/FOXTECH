using System.Net.Http.Json;
using System.Text.Json;

namespace Fox_Web_Shop_App_Blazor.Services
{
	/// <summary>Jedna poruka razgovora sa modelom (uloga: system, user ili assistant).</summary>
	public record AiPoruka(string Uloga, string Sadrzaj);

	/// <summary>
	/// Lokalni Ollama model (Asistent:Model, npr. "foxtech-sql") koji na pitanje odgovara pozivom alata
	/// {"alat": "izvrsi_sql", "argument": "SELECT ..."}, ili {"alat": "izvestaj", "argument": "Racuni; danas; svi"} kad
	/// pitanju odgovara ugrađeni izveštaj (videti UgradjeniIzvestaj).
	/// Sistemski prompt (Asistent:SistemskiPrompt) i primeri pitanje → SQL (Asistent:Primeri) čitaju se iz fajlova pri svakom
	/// pitanju, pa se menjaju bez ponovnog pokretanja aplikacije i bez "ollama create". Ako fajla sa promptom nema,
	/// koristi se SYSTEM iz Modelfile-a. Svako pitanje je nezavisno; razgovor služi samo za ispravku neuspelog upita.
	/// </summary>
	public class OllamaService
	{
		private static readonly string[] DaniUSedmici = ["nedelja", "ponedeljak", "utorak", "sreda", "četvrtak", "petak", "subota"];

		// Ollama (0.5+) tada garantuje odgovor u ovom obliku, pa nema neispravnog JSON-a.
		private static readonly object SemaOdgovora = new
		{
			type = "object",
			properties = new
			{
				alat = new { type = "string", @enum = new[] { "izvrsi_sql", "izvestaj" } },
				argument = new { type = "string" }
			},
			required = new[] { "alat", "argument" }
		};

		private readonly HttpClient _http;
		private readonly string _model;
		private readonly bool _oslobodiVram;
		private readonly bool _strukturiraniIzlaz;
		private readonly int _kontekst;
		private readonly string _putanjaPrompta;
		private readonly string _putanjaPrimera;
		private readonly ILogger<OllamaService> _logger;

		public OllamaService(HttpClient http, IConfiguration configuration, ILogger<OllamaService> logger)
		{
			_http = http;
			_http.BaseAddress = new Uri(configuration["Asistent:OllamaUrl"] ?? "http://localhost:11434");
			_http.Timeout = TimeSpan.FromSeconds(Math.Max(30, configuration.GetValue("Asistent:TimeoutSekundi", 300)));
			_model = configuration["Asistent:Model"] ?? "foxtech-sql";
			_oslobodiVram = configuration.GetValue("Asistent:OslobodiVram", true);
			_strukturiraniIzlaz = configuration.GetValue("Asistent:StrukturiraniIzlaz", true);
			_kontekst = configuration.GetValue("Asistent:KontekstTokena", 8192);
			_putanjaPrompta = Path.Combine(AppContext.BaseDirectory, configuration["Asistent:SistemskiPrompt"] ?? "Prompts/FoxSql-sistem.txt");
			_putanjaPrimera = Path.Combine(AppContext.BaseDirectory, configuration["Asistent:Primeri"] ?? "Prompts/FoxSql-primeri.json");
			MaksIspravki = Math.Max(0, configuration.GetValue("Asistent:MaksIspravki", 2));
			_logger = logger;
		}

		/// <summary>Koliko puta model sme da ispravi upit koji nije prošao proveru ili ga je SQL Server odbio.</summary>
		public int MaksIspravki { get; }

		/// <summary>Početak razgovora: sistemski prompt sa današnjim datumom, primeri kao prethodna pitanja i odgovori, pa pitanje.</summary>
		public List<AiPoruka> NoviRazgovor(string pitanje)
		{
			var poruke = new List<AiPoruka>();

			if (File.Exists(_putanjaPrompta))
			{
				var danas = DateTime.Today;
				var datum = $"{danas:yyyy-MM-dd} ({DaniUSedmici[(int)danas.DayOfWeek]})";
				poruke.Add(new AiPoruka("system", File.ReadAllText(_putanjaPrompta).Replace("{DANAS}", datum)));

				if (File.Exists(_putanjaPrimera))
				{
					using var doc = JsonDocument.Parse(File.ReadAllText(_putanjaPrimera));
					foreach (var primer in doc.RootElement.EnumerateArray())
					{
						poruke.Add(new AiPoruka("user", primer.GetProperty("pitanje").GetString() ?? ""));
						poruke.Add(new AiPoruka("assistant", primer.TryGetProperty("izvestaj", out var izvestaj)
							? PozivAlata("izvestaj", izvestaj.GetString() ?? "")
							: PozivAlata("izvrsi_sql", primer.GetProperty("sql").GetString() ?? "")));
					}
				}
			}
			else
			{
				_logger.LogWarning("Nema fajla sa promptom {Putanja}; koristi se SYSTEM iz Modelfile-a.", _putanjaPrompta);
			}

			poruke.Add(new AiPoruka("user", pitanje));
			return poruke;
		}

		/// <summary>Odgovor modela u obliku poziva alata, isti kao u primerima (JSON u jednom redu).</summary>
		private static string PozivAlata(string alat, string argument)
			=> JsonSerializer.Serialize(new { alat, argument },
				new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

		/// <summary>Šalje ceo razgovor modelu i vraća njegov sirovi odgovor.</summary>
		public async Task<string> PitajAsync(IReadOnlyList<AiPoruka> poruke, CancellationToken ct = default)
		{
			var zahtev = new Dictionary<string, object>
			{
				["model"] = _model,
				["messages"] = poruke.Select(p => new { role = p.Uloga, content = p.Sadrzaj }).ToArray(),
				["stream"] = false
			};
			if (_strukturiraniIzlaz)
				zahtev["format"] = SemaOdgovora;
			if (_kontekst > 0)
				zahtev["options"] = new { num_ctx = _kontekst };

			using var odgovor = await _http.PostAsJsonAsync("/api/chat", zahtev, ct);
			if (!odgovor.IsSuccessStatusCode)
			{
				var telo = await odgovor.Content.ReadAsStringAsync(ct);
				throw new HttpRequestException($"{(int)odgovor.StatusCode} {odgovor.ReasonPhrase}: {telo}");
			}

			using var doc = JsonDocument.Parse(await odgovor.Content.ReadAsStringAsync(ct));
			// Kad razgovor ne stane u kontekst, Ollama bez greške odseče početak (sistemski prompt), pa model "zaboravi" pravila.
			if (doc.RootElement.TryGetProperty("prompt_eval_count", out var brojTokena) && brojTokena.TryGetInt32(out var tokena))
			{
				if (_kontekst > 0 && tokena >= _kontekst * 0.95)
					_logger.LogWarning("Razgovor sa AI ima {Tokena} tokena, a kontekst je {Kontekst}; povećaj Asistent:KontekstTokena.", tokena, _kontekst);
				else
					_logger.LogDebug("Razgovor sa AI: {Tokena} tokena", tokena);
			}

			if (doc.RootElement.TryGetProperty("message", out var poruka) && poruka.TryGetProperty("content", out var sadrzaj))
				return sadrzaj.GetString() ?? "";

			throw new InvalidOperationException(Jezik.T("Format odgovora AI servera nije prepoznat."));
		}

		/// <summary>Da li je model umesto upita vratio poruku da se upit ne može napraviti ("-- Greška: ...").</summary>
		public static bool JePorukaOGresci(string sql) => sql.TrimStart().StartsWith("--");

		/// <summary>
		/// Izdvaja SQL iz odgovora: JSON {"alat":"izvrsi_sql","argument":"..."} (može biti u ``` blokovima),
		/// a poziv ugrađenog izveštaja vraća kao "IZVESTAJ: ...". Ako odgovor nije JSON, prihvata se direktan SELECT / WITH upit. Inače vraća prazan string.
		/// </summary>
		public static string IzdvojiSql(string siroviOdgovor)
		{
			if (string.IsNullOrWhiteSpace(siroviOdgovor))
				return "";

			var tekst = siroviOdgovor.Trim();
			if (tekst.StartsWith("```"))
			{
				var krajPrvogReda = tekst.IndexOf('\n');
				tekst = krajPrvogReda < 0 ? tekst.Trim('`') : tekst[(krajPrvogReda + 1)..];
			}
			if (tekst.EndsWith("```"))
				tekst = tekst[..^3];
			tekst = tekst.Trim();

			// Model ponekad stavi prave prelome reda u JSON string (neispravan JSON), pa se probaju i takve varijante.
			foreach (var kandidat in new[] { tekst, EscapujPrelomeUStringovima(tekst) })
			{
				try
				{
					using var doc = JsonDocument.Parse(kandidat);
					var koren = doc.RootElement;
					if (koren.ValueKind == JsonValueKind.Object
						&& koren.TryGetProperty("alat", out var alat)
						&& koren.TryGetProperty("argument", out var argument))
					{
						var vrednost = argument.GetString()?.Trim() ?? "";
						if (alat.GetString() == "izvrsi_sql")
							return vrednost;
						if (alat.GetString() == "izvestaj")
							return $"{UgradjeniIzvestaj.Prefiks} {vrednost}";
					}

					return "";
				}
				catch (JsonException)
				{
				}
			}

			return tekst.StartsWith("SELECT ", StringComparison.OrdinalIgnoreCase)
				|| tekst.StartsWith("WITH ", StringComparison.OrdinalIgnoreCase)
				? tekst
				: "";
		}

		/// <summary>Prelome reda i tabove unutar JSON stringova pretvara u escape sekvence (\n, \r, \t).</summary>
		private static string EscapujPrelomeUStringovima(string json)
		{
			var sb = new System.Text.StringBuilder(json.Length + 16);
			var uStringu = false;
			for (var i = 0; i < json.Length; i++)
			{
				var c = json[i];
				if (uStringu && c == '\\' && i + 1 < json.Length)
				{
					sb.Append(c).Append(json[++i]);
					continue;
				}
				if (c == '"')
					uStringu = !uStringu;

				sb.Append(uStringu ? c switch { '\n' => "\\n", '\r' => "\\r", '\t' => "\\t", _ => c.ToString() } : c.ToString());
			}
			return sb.ToString();
		}

		/// <summary>Izbacuje model iz memorije grafičke kartice (keep_alive = 0), kao u desktop aplikaciji.</summary>
		public async Task OslobodiVramAsync()
		{
			if (!_oslobodiVram)
				return;

			try
			{
				using var odgovor = await _http.PostAsJsonAsync("/api/generate", new { model = _model, keep_alive = 0 });
			}
			catch (Exception ex)
			{
				_logger.LogDebug(ex, "Oslobađanje VRAM-a nije uspelo");
			}
		}
	}
}
