using Fox_API_MP.Models;
using Fox_API_MP.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Reflection;

namespace Fox_API_MP.Controllers
{
	[Route("[controller]/api")]
	[ApiController]
	public class MaloprodajaController : ControllerBase
	{
		private readonly IWebHostEnvironment? _env;
		private readonly ILogger<MaloprodajaController>? _logger;
		private const string UpdateFolder = "C:\\inetpub\\ftproot";

		private readonly SocketManagerN2 _webSocketManager;

		public MaloprodajaController(SocketManagerN2 webSocketManager,IWebHostEnvironment env, ILogger<MaloprodajaController> logger)
		{
			_env = env;
			_logger = logger;
			_webSocketManager = webSocketManager;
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
		public Response SnimiFiskalniRacun([FromBody] FiskalniRacun model,string nazivbaze)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.SnimiFiskalniRacun(model);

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
		public Response SnimiFRZaglavlje([FromBody] FiskalniRacun model,string nazivbaze)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.SnimiFRZaglavlje(model);

			return resp;
		}

		[HttpPost]
		[Route("snimifrstavku/{nazivbaze}")]
		public Response SnimiFRStavku([FromBody] FiskalniRacunStavka model, string nazivbaze)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.SnimiFRStavku(model);

			return resp;
		}

		[HttpGet]
		[Route("snimivrstuplacanja/{nazivbaze}/{sifraprodavnice}/{kasa}/{broj}/{vrstaplacanja}/{iznos}")]
		public Response SnimiVrstuPlacanja(string nazivbaze,int sifraprodavnice, int kasa, int broj, int vrstaplacanja, float iznos)
		{
			DBTool dbtool = new DBTool(Globals.DajKonekcijuZaBazuProdavnice(nazivbaze));
			Response resp = dbtool.SnimiVrstuPlacanja(sifraprodavnice, kasa, broj, vrstaplacanja, iznos);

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
