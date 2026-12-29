using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Responses;
using Fox_API_MP_Local.Utils;
using Newtonsoft.Json;
using System.Globalization;


namespace Fox_API_MP_Local
{
	public class DailyTaskService : BackgroundService
	{
		private readonly IEmailService? _email;
		private readonly IServiceScopeFactory _scopeFactory;

		private readonly ILogger<DailyTaskService> _logger;
		APIFun _apiFun = new APIFun();

		public DailyTaskService(ILogger<DailyTaskService> logger,IServiceScopeFactory scopeFactory)
		{
			_logger = logger;
			_scopeFactory = scopeFactory;
		}

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			_logger.LogInformation("Service started. Executing task every " + Globals.VremeBekapaMinuti + " minutes.");

			while (!stoppingToken.IsCancellationRequested)
			{
				try
				{
					var startTime = DateTime.Now;
					Dijagnostika.Upisi("POSAO", "Periodicni posao (bekap) poceo");
					_logger.LogInformation("Starting execution at {Time}", startTime);

					// Perform your recurring task
					await ExecuteDailyTask();

					var duration = DateTime.Now - startTime;
					_logger.LogInformation("Execution completed in {Duration}", duration);

					Dijagnostika.Upisi("POSAO", $"Periodicni posao (bekap) zavrsen za {duration.TotalSeconds:F1} s");
					Report.Status = "Execution completed in " + duration;
					Report.StartTime = startTime.ToString();
					Report.EndTime = DateTime.Now.ToString();
				}
				catch (Exception ex) when (ex is not OperationCanceledException)
				{
					_logger.LogError(ex, "Execution failed");
					Report.Status = "Execution failed";
				}
				catch (OperationCanceledException ex) when (!stoppingToken.IsCancellationRequested)
				{
					// ovu gresku gornji catch ne hvata, a ona gasi ceo servis - ponasanje nije menjano, samo se belezi
					Dijagnostika.Upisi("FATALNO", "Periodicni posao prekinut, zbog toga se gasi ceo servis: " + ex);
					throw;
				}

				// Wait 5 minutes before next run
				try
				{
					await Task.Delay(TimeSpan.FromMinutes(Globals.VremeBekapaMinuti), stoppingToken);
				}
				catch (TaskCanceledException)
				{
					// Exit gracefully if canceled during delay
					break;
				}
			}

			_logger.LogInformation("Service is stopping.");
		}

		private async Task ExecuteDailyTask()
		{
			await Task.Run(async () =>
			{
				await Worker_DoWork2();

				var endTime = DateTime.Now;

				_logger.LogInformation($"ElapsedTime: {endTime}");
			});
		}

		public async Task Worker_DoWork2()
		{
			_logger.LogInformation("Background task running at: {time}", DateTimeOffset.Now);
			LoggerFile.Log("Background task running at: " + DateTimeOffset.Now.ToString());

			//provera neta:
			// prva adresa ako ne radi onda i druga adresa , ako ne radi ni druga adresa onda greska: nemaneta = true
			bool nemaneta = false;

			if (await Globals.PingHostAsync("185.190.153.249", 2000) == false)
			{
				if (await Globals.PingHostAsync("89.216.26.169", 2000) == false)
				{
					LoggerFile.Log("Oba pinga neuspešna.");
				}
				else
				{
					Globals.KonekcijaAPI = "http://89.216.26.169:7270/Maloprodaja/api";
				}
			}

			_logger.LogInformation("Radna konekcija: {KonekcijaAPI}", Globals.KonekcijaAPI);
			LoggerFile.Log("Radna konekcija: " + Globals.KonekcijaAPI);
			LoggerFile.Log("Nema neta: " + nemaneta.ToString());

			if (nemaneta == false)
			{
				DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

				List<FiskalniRacun> FRacuni = dbtool.DajBekapFRacune(Globals.setZaProdavnicu.Prodavnica);

				foreach (var item in FRacuni)
				{
					Response resp = _apiFun.PostAPI(Globals.KonekcijaAPI + "/snimifiskalniracun/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(item)).Result;
					if (resp.Status == "OK")
					{
						_logger.LogInformation("Fiskalni račun snimljen: {Id}", item.Broj);
						dbtool.SetujBekapFracun(item.Broj, item.Kasa);
					}
					else
					{
						_logger.LogError("Greška pri snimanju fiskalnog računa: {Message}", resp.Message);
					}
				}

				List<FiskalniRacunStavka> FRStavke = dbtool.DajBekapFRStavke(Globals.setZaProdavnicu.Prodavnica);
				int brojac = 1;

				foreach (var item in FRStavke)
				{
					string url = Globals.KonekcijaAPI + "/snimifrstavku/" + Globals.setZaProdavnicu.NazivBaze ;
					Response resp = _apiFun.PostAPI(url, JsonConvert.SerializeObject(item)).Result;
                    if (resp.Status == "OK")
                    {
                        _logger.LogInformation("Fiskalna stavka snimljena: {Id}", brojac++);
                        dbtool.SetujBekapFRStavku(item.Broj, item.Kasa);
                        dbtool.UpisiFRStavkuBekapLog(item, resp.Status, resp.Message, url);
                        LoggerFile.Log("DTS Stavka bekapovana: " + resp.Message + " Broj: " + item.Broj!.ToString() + " Kasa: " + item.Kasa + " url:" + url + " RBR: " + item.RBR + " Sifra: " + item.SifraArtikla + " Naziv: " + item.NazivArtikla + " Cena: " + item.Cena + " Prodajna cena: " + item.ProdajnaCena + " Kolicina: " + item.Kolicina + " Rabat: " + item.Rabat + " Iznos: " + item.Iznos);
                    }
                    else
                    {
                        _logger.LogError("Greška pri snimanju fiskalne stavke: {Message}", resp.Message);
						dbtool.UpisiFRStavkuBekapLog(item, resp.Status, resp.Message, url);
						LoggerFile.Log("DTS Stavka bekapovana: " + resp.Message + " Broj: " + item.Broj!.ToString() + " Kasa: " + item.Kasa + " url:" + url + " RBR: " + item.RBR + " Sifra: " + item.SifraArtikla + " Naziv: " + item.NazivArtikla + " Cena: " + item.Cena + " Prodajna cena: " + item.ProdajnaCena + " Kolicina: " + item.Kolicina + " Rabat: " + item.Rabat + " Iznos: " + item.Iznos);
                    }
                }

				List<Artikal> arts = dbtool.DajBekapArtikle(Globals.setZaProdavnicu.Prodavnica);

				foreach (var item in arts)
				{
					Response resp = _apiFun.PostAPI(Globals.KonekcijaAPI + "/snimiartikal/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(item)).Result;
					if (resp.Status == "OK")
					{
						_logger.LogInformation("Artikal snimljen: {Id}", item.Sifra);
						dbtool.SetujBekapArtikal(item.Sifra);
					}
					else
					{
						if (resp.Message.Contains("Artikal sa tom"))
						{
							dbtool.SetujBekapArtikal(item.Sifra);
						}
						else
							_logger.LogError("Greška pri snimanju artikla: {Message}", resp.Message);
					}
				}

				List<FRVrstaPlacanja> vps = dbtool.DajBekapVrstePlacanja(Globals.setZaProdavnicu.Prodavnica);

				foreach (var item in vps)
				{
					string datumVreme = item.Datum!;
					datumVreme = Convert.ToDateTime(datumVreme).ToString("yyyy-MM-dd");
					item.Datum = datumVreme;
					// POST + JSON: iznos ide kao broj sa tackom, nezavisno od regionalnih podesavanja racunara
					// (GET sa iznosom u URL-u je na sr kulturi slao "6,5" sto centralni API cita kao 65)
					Response resp = _apiFun.PostAPI(Globals.KonekcijaAPI + "/snimivrstuplacanja/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(item)).Result;
					if (resp.Status == "OK")
					{
						_logger.LogInformation("Vrsta placanja za racun snimljena: {Id}", item.Broj);
						dbtool.SetujBekapVrstaPlacanja(item.Prodavnica, item.Broj,item.Kasa,item.VrstaPlacanja);
						LoggerFile.Log("Vrsta placanja za racun snimljena: " + item.Broj);
					}
					else
					{
						_logger.LogError("Greška pri snimanju : {Message}", resp.Message);
						LoggerFile.Log("Greška pri snimanju VP : " + resp.Message);
					}
				}

				// kasiri ciji bekap na server nije uspeo pri unosu
				Controllers.MPLocalController.BekapZaostalihKasira(dbtool, Globals.setZaProdavnicu.Prodavnica);

				List<NalepnicaBekap> nps = dbtool.DajBekapNalepnice(Globals.setZaProdavnicu.Prodavnica);

				foreach (var item in nps)
				{
					Response resp = _apiFun.PostAPI(Globals.KonekcijaAPI + "/sniminalepnicu/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(item)).Result;
					if (resp.Status == "OK")
					{
						_logger.LogInformation("Nalepnica snimljena: {Id}", item.Broj);
						dbtool.SetujBekapNalepnica(item.Broj);
					}
					else
					{
						_logger.LogError("Greška pri snimanju nalepnice: {Message}", resp.Message);
					}
				}

				LoggerFile.Log("Termin mail DailyTask");

				if (string.IsNullOrEmpty(Globals.setZaProdavnicu.TerminZaPromet) == false)
				{
					TimeSpan termin = new TimeSpan();
					if (DateTime.TryParse(Globals.setZaProdavnicu.TerminZaPromet, out DateTime dt))
					{
						termin = dt.TimeOfDay;
					}
					else
					{
						LoggerFile.Log("*******  Greska u formatu termina ********");
					}
					DateTime now = DateTime.Now;

					LoggerFile.Log("Termin mail vreme za slanje: " + termin.ToString() + " timeofday: " + now.TimeOfDay.ToString());

					if (now.TimeOfDay >= termin && now.TimeOfDay <= (termin.Add(TimeSpan.FromMinutes(Globals.VremeBekapaMinuti))))
					{
						Globals._lastExecutionDate = now;
						string datum = DateTime.Now.ToString("yyyy-MM-dd");

						List<Promet> dnevniPromet = dbtool.DnevniPromet(Globals.setZaProdavnicu.Prodavnica, datum);

						List<PrometZaKnjigovodju> knjigoPromet = dbtool.DnevniPrometZaKnjigovodju(datum);
						ExcelFile ef = new ExcelFile();
						byte[] excelByte = ef.KreirajExcel(knjigoPromet);

						string bodi = Globals.DajPrometHtml(dnevniPromet, datum);
						using (var scope = _scopeFactory.CreateScope())
						{
							var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

							await emailService.SendAsync(Globals.setZaProdavnicu.EMailZaPromet!, "Dnevni promet", bodi);
							_logger.LogInformation("Mail promet sended at: {time}", DateTimeOffset.Now);
							LoggerFile.Log("--------------  Termin promet mail poslat u " + now.TimeOfDay.ToString());

							if (string.IsNullOrEmpty(Globals.setZaProdavnicu.EMailZaKnjigovodju) == false)
							{
								List<VrstePlacanja> vp = dbtool.DajVrstePlacanjaZaDatum(datum);
								await emailService.SendPromet(Globals.setZaProdavnicu.EMailZaKnjigovodju!, "Promet za knjigovođu", excelByte,datum,vp);
								_logger.LogInformation("Mail knjigopromet sended at: {time}", DateTimeOffset.Now);
								LoggerFile.Log("--------------  Termin promet za knjigovodju mail poslat u " + now.TimeOfDay.ToString());
							}
						}

					}
				}

				string r = await dbtool.PokreniMigraciju();
				_logger.LogInformation($"{r}");
				LoggerFile.Log(r);

				_logger.LogInformation("Background task completed at: {time}", DateTimeOffset.Now);
				LoggerFile.Log("Background task completed at " + DateTimeOffset.Now.TimeOfDay.ToString());

			}
		}

	}
}
