using Fox_API_MP.Models;
using Fox_API_MP.SignalR;
using Fox_API_MP.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Newtonsoft.Json;
using System.Data;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Fox_API_MP.Controllers
{
	[Route("[controller]/api")]
	[ApiController]
	public class MaloprodajaController : ControllerBase
	{
		private readonly IWebHostEnvironment? _env;
		private readonly ILogger<MaloprodajaController>? _logger;
		private const string UpdateFolder = "C:\\inetpub\\ftproot";
		private readonly IHubContext<FoxMPHub> _hub;

		private readonly string _basePath = @"C:\SQLScripts";

		private readonly SocketManagerN2 _webSocketManager;

		public MaloprodajaController(SocketManagerN2 webSocketManager,IWebHostEnvironment env, ILogger<MaloprodajaController> logger,IHubContext<FoxMPHub> hub)
		{
			_env = env;
			_logger = logger;
			_webSocketManager = webSocketManager;
			_hub = hub;
		}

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
				var versionFile = Path.Combine(UpdateFolder, appName, "latest.json");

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
				var updateFolder = Path.Combine(UpdateFolder, appName);
				var packageFile = Directory.GetFiles(updateFolder, $"{appName}.*").FirstOrDefault(f => f.EndsWith(".zip") || f.EndsWith(".exe") || f.EndsWith(".msi"));

				if (packageFile == null)
				{
					_logger!.LogWarning("Package not found for app: {AppName} version: {Version}", appName, version);
					return NotFound("Requested update package not found.");
				}

				// Get file info
				var fileInfo = new FileInfo(packageFile);
				var fileStream = System.IO.File.OpenRead(packageFile);

				// Return the file
				return File(fileStream, "application/octet-stream", $"{appName}{Path.GetExtension(packageFile)}");
			}
			catch (Exception ex)
			{
				_logger!.LogError(ex, "Error downloading update package");
				return StatusCode(500, "An error occurred while downloading the update.");
			}
		}

		[HttpGet("downloadfile/{filename}")]
		public IActionResult DownloadFile(string filename)
		{
			try
			{
				// Validate input
				if (string.IsNullOrWhiteSpace(filename))
				{
					return BadRequest("File name are required.");
				}

				// Find the update package
				var packageFile = Path.Combine(UpdateFolder,Path.GetFileNameWithoutExtension(filename), filename);
				//var packageFile = Directory.GetFiles(updateFolder).FirstOrDefault();

				if (packageFile == null)
				{
					_logger!.LogWarning("Package not found : {FileName}", filename);
					return NotFound("Requested package not found.");
				}

				// Get file info
				var fileInfo = new FileInfo(packageFile);
				var fileStream = System.IO.File.OpenRead(packageFile);

				// Return the file
				return File(fileStream, "application/octet-stream", $"{filename}");
			}
			catch (Exception ex)
			{
				_logger!.LogError(ex, "Error downloading  package");
				return StatusCode(500, "An error occurred while downloading the file.");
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
		[Route("sifarnikprodavnica")]
		public List<SetovanjaZaProdavnicu> DajSifarnikProdavnica()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<SetovanjaZaProdavnicu> response = dbtool.DajSifarnikProdavnica();

			return response;
		}

		[HttpGet]
		[Route("sifarnikvlasnika")]
		public List<Vlasnik> DajSifarnikVlasnika()
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			List<Vlasnik> response = dbtool.DajSifarnikVlasnika();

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
		[Route("dajsetovanjazaprodavnicu/{prodavnica}")]
		public SetovanjaZaProdavnicu GetSets(int prodavnica)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaGlavnuBazu());

			SetovanjaZaProdavnicu resp = dbtool.DajSetovanjaZaProdavnicu(prodavnica);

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

				await _webSocketManager.HandleSocketAsync(socket, userId);

				return new EmptyResult();
			}
			else
			{
				return BadRequest("Not a WebSocket request.");
			}
		}

		[HttpGet("websocket/dajslobodantcpid")]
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

		[HttpPost]
		[Route("snimifiskalniracun/{nazivbaze}")]
		public async Task<Response> SnimiFiskalniRacunAsync([FromBody] FiskalniRacun model,string nazivbaze)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.SnimiFiskalniRacun(model);

			if (resp.Status == "OK")
			{
				// Notify clients about the new item
				var message = new MessageWS
				{
					MsgCode = "Stavka",
					Message = JsonConvert.SerializeObject(model)
				};
				await _hub.Clients.Group(nazivbaze).SendAsync("ReceiveMessage", message);
			}

			return resp;
		}

		[HttpGet]
		[Route("fiskalizacijaracuna/{nazivbaze}/{sifraprodavnice}/{kasa}/{broj}")]
		public Response FiskalizacijaRacuna(string nazivbaze,int sifraprodavnice, int kasa, int broj)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.FiskalizacijaRacuna(sifraprodavnice, kasa, broj);

			return resp;
		}

		[HttpPost]
		[Route("snimifrzaglavlje/{nazivbaze}")]
		public async Task<Response> SnimiFRZaglavljeAsync([FromBody] FiskalniRacun model,string nazivbaze)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.SnimiFRZaglavlje(model);

			if (resp.Status == "OK")
			{
				// Notify clients about the new item
				var message = new MessageWS
				{
					MsgCode = "Stavka",
					Message = JsonConvert.SerializeObject(model)
				};
				await _hub.Clients.Group(nazivbaze).SendAsync("ReceiveMessage", message);
			}

			return resp;
		}

		[HttpPost]
		[Route("snimifrstavku/{nazivbaze}")]
		public async Task<Response> SnimiFRStavkuAsync([FromBody] FiskalniRacunStavka model, string nazivbaze)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.SnimiFRStavku(model);

			if(resp.Status == "OK")
			{
				// Notify clients about the new item
				var message = new MessageWS
				{
					MsgCode = "Stavka",
					Message = JsonConvert.SerializeObject(model)
				};
				await _hub.Clients.Group(nazivbaze).SendAsync("ReceiveMessage", message);
			}

			return resp;
		}

		[HttpPost]
		[Route("snimipfrbroj/{nazivbaze}")]
		public async Task<Response> SnimiPFRBrojAsync([FromBody] Suf model, string nazivbaze)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = await dbtool.SnimiPFRFiskalnogAsync(model);

			return resp;
		}

		[HttpGet]
		[Route("snimivrstuplacanja/{nazivbaze}/{sifraprodavnice}/{kasa}/{broj}/{vrstaplacanja}/{iznos}/{datum}")]
		public Response SnimiVrstuPlacanja(string nazivbaze,int sifraprodavnice, int kasa, int broj, int vrstaplacanja, float iznos,string datum)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.SnimiVrstuPlacanja(sifraprodavnice, kasa, broj, vrstaplacanja, iznos,datum);

			return resp;
		}

		[HttpPost]
		[Route("snimivrstuplacanja/{nazivbaze}")]
		public async Task<Response> SnimiVrstuPlacanjaAsync([FromBody] FRVrstaPlacanja model, string nazivbaze)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = await dbtool.SnimiFRVrstuPlacanjaAsync(model);

			return resp;
		}

		[HttpPost]
		[Route("snimiartikal/{nazivbaze}")]
		public Response SnimiArtikal([FromBody] Artikal model,string nazivbaze)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.SnimiArtikal(model);

			return resp;
		}

		[HttpPost]
		[Route("sniminalepnicu/{nazivbaze}")]
		public Response SnimiNalepnicu([FromBody] Nalepnica model,string nazivbaze)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.SnimiNalepnicu(model);

			return resp;
		}

		[HttpGet("led/{nazivBaze}")]
		public async Task<IActionResult> OkiniLed(string nazivBaze)
		{
			//await _hub.Clients.Group(nazivBaze).SendAsync("LedSignal");

			var message = new MessageWS
			{
				MsgCode = "Stavka",
				Message = "Test"
			};
			await _hub.Clients.Group(nazivBaze).SendAsync("ReceiveMessage", message);

			return Ok("Signal poslat");
		}

		[HttpGet]
		[Route("tablescript/{scriptname}")]
		public IActionResult GetTableScript(string scriptname)
		{
			try
			{
				if (!Regex.IsMatch(scriptname, @"^[a-zA-Z0-9_\-]+$"))
					return BadRequest("Invalid name");

				string fileName = scriptname + ".sql";
				string fullPath = Path.Combine(_basePath, fileName);

				if (!System.IO.File.Exists(fullPath))
					return NotFound();

				string script = System.IO.File.ReadAllText(fullPath);

				return Ok(new
				{
					Name = scriptname,
					Script = script
				});
			}
			catch (Exception ex)
			{
				return StatusCode(500, ex.Message);
			}
		}

		[HttpGet]
		[Route("dajexcelzaknjigovodju/{datum}/{naziv_prodavnice}")]
		public IActionResult Export(string datum,string naziv_prodavnice)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice("S_" + naziv_prodavnice));

			List<PrometZaKnjigovodju> knjigoPromet = dbtool.DnevniPrometZaKnjigovodju(datum);

			ExcelFile ef = new ExcelFile();
			byte[] fajl = ef.KreirajExcel(knjigoPromet);

			return File(fajl, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Promet_{datum}.xlsx");
		}

		[HttpGet("export-dbf/{naziv_prodavnice}")]
		public async Task<IActionResult> ExportDbf(string naziv_prodavnice)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice("S_" + naziv_prodavnice));
			string fileName = Path.Combine(Path.GetTempPath(), $"Lager_{DateTime.Now:yyyyMMddHHmmss}.txt");

			await dbtool.ExportLagerToTxt(fileName);

			byte[] bytes = await System.IO.File.ReadAllBytesAsync(fileName);

			return File(bytes, "text/plain", Path.GetFileName(fileName));
		}

		[HttpPost]
		[Route("execsql")]
		public Task<string> ExportLager([FromBody] ExecSqlRequest request)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(request.NazivBaze!));
			return(dbtool.IzvrsiAiUpitAsync(request.Sql!));
		}

		[HttpGet]
		[Route("snimikasira/{nazivbaze}/{prodavnica}/{sifra}/{ime}/{lozinka}")]
		public Response SnimiKasira(string nazivbaze, int prodavnica, int sifra, string ime, string lozinka)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));

			Response resp = dbtool.SnimiKasira(prodavnica, sifra, ime, lozinka);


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
}
