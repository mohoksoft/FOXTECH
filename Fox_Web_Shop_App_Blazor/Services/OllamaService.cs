using System.Net.Http.Json;
using System.Text.Json;

namespace Fox_Web_Shop_App_Blazor.Services
{
	/// <summary>
	/// Lokalni Ollama model (Asistent:Model, npr. "foxtech-sql") koji na pitanje odgovara pozivom alata
	/// {"alat": "izvrsi_sql", "argument": "SELECT ..."}. Svako pitanje je nezavisno (bez istorije razgovora).
	/// </summary>
	public class OllamaService
	{
		private readonly HttpClient _http;
		private readonly string _model;
		private readonly bool _oslobodiVram;
		private readonly ILogger<OllamaService> _logger;

		public OllamaService(HttpClient http, IConfiguration configuration, ILogger<OllamaService> logger)
		{
			_http = http;
			_http.BaseAddress = new Uri(configuration["Asistent:OllamaUrl"] ?? "http://localhost:11434");
			_http.Timeout = TimeSpan.FromMinutes(2);
			_model = configuration["Asistent:Model"] ?? "foxtech-sql";
			_oslobodiVram = configuration.GetValue("Asistent:OslobodiVram", true);
			_logger = logger;
		}

		/// <summary>Šalje pitanje modelu i vraća njegov sirovi odgovor.</summary>
		public async Task<string> PitajAsync(string pitanje, CancellationToken ct = default)
		{
			var zahtev = new
			{
				model = _model,
				messages = new[] { new { role = "user", content = pitanje } },
				stream = false
			};

			using var odgovor = await _http.PostAsJsonAsync("/api/chat", zahtev, ct);
			odgovor.EnsureSuccessStatusCode();

			using var doc = JsonDocument.Parse(await odgovor.Content.ReadAsStringAsync(ct));
			if (doc.RootElement.TryGetProperty("message", out var poruka) && poruka.TryGetProperty("content", out var sadrzaj))
				return sadrzaj.GetString() ?? "";

			throw new InvalidOperationException("Format odgovora AI servera nije prepoznat.");
		}

		/// <summary>
		/// Izdvaja SQL iz odgovora: JSON {"alat":"izvrsi_sql","argument":"..."} (može biti u ``` blokovima),
		/// a ako odgovor nije JSON, prihvata se direktan SELECT / WITH upit. Inače vraća prazan string.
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
						&& koren.TryGetProperty("alat", out var alat) && alat.GetString() == "izvrsi_sql"
						&& koren.TryGetProperty("argument", out var argument))
						return argument.GetString()?.Trim() ?? "";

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
