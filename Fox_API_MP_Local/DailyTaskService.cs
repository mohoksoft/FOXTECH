using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Responses;
using Fox_API_MP_Local.Utils;
using Newtonsoft.Json;
using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Reflection;

namespace Fox_API_MP_Local
{
	public class DailyTaskService : BackgroundService
	{
		private const string AppName = "Fox_API_MP_Local";
		private UpdateService? _updateService;
		private UpdateInfo? UpdateResult;

		private readonly ILogger<DailyTaskService> _logger;
		private readonly IServiceScopeFactory _scopeFactory;
		APIFun _apiFun = new APIFun();

		public DailyTaskService(ILogger<DailyTaskService> logger, IServiceScopeFactory scopeFactory)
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
					_logger.LogInformation("Starting execution at {Time}", startTime);

					// Perform your recurring task
					await ExecuteDailyTask();

					var duration = DateTime.Now - startTime;
					_logger.LogInformation("Execution completed in {Duration}", duration);

					Report.Status = "Execution completed in " + duration;
					Report.StartTime = startTime.ToString();
					Report.EndTime = DateTime.Now.ToString();
				}
				catch (Exception ex) when (ex is not OperationCanceledException)
				{
					_logger.LogError(ex, "Execution failed");
					Report.Status = "Execution failed";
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
			await Task.Run(() =>
			{
				Worker_DoWork2();

				var endTime = DateTime.Now;

				_logger.LogInformation($"ElapsedTime: {endTime}");
			});
		}

		public async void Worker_DoWork2()
		{
			_logger.LogInformation("Background task running at: {time}", DateTimeOffset.Now);

			//provera neta:
			// prva adresa ako ne radi onda i druga adresa , ako ne radi ni druga adresa onda greska: nemaneta = true
			bool nemaneta = false;

			if (await Globals.PingHostAsync("185.190.153.249", 2000) == false)
			{
				if (await Globals.PingHostAsync("89.216.26.169", 2000) == false)
					nemaneta = true;
				else
					Globals.KonekcijaAPI = "http://89.216.26.169:7270/maloprodaja/api";
			}
			else
				Globals.KonekcijaAPI = Globals.setZaProdavnicu.IpAdresaWEBServera + "/api";

			_logger.LogInformation("Radna konekcija: {KonekcijaAPI}", Globals.KonekcijaAPI);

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
						dbtool.SetujBekapFracun(item.Broj,item.Kasa);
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
					Response resp = _apiFun.PostAPI(Globals.KonekcijaAPI + "/snimifrstavku/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(item)).Result;
					if (resp.Status == "OK")
					{
						_logger.LogInformation("Fiskalna stavka snimljena: {Id}", brojac++);
						dbtool.SetujBekapFRStavku(item.Broj, item.Kasa);
					}
					else
					{
						_logger.LogError("Greška pri snimanju fiskalne stavke: {Message}", resp.Message);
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
						if(resp.Message.Contains("Artikal sa tom"))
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
					Response resp = _apiFun.GetAPI(Globals.KonekcijaAPI + "/snimivrstuplacanja/" + Globals.setZaProdavnicu.NazivBaze + "/" + item.Prodavnica + "/" + item.Kasa
							+ "/" + item.Broj + "/" + item.VrstaPlacanja + "/" + item.Iznos).Result;
					if (resp.Status == "OK")
					{
						_logger.LogInformation("Vrsta placanja za racun snimljena: {Id}", item.Broj);
						dbtool.SetujBekapVrstaPlacanja(item.Prodavnica, item.Broj);
					}
					else
					{
						_logger.LogError("Greška pri snimanju : {Message}", resp.Message);
					}
				}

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

				_logger.LogInformation("Background task completed at: {time}", DateTimeOffset.Now);

				//await CheckForUpdatesAsync(KonekcijaAPI);
			}
		}

		

		private async Task CheckForUpdatesAsync(string ApiBaseUrl)
		{
			// GetSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", "http://185.190.153.249:7270/Maloprodaja/api")
			//ApiBaseUrl = "http://185.190.153.249:7270/Maloprodaja/api"; 
			_updateService = new UpdateService(ApiBaseUrl, AppName);
			try
			{
				var version = Assembly.GetExecutingAssembly().GetName().Version;
				Console.WriteLine("Trenutna verzija: " + version!.ToString());
				UpdateResult = await _updateService.CheckForUpdatesAsync(version!);

				if (UpdateResult.UpdateAvailable)
				{
					var success = await _updateService.DownloadAndApplyUpdateAsync(UpdateResult);

					if (success)
					{
						Console.WriteLine("Nova verzija instalisana. Restartujte aplikaciju.");
					}
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Provera nove verzije nije uspela: {ex.Message}");
			}

		}

	}
}
