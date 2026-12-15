using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Utils;

namespace Fox_API_MP_Local
{
	// Svakog minuta uskladjuje loyalty podatke prodavnice sa centralnim serverom (Utils\LoyaltySinhronizacija.cs):
	// salje centrali izmene (za aplikaciju za telefon), a od centrale preuzima kupce iz aplikacije.
	// Kad stignu novi kupci, kase dobijaju poruku "NoviLoyalty" (kao posle izmene u Prodavnici).
	public class LoyaltySinhronizacijaServis : BackgroundService
	{
		private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

		private readonly SocketManagerN2 webSocket;
		private readonly IConfiguration config;
		private readonly ILogger<LoyaltySinhronizacijaServis> logger;

		public LoyaltySinhronizacijaServis(SocketManagerN2 webSocket, IConfiguration config, ILogger<LoyaltySinhronizacijaServis> logger)
		{
			this.webSocket = webSocket;
			this.config = config;
			this.logger = logger;
		}

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); }   // da se prvo ucitaju podesavanja prodavnice
			catch (TaskCanceledException) { return; }

			string poslednjaGreska = "";
			while (!stoppingToken.IsCancellationRequested)
			{
				try
				{
					string greska = await KrugAsync();
					// ista greska se ne upisuje u log svakog minuta
					if (greska != "" && greska != poslednjaGreska) LoggerFile.Log("Loyalty sinhronizacija: " + greska);
					poslednjaGreska = greska;
				}
				catch (Exception ex)
				{
					logger.LogError(ex, "Loyalty sinhronizacija");
				}

				try { await Task.Delay(Interval, stoppingToken); }
				catch (TaskCanceledException) { break; }
			}
		}

		// Jedan krug; vraca tekst greske ("" = sve u redu)
		private async Task<string> KrugAsync()
		{
			var sets = Globals.setZaProdavnicu;
			string? koren = LoyaltySinhronizacija.KorenCentrale(Globals.KonekcijaAPI);
			if (sets == null || sets.Prodavnica <= 0 || string.IsNullOrWhiteSpace(sets.NazivBaze) || koren == null)
				return "nema podesavanja prodavnice ili adrese centrale";

			var s = new LoyaltySinhronizacija(Globals.DajKonekcijuZaGlavnuBazu(), sets.Prodavnica, sets.NazivBaze!, koren,
				config["Lojalnost:KljucSinhronizacije"] ?? "");
			var rez = await s.IzvrsiAsync();

			if (rez.PreuzetoKupaca > 0)
			{
				_ = webSocket.BroadcastAsync(new MessageWS
				{
					Prodavnica = (short)sets.Prodavnica,
					MsgCode = "NoviLoyalty",
					Message = "Loyalty podaci su izmenjeni."
				});
			}
			if (rez.PreuzetoKupaca > 0 || rez.Poslato > 0 || rez.Obrisano > 0)
				logger.LogInformation("Loyalty sinhronizacija: {Rezultat}", rez.ToString());

			return rez.Greske.Count > 0 ? rez.ToString() : "";
		}
	}
}
