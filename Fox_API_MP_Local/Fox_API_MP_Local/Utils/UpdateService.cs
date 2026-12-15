namespace Fox_API_MP_Local.Utils
{
	using Newtonsoft.Json;
	using System;
	using System.Diagnostics;
	using System.IO;
	using System.Threading.Tasks;

	public partial class UpdateService
	{
		private readonly string _apiBaseUrl;
		private readonly string _appName;
		private readonly HttpClient _httpClient;

		public UpdateService(string apiBaseUrl, string appName)
		{
			_apiBaseUrl = apiBaseUrl;
			_appName = appName;
			_httpClient = new HttpClient();
			_httpClient.DefaultRequestHeaders.Add("User-Agent", $"{_appName} Update Checker");
		}

		public async Task<UpdateInfo> CheckForUpdatesAsync(Version currentVersion)
		{
			try
			{
				string apiUrl = $"{_apiBaseUrl}/check?currentVersion={currentVersion}&appName={_appName}";
				_httpClient.Timeout = TimeSpan.FromSeconds(2d);
				using (var response = await _httpClient.GetAsync(apiUrl))
				{
					response.EnsureSuccessStatusCode();
					var content = await response.Content.ReadAsStringAsync();
					return JsonConvert.DeserializeObject<UpdateInfo>(content)!;
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Update check failed: {ex.Message}");
				return new UpdateInfo() { UpdateAvailable = false };
			}
		}

		public async Task<bool> DownloadAndApplyUpdateAsync(UpdateInfo updateInfo)
		{
			try
			{
				string tempDir = Path.Combine(Path.GetTempPath(), $"{_appName}_Update");
				Directory.CreateDirectory(tempDir);
				string tempFile = Path.Combine(tempDir, $"{_appName}.exe");

				using (var response = await _httpClient.GetAsync(_apiBaseUrl + updateInfo.DownloadUrl, HttpCompletionOption.ResponseHeadersRead))
				{
					using (var stream = await response.Content.ReadAsStreamAsync())
					{
						using (var fileStream = new FileStream(tempFile, FileMode.Create))
						{
							long totalBytes = response.Content.Headers.ContentLength ?? -1L;
							long bytesRead = 0L;
							byte[] buffer = new byte[8192];
							bool isMoreToRead = true;

							do
							{
								var read = await stream.ReadAsync(buffer, 0, buffer.Length);
								if (read == 0)
								{
									isMoreToRead = false;
								}
								else
								{
									await fileStream.WriteAsync(buffer, 0, read);
									bytesRead += read;
								}
							}
							while (isMoreToRead);
						}
					}
				}

				ApplicationUpdater.ApplyUpdate(tempFile);

				return true;
			}
			catch
			{
				// Clean up if something went wrong
				Directory.Delete(Path.Combine(Path.GetTempPath(), $"{_appName}_Update"), true);
				throw;
			}
		}
	}

	public partial class UpdateInfo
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

public partial class ApplicationUpdater
	{
		public static void ApplyUpdate(string newVersionPath)
		{
			try
			{
				string currentExePath = Process.GetCurrentProcess().MainModule!.FileName;
				string currentDir = Path.GetDirectoryName(currentExePath)!;
				string currentExeName = Path.GetFileName(currentExePath);
				string backupExePath = Path.Combine(currentDir, $"{currentExeName}.bak");

				// Step 1: Rename current executable to .bak
				if (File.Exists(backupExePath))
					File.Delete(backupExePath);

				File.Move(currentExePath, backupExePath);

				// Step 2: Copy new version
				File.Copy(newVersionPath, currentExePath, true);

				// Step 3: Prepare restart command
				var startInfo = new ProcessStartInfo()
				{
					FileName = currentExePath,
					UseShellExecute = true,
					Arguments = "--updated" // Optional flag to handle post-update
				};

				// Step 4: Start new version and exit current
				Process.Start(startInfo);
				Environment.Exit(0);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Update failed: {ex.Message}");
				// Here you could attempt to restore from backup
			}
		}
	}
}
