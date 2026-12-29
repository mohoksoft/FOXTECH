using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.VariantTypes;
using FluentFTP;
using Fox_API_MP_Local.AutoUpdate;
using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Responses;
using Fox_API_MP_Local.Utils;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Newtonsoft.Json;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Fox_API_MP_Local.Controllers
{
	[Route("[controller]/api")]
	[ApiController]
	public class MPLocalController : ControllerBase
	{
		private readonly IWebHostEnvironment? _env;
		private readonly IEmailService _email;
		private readonly IServiceScopeFactory _scopeFactory;
		private readonly ILogger<MPLocalController>? _logger;
		private const string UpdateFolder = "updates";
		private readonly IFileLogger _filelogger;
		APIFun _apiFun = new APIFun();

		private readonly SocketManagerN2 _webSocketManager;

		public MPLocalController(SocketManagerN2 webSocketManager, IFileLogger filelogger, IEmailService email, IServiceScopeFactory scopeFactory)
		{
			_webSocketManager = webSocketManager;
			_filelogger = filelogger;
			_email = email;
			_scopeFactory = scopeFactory;
		}

		[HttpGet("autocheck")]
		public Response AutoCheck()
		{
			Response response = new Response();
			response.Status = "OK";
			response.Message = "AutoCheck";

			var config = new ConfigurationBuilder()
				.AddJsonFile("appsettings.json") // Requires Microsoft.Extensions.Configuration.Json
				.Build();

			var worker = new UpdateWorker(config);
			response = worker.IsUpdateAvailableAsync().Result;

			return response;
		}

		[HttpGet("getversion")]
		public Response Version()
		{
			Response response = new Response();
			response.Status = "OK";
			response.Message = Globals.TekucaVerzijaAplikacije.ToString();

			return response;
		}

		[HttpGet("getinstallpath")]
		public Response GetInstallPath()
		{
			Response response = new Response();
			response.Status = "OK";
			response.Message = AppContext.BaseDirectory;

			return response;
		}

		// GET: api/updates/check?currentVersion=1.0.0&appName=MyWpfApp
		[HttpGet("check")]
		public async Task<IActionResult> CheckForUpdate([FromQuery] string currentVersion, [FromQuery] string appName)
		{
			try
			{
				// Validate input
				if (string.IsNullOrWhiteSpace(appName) || string.IsNullOrWhiteSpace(currentVersion))
				{
					return BadRequest("Both appName and currentVersion parameters are required.");
				}

				// Get the latest version info file
				var versionFile = Path.Combine(_env!.ContentRootPath, UpdateFolder, appName, "latest.json");

				if (!System.IO.File.Exists(versionFile))
				{
					_logger!.LogWarning("Version file not found for app: {AppName}", appName);
					return NotFound("No update information available for this application.");
				}

				// Read and parse the version info
				string? versionInfoJson = await System.IO.File.ReadAllTextAsync(versionFile);
				var versionInfo = System.Text.Json.JsonSerializer.Deserialize<UpdateVersionInfo>(versionInfoJson);

				// Compare versions
				var current = System.Version.Parse(currentVersion);
				var latest = System.Version.Parse(versionInfo!.Version!);

				var response = new UpdateCheckResponse
				{
					UpdateAvailable = latest > current,
					CurrentVersion = currentVersion,
					LatestVersion = versionInfo.Version,
					IsMandatory = versionInfo.IsMandatory && (current < System.Version.Parse(versionInfo.MinSupportedVersion!)),
					ReleaseNotes = versionInfo.ReleaseNotes,
					//DownloadUrl = versionInfo.DownloadUrl ?? Url.Action("DownloadUpdate", new { version = versionInfo.Version, appName }),
					DownloadUrl = versionInfo.DownloadUrl ?? $"/download?version={versionInfo.Version}&appName={appName}",
					PublishedDate = versionInfo.PublishedDate,
					FileSize = versionInfo.FileSize,
					Checksum = versionInfo.Checksum
				};

				return Ok(response);
			}
			catch (Exception ex)
			{
				_logger!.LogError(ex, "Error checking for updates");
				return StatusCode(500, "An error occurred while checking for updates.");
			}
		}

		// GET: api/updates/download?version=1.2.3&appName=MyWpfApp
		[HttpGet("download")]
		public IActionResult DownloadUpdate([FromQuery] string version, [FromQuery] string appName)
		{
			try
			{
				// Validate input
				if (string.IsNullOrWhiteSpace(appName) || string.IsNullOrWhiteSpace(version))
				{
					return BadRequest("Both appName and version parameters are required.");
				}

				// Find the update package
				var updateFolder = Path.Combine(_env!.ContentRootPath, UpdateFolder, appName);
				var packageFile = Directory.GetFiles(updateFolder, $"{appName}.*")
					.FirstOrDefault(f => f.EndsWith(".zip") || f.EndsWith(".exe") || f.EndsWith(".msi"));
				//var packageFile = Directory.GetFiles(updateFolder, $"{appName}-{version}.*")
				//	.FirstOrDefault(f => f.EndsWith(".zip") || f.EndsWith(".exe") || f.EndsWith(".msi"));

				if (packageFile == null)
				{
					_logger!.LogWarning("Package not found for app: {AppName} version: {Version}", appName, version);
					return NotFound("Requested update package not found.");
				}

				// Get file info
				var fileInfo = new FileInfo(packageFile);
				var fileStream = System.IO.File.OpenRead(packageFile);

				// Return the file
				//return File(fileStream, "application/octet-stream", $"{appName}-{version}{Path.GetExtension(packageFile)}");
				return File(fileStream, "application/octet-stream", $"{appName}{Path.GetExtension(packageFile)}");
			}
			catch (Exception ex)
			{
				_logger!.LogError(ex, "Error downloading update package");
				return StatusCode(500, "An error occurred while downloading the update.");
			}
		}

		[HttpGet]
		[Route("healthcheck")]
		public Response GetHealthCheck()
		{
			Response response = new Response();

			response.Status = "OK";
			response.Message = "HealthCheck";

			return response;
		}

		[HttpGet]
		[Route("loginkasa/{sifraprodavnice}/{sifrakase}/{lozinka}")]
		public LogInResponse LogInKasa(int robnakuca, int sifraprodavnice, int sifrakase, string lozinka)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			LogInResponse response = dbtool.LoginKasa(sifraprodavnice, sifrakase, lozinka);

			return response;
		}

		[HttpGet]
		[Route("sifarnikprodavnica")]
		public List<Prodavnica> DajSifarnikProdavnica()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Prodavnica> response = dbtool.DajSifarnikProdavnica();

			return response;
		}

		[HttpPost]
		[Route("snimisetovanjazaprodavnicu")]
		public Response SnimiSetovanjaZaProdavnicu([FromBody] SetovanjaZaProdavnicu model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SnimiSetovanjaZaProdavnicu(model);

			return resp;
		}

		[HttpGet]
		[Route("dajsetovanjazaprodavnicu")]
		public  SetovanjaZaProdavnicu GetSetsAsync()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			SetovanjaZaProdavnicu resp = dbtool.DajSetovanjaZaProdavnicuAsync();

			return resp;
		}

		[HttpGet]
		[Route("dajsifarnikkasa")]
		public List<Kasa> GetKase()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Kasa> resp = dbtool.DajSifarnikKasa();

			return resp;
		}

		[HttpPost]
		[Route("snimikasu")]
		public Response SnimiKasu([FromBody] Kasa model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SnimiKasu(model);

			return resp;
		}

		[HttpGet]
		[Route("dajprevode")]
		public List<Translated> GetTranslated()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Translated> resp = dbtool.DajRecnik();

			return resp;
		}

		[HttpPost]
		[Route("snimiprevode")]
		public Response SnimiPrevode([FromBody] List<Translated> model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SnimiRecnik(model);

			return resp;
		}

		[HttpGet]
		[Route("snimiprevod/{srpski}/{kineski}")]
		public Response SnimiPrevod(string srpski, string kineski)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SnimiRec(srpski, kineski);

			return resp;
		}

		[HttpGet]
		[Route("dajnoveprevodezakasu/{prodavnica}/{kasa}")]
		public List<Translated> DajNovePrevode(int prodavnica, int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			List<Translated> resp = dbtool.DajNovePrevodeZaKasu(prodavnica, kasa);

			return resp;
		}

		[HttpPost]
		[Route("potvrdanovihprevodazakasu/{prodavnica}/{kasa}")]
		public Response PotvrdaPrevoda([FromBody] List<Translated> model, int prodavnica, int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.PotvrdaNovihPrevodaZaKasu(model, prodavnica, kasa);

			return resp;
		}

		[HttpGet]
		[Route("dajfrperiod/{sifraprodavnice}/{kasa}/{pfr}/{datumod}/{datumdo}")]
		public List<FiskalniRacun> DajFRPeriod(int sifraprodavnice, int kasa, string pfr, string datumod, string datumdo)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<FiskalniRacun> resp = dbtool.DajFRPeriod(sifraprodavnice, kasa, pfr, datumod, datumdo);

			return resp;
		}

		[HttpGet]
		[Route("dajprometperiod/{sifraprodavnice}/{datumod}/{datumdo}")]
		public List<PrometPeriod> DajPrometPeriod(int sifraprodavnice, string datumod, string datumdo)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<PrometPeriod> resp = dbtool.DajPrometZaPeriod(sifraprodavnice, datumod, datumdo);

			return resp;
		}

		[HttpGet]
		[Route("dajprometdan/{sifraprodavnice}/{datum}")]
		public List<Promet> DajPrometDan(int sifraprodavnice, string datum)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Promet> resp = dbtool.DajPrometZaDan(sifraprodavnice, datum);

			return resp;
		}

		[HttpGet]
		[Route("dajfrzabroj/{sifraprodavnice}/{kasa}/{pfr}/{broj}")]
		public FiskalniRacun DajFRBroj(int sifraprodavnice, int kasa, string pfr, int broj)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			FiskalniRacun resp = dbtool.DajFRZaBroj(sifraprodavnice, kasa, pfr, broj);

			return resp;
		}

		[HttpGet]
		[Route("dajfrstavkezabroj/{sifraprodavnice}/{kasa}/{pfr}/{broj}")]
		public List<FiskalniRacunStavka> DajFRStavkeBroj(int robnakuca, int sifraprodavnice, int kasa, string pfr, int broj)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<FiskalniRacunStavka> resp = dbtool.DajFRStavkeZaBroj(robnakuca, sifraprodavnice, kasa, pfr, broj);

			return resp;
		}

		[HttpGet]
		[Route("dajfrnovibroj/{sifraprodavnice}/{kasa}/{pfr}")]
		public Response DajFRNoviBroj(int sifraprodavnice, int kasa, string pfr)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Response resp = dbtool.DajFRNoviBroj(sifraprodavnice, kasa, pfr);

			return resp;
		}

		[HttpPost]
		[Route("snimifrzaglavlje")]
		public Response SnimiFRZaglavlje([FromBody] FiskalniRacun model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SnimiFRZaglavlje(model);

			if (resp.Status == "OK")
			{
				APIFun _apiFun = new APIFun();

				resp = _apiFun.PostAPI(Globals.KonekcijaAPI + "/snimifrzaglavlje/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(model)).Result;
			}

			return resp;
		}

		[HttpPost]
		[Route("snimifrstavku")]
		public async Task<Response> SnimiFRStavkuAsync([FromBody] FiskalniRacunStavka model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			//Response resp = dbtool.SnimiFRStavku(model);
			Response resp = await dbtool.SnimiFRStavkuAsync(model);
			string url = "";

            if (resp.Status == "OK")
            {
                APIFun _apiFun = new APIFun();

                url = Globals.KonekcijaAPI + "/snimifrstavku/" + Globals.setZaProdavnicu.NazivBaze;

                resp = _apiFun.PostAPI(url, JsonConvert.SerializeObject(model)).Result;
                if (resp.Status == "OK")
                {
                    dbtool.SetujBekapFStavka(model.Broj, model.RBR, model.Kasa);
					dbtool.UpisiFRStavkuBekapLog(model, resp.Status, resp.Message, url);
					await _filelogger.LogAsync("Stavka bekapovana: " + resp.Message + " Broj: " + model.Broj!.ToString() + " Kasa: " + model.Kasa + " RBR: " + model.RBR + " Sifra: " + model.SifraArtikla + " Naziv: " + model.NazivArtikla + " Cena: " + model.Cena + " Prodajna cena: " + model.ProdajnaCena + " Kolicina: " + model.Kolicina + " Rabat: " + model.Rabat + " Iznos: " + model.Iznos);
                }
                else
                {
                    // stavka je snimljena u prodavnici, samo nije stigla na udaljeni server - izmena mora da ostane u logu (Pracenje ispravki 2)
                    dbtool.UpisiFRStavkuBekapLog(model, resp.Status, resp.Message, url);
                    await _filelogger.LogAsync("Greska 88pri slanju stavke na API: " + resp.Message + " Broj: " + model.Broj!.ToString() + " url:" + url + " Kasa: " + model.Kasa + " RBR: " + model.RBR + " Sifra: " + model.SifraArtikla + " Naziv: " + model.NazivArtikla + " Cena: " + model.Cena + " Prodajna cena: " + model.ProdajnaCena + " Kolicina: " + model.Kolicina + " Rabat: " + model.Rabat + " Iznos: " + model.Iznos);
                }
            }
            else
            {
				dbtool.UpisiFRStavkuBekapLog(model, resp.Status, resp.Message, url);
				await _filelogger.LogAsync("Stavka baza: " + resp.Message + " Broj: " + model.Broj!.ToString() + " url:" + url + " Kasa: " + model.Kasa + " RBR: " + model.RBR + " Sifra: " + model.SifraArtikla + " Naziv: " + model.NazivArtikla + " Cena: " + model.Cena + " Prodajna cena: " + model.ProdajnaCena + " Kolicina: " + model.Kolicina + " Rabat: " + model.Rabat + " Iznos: " + model.Iznos);
            }

            return resp;
		}

		[Route("snimifiskalniracun")]
		[HttpPost]
		public async Task<Response> SnimiFiskalniRacunAsync([FromBody] FiskalniRacun model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			//Response resp = dbtool.SnimiFiskalniRacun(model);
			Response resp = await dbtool.SnimiFiskalniRacunAsync(model);

			if (resp.Status == "OK")
			{
				APIFun _apiFun = new APIFun();
				resp = _apiFun.PostAPI(Globals.KonekcijaAPI + "/snimifiskalniracun/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(model)).Result;
				if (resp.Status == "OK")
				{
					dbtool.SetujBekapFracun(model.Broj, model.Kasa);
				}
			}


			return resp;
		}

		[HttpPost]
		[Route("updatefrstavke")]
		public Response UpdateFRStavku([FromBody] FiskalniRacunStavka model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.UpdateFRStavke(model);



			return resp;
		}

		[HttpGet]
		[Route("fiskalizacijaracuna/{sifraprodavnice}/{kasa}/{broj}")]
		public Response FiskalizacijaRacuna(int sifraprodavnice, int kasa, int broj)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.FiskalizacijaRacuna(sifraprodavnice, kasa, broj);

			if (resp.Status == "OK")
			{
				APIFun _apiFun = new APIFun();

				string apiUrl = Globals.KonekcijaAPI + "/fiskalizacijaracuna/" + Globals.setZaProdavnicu.NazivBaze + "/" + sifraprodavnice + "/" + kasa + "/" + broj;
				resp = _apiFun.GetAPI(apiUrl).Result;
				if (resp.Status == "OK")
				{
					dbtool.SetujBekapFracun(broj, kasa);
				}
			}

			return resp;
		}

		[HttpGet]
		[Route("brisifrstavku/{sifraprodavnice}/{kasa}/{pfr}/{broj}/{rbr}")]
		public Response BrisiFRStavku(int sifraprodavnice, int kasa, string pfr, int broj, int rbr)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.BrisiFRStavku(sifraprodavnice, kasa, pfr, broj, rbr);

			return resp;
		}

		[HttpGet]
		[Route("brisisvefrstavke/{sifraprodavnice}/{kasa}/{pfr}/{broj}")]
		public Response BrisiFRStavku(int sifraprodavnice, int kasa, string pfr, int broj)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.BrisiSveFRStavke(sifraprodavnice, kasa, pfr, broj);
			return resp;
		}

		[HttpGet]
		[Route("updatebrisanjefrstavke/{sifraprodavnice}/{kasa}/{pfr}/{broj}/{rbr}")]
		public Response UpdateBrisiFRStavku(int sifraprodavnice, int kasa, string pfr, int broj, int rbr)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.UpdateBrisanjeFRStavke(sifraprodavnice, kasa, pfr, broj, rbr);
			return resp;
		}

		[HttpGet]
		[Route("updatebrisanjesvefrstavke/{sifraprodavnice}/{kasa}/{pfr}/{broj}")]
		public Response UpdateBrisiSveFRStavku(int sifraprodavnice, int kasa, string pfr, int broj)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.UpdateBrisiSveFRStavke(sifraprodavnice, kasa, pfr, broj);
			return resp;
		}

		[HttpPost]
		[Route("snimivrstuplacanja")]
		public async Task<Response> SnimiVrstuPlacanjaAsync([FromBody] FRVrstaPlacanja model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = await dbtool.SnimiFRVrstuPlacanjaAsync(model);

			if (resp.Status == "OK")
			{
				APIFun _apiFun = new APIFun();
				resp.Status = "";

				resp = _apiFun.PostAPI(Globals.KonekcijaAPI + "/snimivrstuplacanja/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(model)).Result;
				if (resp.Status == "OK")
				{
					dbtool.SetujBekapVrstaPlacanja(model.Prodavnica, model.Broj,model.Kasa,model.VrstaPlacanja);
				}
			}

			return resp;
		}

		[HttpGet]
		[Route("snimivrstuplacanja/{sifraprodavnice}/{kasa}/{broj}/{vrstaplacanja}/{iznos}/{datum}")]
		public Response SnimiVP(int sifraprodavnice, int kasa, int broj, int vrstaplacanja, float iznos, string datum)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			datum = Globals.ParseDatumString(datum);
			Response resp = dbtool.SnimiVrstuPlacanja(sifraprodavnice, kasa, broj, vrstaplacanja, iznos, datum);

			if (resp.Status == "OK")
			{
				APIFun _apiFun = new APIFun();

				resp = _apiFun.GetAPI(Globals.KonekcijaAPI + "/snimivrstuplacanja/" + Globals.setZaProdavnicu.NazivBaze + "/" + sifraprodavnice + "/" + kasa
							+ "/" + broj + "/" + vrstaplacanja + "/" + iznos.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/" + datum).Result;
				if (resp.Status == "OK")
				{
					dbtool.SetujBekapVrstaPlacanja(sifraprodavnice, broj, kasa, vrstaplacanja);
				}
			}

			return resp;
		}

		[HttpPost]
		[Route("snimipfrbroj")]
		public async Task<Response> SnimiPFRBroj([FromBody] Suf model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = await dbtool.SnimiPFRFiskalnogAsync(model);

			if (resp.Status == "OK")
			{
				APIFun _apiFun = new APIFun();

				resp = _apiFun.PostAPI(Globals.KonekcijaAPI + "/snimipfrbroj/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(model)).Result;
				if (resp.Status == "OK")
				{
					dbtool.SetujBekapPFR(model.Prodavnica, model.Kasa, model.Broj);
					await _filelogger.LogAsync("PFR bekapovan: " + resp.Message + " Broj: " + model.Broj!.ToString() + " Kasa: " + model.Kasa);
				}
				else
				{
					await _filelogger.LogAsync("Greska pri slanju PFR na API: " + resp.Message + " Broj: " + model.Broj!.ToString() + " Kasa: " + model.Kasa);
				}
			}
			else
			{
				await _filelogger.LogAsync("PFR baza: " + resp.Message + " Broj: " + model.Broj!.ToString() + " Kasa: " + model.Kasa);
			}

			return resp;
		}

		[HttpGet]
		[Route("dajbekapfrstavke/{prodavnica}")]
		public List<FiskalniRacunStavka> DajBekapFRStavke(int prodavnica)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			List<FiskalniRacunStavka> resp = dbtool.DajBekapFRStavke(prodavnica);

			return resp;
		}

		[HttpGet]
		[Route("bekapujsvenebekapovanestavke/{prodavnica}")]
		public List<FiskalniRacunStavka> BekapujSveStavke(int prodavnica)
		{
			List<FiskalniRacunStavka> resp = new List<FiskalniRacunStavka>();
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			List<FiskalniRacunStavka> FRStavke = dbtool.DajBekapFRStavke(prodavnica);

			foreach (var item in FRStavke)
			{
				Response r = _apiFun.PostAPI(Globals.KonekcijaAPI + "/snimifrstavku/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(item)).Result;
				if (r.Status == "OK")
				{
					dbtool.SetujBekapFRStavku(item.Broj, item.Kasa);
					resp.Add(item);
				}

			}

			return resp;
		}

		[HttpGet]
		[Route("dnevnipromet/{sifraprodavnice}/{datum}")]
		public List<Promet> DnevnoPromet(int sifraprodavnice, string datum)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			List<Promet> resp = dbtool.DnevniPromet(sifraprodavnice, datum);

			return resp;
		}

		[HttpGet]
		[Route("skidanjesastanja/{sifraprodavnice}/{sifraartikla}/{kolicina}")]
		public Response SkidanjeSaStanja(int sifraprodavnice, int sifraartikla, float kolicina)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SkidanjeSaStanja(sifraprodavnice, sifraartikla, kolicina);
			return resp;
		}

		[HttpPost]
		[Route("snimiartikal")]
		public Response SnimiArtikal([FromBody] Artikal model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SnimiArtikal(model);

			if (resp.Status == "OK")
			{
				// obavesti sve websocket klijente da ima novi artikal
				MessageWS mw = new MessageWS
				{
					MsgCode = "NoviArtikal",
					Message = "Novi artikal je dodat u bazu.",
					Art = model
				};
				ArtikalPopis artPopis = new ArtikalPopis
				{
					SifraArtikla = (short)model.Sifra,
					Naziv = model.NazivSrpski,
					KolicinaPopis = 0,
					Cena = model.Cena
				};
				mw.ArtPopis = artPopis;
				_ = _webSocketManager.BroadcastAsync(mw);
			}

			return resp;
		}

		[HttpPost]
		[Route("updateartikal")]
		public Response UpdateArtikal([FromBody] Artikal model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.UpdateArtikal(model);

			if (resp.Status == "OK")
			{
				// obavesti sve websocket klijente da je artikal azuriran
				MessageWS mw = new MessageWS
				{
					MsgCode = "AzurirajArtikal",
					Message = "Artikal je azuriran.",
					Art = model
				};
				_ = _webSocketManager.BroadcastAsync(mw);
			}

			return resp;
		}

		[HttpGet]
		[Route("dajartikle/{sifraprodavnice}")]
		public List<Artikal> DajArtikle(int sifraprodavnice)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajArtikle(sifraprodavnice);
		}

		[HttpGet]
		[Route("dajartikalpobc/{sifraprodavnice}/{barcod}")]
		public Artikal DajArtikal(int sifraprodavnice, string barcod)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Artikal resp = dbtool.DajArtikal(sifraprodavnice, barcod);

			return resp;
		}

		[HttpGet]
		[Route("dajartikalposifri/{sifraprodavnice}/{sifra}")]
		public Artikal DajArtikalPoSifri(int sifraprodavnice, int sifra)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Artikal resp = dbtool.DajArtikal(sifraprodavnice, sifra);

			return resp;
		}

		[HttpGet]
		[Route("dajnovusifruartikla")]
		public Response DajNovuSifruArtikla()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Response resp = dbtool.DajNovuSifruArtikla();

			return resp;
		}

		[HttpGet]
		[Route("brisiartikal/{sifra}")]
		public Response BrisiArtikal(int sifra)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Response resp = dbtool.BrisiArtikal(sifra);

			if (resp.Status == "OK")
			{
				// obavesti sve websocket klijente da je artikal obrisan
				MessageWS mw = new MessageWS
				{
					MsgCode = "BrisiArtikal",
					Message = "Artikal je obrisan.",
					Art = new Artikal { Sifra = sifra }
				};
				_ = _webSocketManager.BroadcastAsync(mw);
			}

			return resp;
		}

		[HttpGet]
		[Route("dajartiklezabrisanje/{kasa}")]
		public List<long> ArtikliZaBrisanje(int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<long> resp = dbtool.DajArtikleZaBrisanje(kasa);

			return resp;
		}

		[HttpGet]
		[Route("potvrdaobrisanogartiklazakasu/{sifra}/{kasa}")]
		public Response PotvrdaObrisanogArtiklaZaKasu(int sifra,int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Response resp = dbtool.PotvrdaObrisanogArtiklaZaKasu(sifra,kasa);

			return resp;
		}

		[HttpGet]
		[Route("dajrobnegrupe/{sifraprodavnice}")]
		public List<Sifarnik> DajRobneGrupe(int sifraprodavnice)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Sifarnik> resp = dbtool.DajRobneGrupe(sifraprodavnice);

			return resp;
		}

		[HttpGet]
		[Route("dajporeskestope")]
		public List<Sifarnik> DajPoreskeStope()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Sifarnik> resp = dbtool.DajPoreskeStope();

			return resp;
		}

		[HttpGet]
		[Route("dajtransakcije")]
		public List<Sifarnik> DajTransakcije()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Sifarnik> resp = dbtool.DajTransakcije();

			return resp;
		}

		[HttpGet]
		[Route("dajvrsteidentifikacije")]
		public List<Sifarnik> DajVrsteIdentifikacije()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Sifarnik> resp = dbtool.DajVrsteIdentifikacije();

			return resp;
		}

		[HttpGet]
		[Route("dajvrsteplacanja")]
		public List<Sifarnik> DajVrstePlacanja()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Sifarnik> resp = dbtool.DajVrstePlacanja();

			return resp;
		}

		[HttpGet]
		[Route("dajvrsteracuna")]
		public List<Sifarnik> DajVrsteRacuna()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Sifarnik> resp = dbtool.DajVrsteRacuna();

			return resp;
		}

		[HttpGet]
		[Route("dajosnovnepodatke/{prodavnica}")]
		public OsnovniPodaci fOsnovniPodaci(int prodavnica)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			OsnovniPodaci resp = dbtool.DajOsnovnePodatke(prodavnica);

			return resp;
		}

		[HttpGet("websocket/connect/{userId}")]
		public async Task<IActionResult> ConnectWebSocket(string userId)
		{
			if (HttpContext.WebSockets.IsWebSocketRequest)
			{
				var socket = await HttpContext.WebSockets.AcceptWebSocketAsync();
				_webSocketManager.AddSocket(userId, socket);

				Console.WriteLine("User " + userId + " joined.");

				await _webSocketManager.HandleSocketAsync(socket, userId, HttpContext.Abort);

				return new EmptyResult();
			}
			else
			{
				return BadRequest("Not a WebSocket request.");
			}
		}

		[HttpGet("dajslobodantcpid")]
		public Response DajSlobodanTCPID()
		{
			Response resp = new Response();

			resp.Status = "OK";
			resp.Message = _webSocketManager.GetNextSocketID().ToString();

			return resp;
		}

		[HttpPost("websocket/sendpersonalmsg")]
		public async Task<IActionResult> SendMessageToUser([FromBody] MessageWS message)
		{
			await _webSocketManager.SendMessageAsync(message);
			return Ok();
		}

		[HttpGet]
		[Route("dajnoveartiklezakasu/{sifraprodavnice}/{kasa}")]
		public List<Artikal> DajNoveArtikle(int sifraprodavnice, int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Artikal> resp = dbtool.DajNoveArtikleZaKasu(sifraprodavnice, kasa);

			return resp;
		}

		//[HttpGet("dajnoveartiklezakasu/{prodavnica}/{kasa}")]
		//public async Task GetNoveArtikleStream(int prodavnica, int kasa)
		//{
		//	var lista = new List<Artikal>();
		//	Response.ContentType = "application/json; charset=utf-8";

		//	await using var writer = new Utf8JsonWriter(Response.Body, new JsonWriterOptions
		//	{
		//		Indented = false,
		//		SkipValidation = true
		//	});

		//	await using (var connection = new SqlConnection(Globals.DajKonekcijuZaGlavnuBazu()))
		//	{
		//		await connection.OpenAsync();

		//		string sql = @"SELECT sa.Grupa, sa.Sifra, sa.NazivSrpski, sa.NazivKineski, sa.Opis,
		//			sa.KataloskiBroj, sa.BarCod, sa.JedinicaMere, sa.TipPoreskeStope,
		//			sa.Pasivan, l.Zaliha, l.Cena
		//			FROM dbo.SifarnikArtikli sa
		//			INNER JOIN dbo.Lager l ON sa.Sifra = l.SifraArtikla
		//			WHERE sa.Sifra NOT IN (
		//			SELECT Sifra FROM dbo.PreuzetiNoviArtikli
		//			WHERE Prodavnica = @Prodavnica AND Kasa = @Kasa)
		//			AND l.Prodavnica = @Prodavnica";

		//		await using var command = new SqlCommand(sql, connection);
		//		command.Parameters.AddWithValue("@Prodavnica", prodavnica);
		//		command.Parameters.AddWithValue("@Kasa", kasa);

		//		await using var reader = await command.ExecuteReaderAsync();

		//		// Početak JSON niza
		//		writer.WriteStartArray();

		//		// Indeksi kolona
		//		int iGrupa = reader.GetOrdinal("Grupa");
		//		int iSifra = reader.GetOrdinal("Sifra");
		//		int iNazivSrpski = reader.GetOrdinal("NazivSrpski");
		//		int iNazivKineski = reader.GetOrdinal("NazivKineski");
		//		int iOpis = reader.GetOrdinal("Opis");
		//		int iKataloskiBroj = reader.GetOrdinal("KataloskiBroj");
		//		int iBarCod = reader.GetOrdinal("BarCod");
		//		int iJedinicaMere = reader.GetOrdinal("JedinicaMere");
		//		int iTipPoreskeStope = reader.GetOrdinal("TipPoreskeStope");
		//		int iPasivan = reader.GetOrdinal("Pasivan");
		//		int iZaliha = reader.GetOrdinal("Zaliha");
		//		int iCena = reader.GetOrdinal("Cena");

		//		// Piši JSON objekat za svaki red
		//		while (await reader.ReadAsync())
		//		{
		//			writer.WriteStartObject();

		//			writer.WriteNumber("Prodavnica", prodavnica);
		//			writer.WriteNumber("Grupa", reader.IsDBNull(iGrupa) ? 0 : reader.GetInt32(iGrupa));
		//			writer.WriteNumber("Sifra", reader.IsDBNull(iSifra) ? 0 : reader.GetInt32(iSifra));
		//			writer.WriteString("NazivSrpski", reader.IsDBNull(iNazivSrpski) ? "" : reader.GetString(iNazivSrpski));
		//			writer.WriteString("NazivKineski", reader.IsDBNull(iNazivKineski) ? "" : reader.GetString(iNazivKineski));
		//			writer.WriteString("Opis", reader.IsDBNull(iOpis) ? "" : reader.GetString(iOpis));
		//			writer.WriteString("KataloskiBroj", reader.IsDBNull(iKataloskiBroj) ? "" : reader.GetString(iKataloskiBroj));
		//			writer.WriteString("BarCod", reader.IsDBNull(iBarCod) ? "" : reader.GetString(iBarCod));
		//			writer.WriteString("JedinicaMere", reader.IsDBNull(iJedinicaMere) ? "" : reader.GetString(iJedinicaMere));
		//			writer.WriteNumber("TipPoreskeStope", reader.IsDBNull(iTipPoreskeStope) ? 0 : reader.GetInt32(iTipPoreskeStope));
		//			writer.WriteNumber("Cena", reader.IsDBNull(iCena) ? 0 : Convert.ToDecimal(reader.GetValue(iCena)));
		//			writer.WriteNumber("Zaliha", reader.IsDBNull(iZaliha) ? 0 : Convert.ToDecimal(reader.GetValue(iZaliha)));
		//			writer.WriteBoolean("Pasivan", !reader.IsDBNull(iPasivan) && reader.GetBoolean(iPasivan));

		//			writer.WriteEndObject();

		//			// povremeno flush-uj da klijent odmah dobije podatke
		//			if (lista.Count % 1000 == 0)
		//				await writer.FlushAsync();
		//		}

		//		writer.WriteEndArray();
		//		await writer.FlushAsync();
		//	}
		//}


		[HttpPost]
		[Route("potvrdanovihartikalazakasu/{prodavnica}/{kasa}")]
		public Response PotvrdaArtikala([FromBody] List<Artikal> model, int prodavnica, int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.PotvrdaNovihArtikalaZaKasu(model, prodavnica, kasa);

			return resp;
		}

		[HttpGet]
		[Route("dajnalepnice/{sifraprodavnice}/{user}")]
		public List<Nalepnica> DajNalepnice(int sifraprodavnice, string user)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Nalepnica> resp = dbtool.DajNalepnice(sifraprodavnice, user);

			return resp;
		}

		[HttpGet]
		[Route("dajnalepnicezabroj/{sifraprodavnice}/{broj}/{username}")]
		public List<Nalepnica> DajNalepniceZaBroj(int sifraprodavnice, int broj, string username)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Nalepnica> resp = dbtool.DajNalepniceZaBroj(sifraprodavnice, broj, username);

			return resp;
		}

		[HttpGet]
		[Route("dajnalepnicezasifru/{sifraprodavnice}/{sifraartikla}")]
		public List<Nalepnica> DajNalepniceZaSifru(int sifraprodavnice, int sifraartikla)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Nalepnica> resp = dbtool.DajNalepniceZaSifruArtikla(sifraprodavnice, sifraartikla);

			return resp;
		}

		[HttpPost]
		[Route("sniminalepnicu")]
		public Response SnimiNalepnicu([FromBody] Nalepnica model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SnimiNalepnicu(model);

			if (resp.Status == "OK")
			{
				APIFun _apiFun = new APIFun();

				resp = _apiFun.PostAPI(Globals.KonekcijaAPI + "/sniminalepnicu/" + Globals.setZaProdavnicu.NazivBaze, JsonConvert.SerializeObject(model)).Result;
				if (resp.Status == "OK")
				{
					dbtool.SetujBekapNalepnica(model.Broj);
				}
			}

			return resp;
		}

		[HttpPost]
		[Route("updatenalepnica")]
		public Response UpdateNalepnica([FromBody] Nalepnica model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.UpdateNalepnica(model);

			return resp;
		}

		[HttpGet]
		[Route("dajnovibrojnalepnice/{prodavnica}/{username}")]
		public Response DajNoviBrojNalepnice(int prodavnica, string username)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Response resp = dbtool.DajNoviBrojNalepnice(prodavnica, username);

			return resp;
		}

		[HttpGet]
		[Route("dajbrojevenalepnica/{prodavnica}/{username}")]
		public List<int> DajBrojeveNalepnica(int prodavnica, string username)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<int> resp = dbtool.DajBrojeveNalepnica(prodavnica, username);

			return resp;
		}

		[HttpPost]
		[Route("brisiartikalnalepnice")]
		public Response BrisiArtikalNalepnice([FromBody] Nalepnica model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.BrisiArtikalNalepnice(model);

			return resp;
		}

		[HttpPost]
		[Route("snimistavkupopisa/{rezim}/{serverskovreme}")]
		public Response SnimiStavkuPopisa([FromBody] ArtikalPopis model, string rezim, bool serverskovreme)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = new Response();

			switch (rezim)
			{
				case "Dodavanje":
					resp = dbtool.DodajStavkuPopisa(model, serverskovreme);
					break;
				case "Korekcija":
					resp = dbtool.SnimiStavkuPopisa(model);
					break;
				case "Brisanje":
					resp = dbtool.BrisiStavkuPopisa(model);
					break;
			}


			if (resp.Status == "OK")
			{
				// obavesti sve websocket klijente da je uneta nova stavka popisa
				MessageWS mw = new MessageWS
				{
					MsgCode = "PopisNovaStavka",
					Message = "Novi artikal je dodat u popis.",
					ArtPopis = model
				};
				mw.ArtPopis.BrojPopisa = Globals.TekuciBrojPopisa;
				mw.MsgCode = resp.Message;

				_ = _webSocketManager.BroadcastAsync(mw);
			}

			return resp;
		}

		[HttpGet]
		[Route("knjizipopis/{brojpopisa}")]
		public Response KnjiziPopis(int brojpopisa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Response resp = dbtool.KnjiziPopis(brojpopisa);

			return resp;
		}

		[HttpGet]
		[Route("dajpopise")]
		public List<Popis> DajPopise()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Popis> resp = dbtool.DajPopise();

			return resp;
		}

		[HttpGet]
		[Route("dajstavkepopisa/{brojpopisa}")]
		public List<PopisStavke> DajStavkePopisa(int brojpopisa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<PopisStavke> resp = dbtool.DajStavkePopisa(brojpopisa);

			return resp;
		}

		[HttpGet]
		[Route("dajvrednostpopisa/{brojpopisa}")]
		public Response DajVrednostPopisa(int brojpopisa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Response resp = dbtool.DajVrednostPopisa(brojpopisa);

			return resp;
		}

		[HttpGet]
		[Route("getbekapstavke/{prodavnica}")]
		public ActionResult<PagedResult<FiskalniRacunStavka>> GetBekapFRStavke(int prodavnica, [FromQuery] PaginationParams pagination)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			var result = dbtool.DajBekapFRStavkePaged(prodavnica, pagination.PageNumber, pagination.PageSize);

			return Ok(result);
		}

		[HttpGet]
		[Route("saljimailpromet/{prodavnica}/{datum}/{email}")]
		public Response SaljiMailPrometAsync(int prodavnica, string datum, string email)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = new Response();

			List<Promet> dnevniPromet = dbtool.DnevniPromet(prodavnica, datum);

			try
			{
				string bodi = Globals.DajPrometHtml(dnevniPromet, datum);
				_email.SendAsync(email!, "Dnevni promet", bodi);
				resp.Status = "OK";
				resp.Message = "Izvestaj poslat na email.";
			}
			catch (Exception ex)
			{
				resp.Status = "Error";
				resp.Message = ex.Message;
			}

			return resp;
		}

		[HttpGet]
		[Route("saljiprometknjigovodstvo/{prodavnica}/{datum}/{email}")]
		public async Task<Response> SaljiPrometKnjigovodstvoAsync(int prodavnica, string datum, string email)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = new Response();
			try
			{
				List<PrometZaKnjigovodju> knjigoPromet = dbtool.DnevniPrometZaKnjigovodju(datum);
				ExcelFile ef = new ExcelFile();
				byte[] excelByte = ef.KreirajExcel(knjigoPromet);

				using (var scope = _scopeFactory.CreateScope())
				{
					var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

					List<VrstePlacanja> vp = dbtool.DajVrstePlacanjaZaDatum(datum);

					await emailService.SendPromet(email!, $"Promet za knjigovođu {datum}", excelByte,datum,vp);
					LoggerFile.Log($"--------------  Termin promet za knjigovodju od {datum} mail poslat u " + DateTime.Now.TimeOfDay.ToString());
				}
			}
			catch (Exception ex)
			{
				resp.Status = "Error";
				resp.Message = ex.Message;
			}

			return resp;
		}

		[HttpPost("send")]
		public IActionResult SendMail()
		{
			_email.SendAsync(
				"razvojmohok@gmail.com",
				"API local obaveštenje",
				@"<html>
					<body style='font-family: Arial'>
						<h2 style='color:#2c3e50'>Obaveštenje</h2>
						<p>Endpoint je upravo pozvan.</p>
						<a href='https://tvojsajt.rs'
							style='display:inline-block;
							padding:10px 15px;
							background:#3498db;
							color:white;
							text-decoration:none;
							border-radius:5px;'>
							Otvori aplikaciju
						</a>
					</body>
				</html>", "C:\\Users\\nkaba\\AppData\\Local\\Temp\\Promet_20260711_182407.txt"
			);

			return Ok("Mail poslat");
		}

		[HttpGet]
		[Route("setterminzaslanje/{termin}/{mail}/{emailzaknjigovodju}")]
		public Response CheckForUpdates(string termin,string mail,string emailzaknjigovodju)
		{
			Response resp = new Response();
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			resp = dbtool.SetujTerminZaPromet(termin,mail, emailzaknjigovodju);

			return resp;
		}

		[HttpGet]
		[Route("generisiserijukarticapopust/{koliko}")]
		public Response GenerisiKarticePoeni(int koliko)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Response resp = dbtool.GenerisiSerijuKarticaPoeni(koliko);

			return resp;
		}

		[HttpGet]
		[Route("dajkarticepopust")]
		public List<KarticaPopust> DajKarticePoeni()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<KarticaPopust> resp = dbtool.DajKarticePopust();

			return resp;
		}

		[HttpGet]
		[Route("setujstatuskarticepopust/{kartica}/{status}")]
		public Response SetujStatusKarticuPopust(int kartica,bool status)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			Response resp = dbtool.SetujStatusKarticuPopust(kartica,status);

			return resp;
		}

		// ---------- Akcije artikala: fiksni popust (tabela ArtikliPopust) ----------
		[HttpGet]
		[Route("dajartiklepopust/{prodavnica}")]
		public List<ArtikalPopust> DajArtiklePopust(int prodavnica)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajArtiklePopust(prodavnica);
		}

		[HttpPost]
		[Route("snimiartikalpopust")]
		public Response SnimiArtikalPopust([FromBody] ArtikalPopust model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SnimiArtikalPopust(model);
			if (resp.Status == "OK") ObavestiKaseOPopustima(model.Prodavnica);
			return resp;
		}

		[HttpGet]
		[Route("setujstatusartiklapopust/{prodavnica}/{sifraartikla}/{status}")]
		public Response SetujStatusArtiklaPopust(int prodavnica, int sifraartikla, bool status, [FromQuery] string? korisnik = null)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SetujStatusArtiklaPopust(prodavnica, sifraartikla, status, korisnik);
			if (resp.Status == "OK") ObavestiKaseOPopustima(prodavnica);
			return resp;
		}

		// Websocket poruka kasama: "preuzmite nove popuste". Kasa sama povlaci popuste
		// preko dajnovepopustezakasu, pa poruka ne nosi podatke (kasa koja nije povezana
		// preuzima popuste pri pokretanju / ponovnom povezivanju).
		private void ObavestiKaseOPopustima(int prodavnica)
		{
			MessageWS mw = new MessageWS
			{
				Prodavnica = (short)prodavnica,
				MsgCode = "NoviPopusti",
				Message = "Popusti artikala su izmenjeni."
			};
			_ = _webSocketManager.BroadcastAsync(mw);
		}

		[HttpGet]
		[Route("dajnovepopustezakasu/{prodavnica}/{kasa}")]
		public List<ArtikalPopust> DajNovePopusteZaKasu(int prodavnica, int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajNovePopusteZaKasu(prodavnica, kasa);
		}

		[HttpPost]
		[Route("potvrdapopustazakasu/{prodavnica}/{kasa}")]
		public Response PotvrdaPopustaZaKasu([FromBody] List<ArtikalPopust> model, int prodavnica, int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.PotvrdaPopustaZaKasu(model, prodavnica, kasa);
		}

		// sifraartikla = 0 -> poslednje izmene za sve artikle prodavnice
		[HttpGet]
		[Route("dajistorijuartiklipopust/{prodavnica}/{sifraartikla}")]
		public List<ArtikalPopustIstorija> DajIstorijuArtikliPopust(int prodavnica, int sifraartikla)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajIstorijuArtikliPopust(prodavnica, sifraartikla);
		}

		// ---------- Lojalnost: obracunski periodi i nivoi (tabele LoyaltyPeriodi, LoyaltyNivoi) ----------
		// Svi periodi prodavnice sa vazecim nivoima. Ako za tekucu godinu nema perioda, prave se dva.
		[HttpGet]
		[Route("dajloyaltyperiode/{prodavnica}")]
		public List<LoyaltyPeriod> DajLoyaltyPeriode(int prodavnica)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajLoyaltyPeriode(prodavnica);
		}

		// Novi period (Id = 0) ili izmena postojeceg, zajedno sa nivoima
		[HttpPost]
		[Route("snimiloyaltyperiod")]
		public Response SnimiLoyaltyPeriod([FromBody] LoyaltyPeriod model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SnimiLoyaltyPeriod(model);
			if (resp.Status == "OK" && model != null) ObavestiKaseOLojalnosti(model.Prodavnica);
			return resp;
		}

		// Brisanje - samo buduci period
		[HttpGet]
		[Route("obrisiloyaltyperiod/{prodavnica}/{periodid}")]
		public Response ObrisiLoyaltyPeriod(int prodavnica, int periodid)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.ObrisiLoyaltyPeriod(prodavnica, periodid);
			if (resp.Status == "OK") ObavestiKaseOLojalnosti(prodavnica);
			return resp;
		}

		// Nivoi koji vaze danas (nivoi tekuceg perioda); prazna lista = danas nije ni u jednom periodu
		[HttpGet]
		[Route("dajloyaltynivoe/{prodavnica}")]
		public List<LoyaltyNivo> DajLoyaltyNivoe(int prodavnica)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajLoyaltyNivoe(prodavnica);
		}

		// Sve verzije nivoa za period, najnovija prva
		[HttpGet]
		[Route("dajistorijuloyaltynivoa/{prodavnica}/{periodid}")]
		public List<LoyaltyNivo> DajIstorijuLoyaltyNivoa(int prodavnica, int periodid)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajIstorijuLoyaltyNivoa(prodavnica, periodid);
		}

		// ---------- Lojalnost: kupci (tabele LoyaltyKupci, LoyaltyKupciIstorija) ----------
		// Kupci prodavnice; ?trazi= deo koda, imena, prezimena, telefona ili e-maila (prazno = svi)
		[HttpGet]
		[Route("dajloyaltykupce/{prodavnica}")]
		public List<LoyaltyKupac> DajLoyaltyKupce(int prodavnica, [FromQuery] string? trazi = null)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajLoyaltyKupceSaStanjem(prodavnica, trazi);
		}

		// Kupac po loyalty kodu (QR), sa tokenima, nivoom i popustom - za kasu. 404 ako ne postoji.
		[HttpGet]
		[Route("dajkupcapokodu/{prodavnica}/{kod}")]
		public ActionResult<LoyaltyKupac> DajKupcaPoKodu(int prodavnica, string kod)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			LoyaltyKupac? kupac = dbtool.DajLoyaltyKupcaPoKodu(prodavnica, kod);
			if (kupac == null) return NotFound();
			return kupac;
		}

		// Kasa: kupac skeniran na racunu, promenjen iznos racuna, refundacija (ili uklonjen sa racuna, Brisanje = true)
		[HttpPost]
		[Route("snimiloyaltyracun")]
		public Response SnimiLoyaltyRacun([FromBody] LoyaltyRacun model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SnimiLoyaltyRacun(model);
			if (resp.Status == "OK") ObavestiKaseOLojalnosti(model.Prodavnica);
			return resp;
		}

		// Kasa: loyalty podaci (periodi, nivoi, kupci, racuni tekuceg perioda) koje jos nije preuzela
		[HttpGet]
		[Route("dajloyaltypodatkezakasu/{prodavnica}/{kasa}")]
		public LoyaltyPodaciZaKasu DajLoyaltyPodatkeZaKasu(int prodavnica, int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajLoyaltyPodatkeZaKasu(prodavnica, kasa);
		}

		// Kasa: potvrda da je preuzete loyalty podatke upisala u svoju bazu
		[HttpPost]
		[Route("potvrdaloyaltypodatakazakasu/{prodavnica}/{kasa}")]
		public Response PotvrdaLoyaltyPodatakaZaKasu([FromBody] LoyaltyPodaciZaKasu model, int prodavnica, int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.PotvrdaLoyaltyPodatakaZaKasu(model, prodavnica, kasa);
		}

		// ---------- Lojalnost: Promo - reklame, uputstva, saglasnost (sadrzaj za aplikaciju na telefonu) ----------
		[HttpGet]
		[Route("dajloyaltypromo/{prodavnica}")]
		public List<LoyaltyPromo> DajLoyaltyPromo(int prodavnica)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajLoyaltyPromo(prodavnica);
		}

		// Nova reklama (Id = 0) ili izmena; Slika = JPEG (base64 u JSON-u), pri izmeni null = ista slika
		[HttpPost]
		[Route("snimiloyaltypromo")]
		[RequestSizeLimit(10 * 1024 * 1024)]
		public Response SnimiLoyaltyPromo([FromBody] LoyaltyPromo model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.SnimiLoyaltyPromo(model);
		}

		[HttpGet]
		[Route("obrisiloyaltypromo/{prodavnica}/{id}")]
		public Response ObrisiLoyaltyPromo(int prodavnica, int id)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.ObrisiLoyaltyPromo(prodavnica, id);
		}

		// smer: -1 = gore, 1 = dole
		[HttpGet]
		[Route("pomeriloyaltypromo/{prodavnica}/{id}/{smer}")]
		public Response PomeriLoyaltyPromo(int prodavnica, int id, int smer)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.PomeriLoyaltyPromo(prodavnica, id, smer);
		}

		[HttpGet]
		[Route("dajloyaltyuputstva/{prodavnica}")]
		public List<LoyaltyUputstvo> DajLoyaltyUputstva(int prodavnica)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajLoyaltyUputstva(prodavnica);
		}

		[HttpPost]
		[Route("snimiloyaltyuputstvo")]
		public Response SnimiLoyaltyUputstvo([FromBody] LoyaltyUputstvo model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.SnimiLoyaltyUputstvo(model);
		}

		[HttpGet]
		[Route("obrisiloyaltyuputstvo/{prodavnica}/{id}")]
		public Response ObrisiLoyaltyUputstvo(int prodavnica, int id)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.ObrisiLoyaltyUputstvo(prodavnica, id);
		}

		[HttpGet]
		[Route("pomeriloyaltyuputstvo/{prodavnica}/{id}/{smer}")]
		public Response PomeriLoyaltyUputstvo(int prodavnica, int id, int smer)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.PomeriLoyaltyUputstvo(prodavnica, id, smer);
		}

		// Sve verzije saglasnosti (najnovija prva) sa brojem kupaca i statusom VAZECA / BUDUCA / RANIJA
		[HttpGet]
		[Route("dajloyaltysaglasnosti/{prodavnica}")]
		public List<LoyaltySaglasnost> DajLoyaltySaglasnosti(int prodavnica)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajLoyaltySaglasnosti(prodavnica);
		}

		// Verzija koja vazi sada (za unos novog kupca); 404 ako nijedna ne vazi
		[HttpGet]
		[Route("dajvazeculoyaltysaglasnost/{prodavnica}")]
		public ActionResult<LoyaltySaglasnost> DajVazecuLoyaltySaglasnost(int prodavnica)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			LoyaltySaglasnost? s = dbtool.DajVazecuLoyaltySaglasnost(prodavnica);
			if (s == null) return NotFound();
			return s;
		}

		[HttpPost]
		[Route("snimiloyaltysaglasnost")]
		public Response SnimiLoyaltySaglasnost([FromBody] LoyaltySaglasnost model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.SnimiLoyaltySaglasnost(model);
		}

		[HttpGet]
		[Route("obrisiloyaltysaglasnost/{prodavnica}/{id}")]
		public Response ObrisiLoyaltySaglasnost(int prodavnica, int id)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.ObrisiLoyaltySaglasnost(prodavnica, id);
		}

		// Websocket poruka kasama: "preuzmite nove loyalty podatke" (kao NoviPopusti - poruka ne nosi podatke)
		private void ObavestiKaseOLojalnosti(int prodavnica)
		{
			MessageWS mw = new MessageWS
			{
				Prodavnica = (short)prodavnica,
				MsgCode = "NoviLoyalty",
				Message = "Loyalty podaci su izmenjeni."
			};
			_ = _webSocketManager.BroadcastAsync(mw);
		}

		// Racuni kupca (prodaje i refundacije) sa tokenima, najnoviji prvi
		[HttpGet]
		[Route("dajkupovineloyaltykupca/{prodavnica}/{kupacid}")]
		public List<LoyaltyKupovina> DajKupovineLoyaltyKupca(int prodavnica, int kupacid)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajKupovineLoyaltyKupca(prodavnica, kupacid);
		}

		// Novi kupac (Id = 0) ili izmena podataka; vraca i ID i loyalty kod kupca
		[HttpPost]
		[Route("snimiloyaltykupca")]
		public LoyaltyKupacResponse SnimiLoyaltyKupca([FromBody] LoyaltyKupac model)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			LoyaltyKupacResponse resp = dbtool.SnimiLoyaltyKupca(model);
			if (resp.Status == "OK" && model != null) ObavestiKaseOLojalnosti(model.Prodavnica);
			return resp;
		}

		[HttpGet]
		[Route("setujstatusloyaltykupca/{prodavnica}/{kupacid}/{status}")]
		public Response SetujStatusLoyaltyKupca(int prodavnica, int kupacid, bool status, [FromQuery] string? korisnik = null)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.SetujStatusLoyaltyKupca(prodavnica, kupacid, status, korisnik);
			if (resp.Status == "OK") ObavestiKaseOLojalnosti(prodavnica);
			return resp;
		}

		[HttpGet]
		[Route("dajistorijuloyaltykupca/{prodavnica}/{kupacid}")]
		public List<LoyaltyKupacIstorija> DajIstorijuLoyaltyKupca(int prodavnica, int kupacid)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return dbtool.DajIstorijuLoyaltyKupca(prodavnica, kupacid);
		}
		//******************************************* loyalty  *****************************************************

		[HttpGet]
		[Route("dajexcelzaknjigovodju/{datum}")]
		public IActionResult Export(string datum)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			List<PrometZaKnjigovodju> lista = dbtool.DnevniPrometZaKnjigovodju(datum);

			List<PrometZaKnjigovodju> knjigoPromet = dbtool.DnevniPrometZaKnjigovodju(datum);
			ExcelFile ef = new ExcelFile();
			byte[] fajl = ef.KreirajExcel(knjigoPromet);

			// Replace the following line in the Export method:
			// return File(fajl);

			return File(fajl, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Promet_{datum}.xlsx");
		}

		[HttpPost]
		[Route("execsql")]
		public Task<string> ExecSQL([FromBody] ExecSqlRequest request)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			return (dbtool.IzvrsiAiUpitAsync(request.Sql!));
		}

		[HttpGet]
		[Route("dajprometzadbf/{prodavnica}/{datumod}/{datumdo}")]
		public IActionResult CheckForUpdates(int prodavnica, string datumod,string datumdo)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			var response = dbtool.DajPrometZaDBF(prodavnica, datumod, datumdo);
			return Ok(response);
		}

		[HttpGet]
		[Route("dajkasire")]
		public List<Kasir> DajKasire()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Kasir> resp = dbtool.DajKasire();

			return resp;
		}

		[HttpGet]
		[Route("snimikasira/{prodavnica}/{ime}/{lozinka}")]
		public Response SnimiKasira(int prodavnica, string ime, string lozinka)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			ime = (ime ?? "").Trim();
			lozinka = (lozinka ?? "").Trim();
			Response resp = dbtool.SnimiKasira(prodavnica, ime, lozinka);
			if (resp.Status != "OK") return resp;

			string sifra = resp.Message!;

			// kase odmah preuzimaju novog kasira (ranije tek pri ponovnom pokretanju kase)
			ObavestiKaseOKasirima(prodavnica);

			// bekap na server; ako ne uspe, kasir ostaje sa Bekap = 0 i salje se ponovo u DailyTaskService
			Response bekap = BekapKasira(dbtool, prodavnica, sifra, ime, lozinka);

			return new Response
			{
				Status = "OK",
				Message = bekap.Status == "OK" ? "Kasir uspesno snimljen" : "Kasir snimljen. Bekap na server nije uspeo, biće ponovljen automatski."
			};
		}

		[HttpGet]
		[Route("izmenilozinkukasira/{prodavnica}/{sifra}/{lozinka}")]
		public Response IzmeniLozinkuKasira(int prodavnica, int sifra, string lozinka)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			lozinka = (lozinka ?? "").Trim();
			Response resp = dbtool.IzmeniLozinkuKasira(prodavnica, sifra, lozinka);
			if (resp.Status != "OK") return resp;

			string ime = resp.Message!;

			// kase odmah preuzimaju novu lozinku
			ObavestiKaseOKasirima(prodavnica);

			// server u Cacku azurira kasira po sifri; ako ne uspe, ponavlja se u DailyTaskService
			BekapKasira(dbtool, prodavnica, sifra.ToString(), ime, lozinka);

			return new Response { Status = "OK", Message = "Lozinka kasira je izmenjena." };
		}

		// Kasir na server (Cacak). Ime i lozinka se kodiraju za URL (razmak, /, ?, # i sl. ne kvare adresu).
		private static Response BekapKasira(DBTool dbtool, int prodavnica, string sifra, string ime, string lozinka)
		{
			APIFun _apiFun = new APIFun();
			Response resp = _apiFun.GetAPI(Globals.KonekcijaAPI + "/snimikasira/" + Globals.setZaProdavnicu.NazivBaze + "/"
				+ prodavnica + "/" + sifra + "/" + Uri.EscapeDataString(ime) + "/" + Uri.EscapeDataString(lozinka)).Result;

			if (resp != null && resp.Status == "OK")
				return dbtool.SetujBekapKasir(prodavnica, ime, lozinka);

			LoggerFile.Log("Bekap kasira " + sifra + " nije uspeo: " + resp?.Message);
			return resp ?? new Response { Status = "Error", Message = "Nema odgovora servera" };
		}

		// Websocket poruka kasama: "preuzmite nove kasire". Kasa sama povlaci kasire preko dajnovekasirezakasu
		// (kasa koja nije povezana preuzima ih pri pokretanju / ponovnom povezivanju).
		private void ObavestiKaseOKasirima(int prodavnica)
		{
			MessageWS mw = new MessageWS
			{
				Prodavnica = (short)prodavnica,
				MsgCode = "NoviKasiri",
				Message = "Unet novi kasir."
			};
			_ = _webSocketManager.BroadcastAsync(mw);
		}

		// za DailyTaskService: kasiri koji jos nisu na serveru
		public static void BekapZaostalihKasira(DBTool dbtool, int prodavnica)
		{
			foreach (Kasir k in dbtool.DajBekapKasire(prodavnica))
				BekapKasira(dbtool, k.Prodavnica, k.Sifra.ToString(), k.Ime ?? "", k.Lozinka ?? "");
		}

		[HttpGet]
		[Route("dajnovekasirezakasu/{prodavnica}/{kasa}")]
		public List<Kasir> DajNoveKasire(int prodavnica, int kasa)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			List<Kasir> resp = dbtool.DajNoveKasireZaKasu(prodavnica, kasa);

			return resp;
		}

		[HttpGet]
		[Route("potvrdakasirazakasu/{prodavnica}/{kasa}/{kasir}")]
		public Response PotvrdaNovihKasira(int prodavnica, int kasa, int kasir)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());
			Response resp = dbtool.PotvrdaKasiraZaKasu(prodavnica, kasa,kasir);
			return resp;
		}
	}
	public class UpdateVersionInfo
	{
		public string? Version { get; set; }
		public string? DownloadUrl { get; set; }
		public string? ReleaseNotes { get; set; }
		public DateTime PublishedDate { get; set; }
		public long FileSize { get; set; }
		public string? Checksum { get; set; }
		public bool IsMandatory { get; set; }
		public string? MinSupportedVersion { get; set; }
	}

	public class UpdateCheckResponse
	{
		public bool UpdateAvailable { get; set; }
		public string? CurrentVersion { get; set; }
		public string? LatestVersion { get; set; }
		public bool IsMandatory { get; set; }
		public string? ReleaseNotes { get; set; }
		public string? DownloadUrl { get; set; }
		public DateTime PublishedDate { get; set; }
		public long FileSize { get; set; }
		public string? Checksum { get; set; }
	}

	public class EmailRequest
	{
		public string ToEmail { get; set; } = string.Empty;
		//public string Subject { get; set; } = string.Empty;
		public string Body { get; set; } = string.Empty;

		// Supports single or multiple file uploads
		public List<IFormFile>? Attachments { get; set; }
	}
}
