using Microsoft.Web.Administration;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using FluentFTP;
using Fox_API_MP_Local.Models;
using Fox_API_MP_Local.Responses;

namespace Fox_API_MP_Local.AutoUpdate
{
	public class UpdateWorker
	{
		private readonly IConfiguration _cfg;

		public UpdateWorker(IConfiguration cfg)
		{
			_cfg = cfg;
		}

		public async Task<Response> IsUpdateAvailableAsync()
		{
			Response resp = new Response();

			resp.Status = "NO";
			resp.Message = "No update available.";

			Manifest manifest = await DownloadManifestAsync();
			if (Version.Parse(manifest.latestVersion!) <= Version.Parse(Globals.TekucaVerzijaAplikacije) && !manifest.forceUpdate)
			{
				Console.WriteLine("API is up to date.");
			}
			else
			{
				resp.Status = "OK";
				resp.Message = $"Update available to version {manifest.latestVersion}.";
			}
				
			return resp;
		}

		public async void CheckAndUpdate()
		{
			var apiPath = _cfg["Api:InstallPath"];
			var versionFile = Path.Combine(apiPath!, _cfg["Api:VersionFile"]!);


			Manifest manifest = await DownloadManifestAsync();

			if (Version.Parse(manifest.latestVersion!) <= Version.Parse(Globals.TekucaVerzijaAplikacije) && !manifest.forceUpdate)
			{
				Console.WriteLine("API is up to date.");
				return;
			}


			StopApiWebsite(_cfg["Api:IisSiteName"]!);

			//BackupApi();

			DownloadPackage();

			DeployPackage();

			StartApiWebsite(_cfg["Api:IisSiteName"]!);
		}

		private async Task<Manifest> DownloadManifestAsync()
		{
			string local = "manifest.json";
			await DownloadFtp(_cfg["Ftp:ManifestPath"]!, local);

			return JsonSerializer.Deserialize<Manifest>(
				File.ReadAllText(local)
			)!;
		}

		private async void DownloadPackage()
		{
			await DownloadFtp(_cfg["Ftp:PackagePath"]!, "api_latest.zip");
		}

		private async Task DownloadFtp(string remote, string local)
		{
			using var client = new FtpClient()
			{
				Host = _cfg["Ftp:Host"]!,
				Port = int.Parse(_cfg["Ftp:Port"]!),
				Credentials = new NetworkCredential(
					_cfg["Ftp:User"],
					_cfg["Ftp:Password"]
				)
			};

			await Task.Run(() => client.Connect());

			await Task.Run(() =>
				client.DownloadFile(
					localPath: local,
					remotePath: remote,
					existsMode: FtpLocalExists.Overwrite,
					verifyOptions: FtpVerify.Retry
				)
			);
		}

		private void BackupApi()
		{
			var apiPath = _cfg["Api:InstallPath"];
			var backupRoot = _cfg["Update:BackupPath"];
			var ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");

			ZipFile.CreateFromDirectory("D:\\Poslovi\\Mohok\\Softver\\Fox shop chain\\Fox_API_MP_Local\\Fox_API_MP_Local\\bin\\Debug\\net8.0", "api_latest.zip");

			//Directory.CreateDirectory(backupRoot);
			//Directory.Move(apiPath, Path.Combine(backupRoot, ts));
		}

		private void DeployPackage()
		{
			ExtractToDirectoryWithOverwrite("api_latest.zip",
				_cfg["Api:InstallPath"]!);
		}

		public static void StopApiWebsite(string siteName)
		{
			using (ServerManager serverManager = new ServerManager())
			{
				Site site = serverManager.Sites[siteName];
				if (site != null)
				{
					if (site.State == ObjectState.Started)
					{
						site.Stop(); // Stops the specific website
						Console.WriteLine($"Website '{siteName}' stopped.");
					}
					else
					{
						Console.WriteLine($"Website '{siteName}' is already stopped or in an unknown state.");
					}
				}
				else
				{
					Console.WriteLine($"Website '{siteName}' not found.");
				}
			}
		}

		public static void StartApiWebsite(string siteName)
		{
			using (ServerManager serverManager = new ServerManager())
			{
				Site site = serverManager.Sites[siteName];
				if (site != null)
				{
					if (site.State == ObjectState.Stopped)
					{
						site.Start(); // Stops the specific website
						Console.WriteLine($"Website '{siteName}' started.");
					}
					else
					{
						Console.WriteLine($"Website '{siteName}' is already started or in an unknown state.");
					}
				}
				else
				{
					Console.WriteLine($"Website '{siteName}' not found.");
				}
			}
		}

		public static void ExtractToDirectoryWithOverwrite(string sourceArchiveFileName, string destinationDirectoryName, Encoding entryNameEncoding = null!)
		{
			using (ZipArchive archive = ZipFile.Open(sourceArchiveFileName, ZipArchiveMode.Read, entryNameEncoding))
			{
				foreach (ZipArchiveEntry entry in archive.Entries)
				{
					string destinationPath = Path.Combine(destinationDirectoryName, entry.FullName);
					string destinationDirectory = Path.GetDirectoryName(destinationPath)!;

					if (!Directory.Exists(destinationDirectory))
					{
						Directory.CreateDirectory(destinationDirectory);
					}

					if (!string.IsNullOrEmpty(Path.GetFileName(destinationPath))) // Skip directories
					{
						entry.ExtractToFile(destinationPath, overwrite: true);
					}
				}
			}
		}
	}
}
