using Fox_API_MP_Local.Responses;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;

namespace Fox_API_MP_Local.Utils
{
	public class APIFun
	{
		static readonly HttpClient client = new HttpClient();

		public async Task<Response> PostAPI(string apiUrl, string sContent)
		{
			Response resp = new Response();
			StringContent sc = new StringContent(sContent, Encoding.UTF8, "application/json");
			var sat = System.Diagnostics.Stopwatch.StartNew();

			try
			{
				using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3)); // Timeout
				HttpResponseMessage response = await client.PostAsync(apiUrl, sc, cts.Token);
				response.EnsureSuccessStatusCode();
				string responseBody = await response.Content.ReadAsStringAsync();

				JsonConvert.PopulateObject(responseBody, resp);
				return resp;
			}
			catch (TaskCanceledException e)
			{
				// Timeout or server did not respond
				resp.Status = "Timeout";
				resp.Message = "Server did not respond (timeout): " + e.Message;
			}
			catch (HttpRequestException e)
			{
				// Network error, DNS failure, refused connection, etc.
				resp.Status = "Error";
				if (e.InnerException is SocketException se)
				{
					resp.Message = $"Network error: {se.Message}";
				}
				else
				{
					resp.Message = $"HTTP request failed: {e.Message}";
				}
			}
			catch (Exception e)
			{
				resp.Status = "Error";
				resp.Message = $"Unexpected error: {e.Message}";
			}

			// ovde se stize samo posle greske; zahtev sa kase za to vreme ceka i drzi nit servisa
			LogGreske("POST", apiUrl, sat, resp.Message);

			return resp;
		}

		private static void LogGreske(string metod, string apiUrl, System.Diagnostics.Stopwatch sat, string? poruka)
		{
			string url = Dijagnostika.SkratiUrl(apiUrl);
			Dijagnostika.UpisiProredjeno("centrala|" + metod + url, "CENTRALA", $"{metod} {url} nije uspeo posle {sat.ElapsedMilliseconds} ms: {poruka}");
		}

		public async Task<Response> GetStatus(string apiUrl)
		{
			var httpClient = new HttpClient();
			var sat = System.Diagnostics.Stopwatch.StartNew();
			Response lp = new Response();
			HttpResponseMessage response;

			ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };

			httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
			try
			{
				response = await httpClient.GetAsync(apiUrl);
				string content = await response.Content.ReadAsStringAsync();
				JsonConvert.PopulateObject(content, lp);
			}
			catch (Exception ex)
			{
				lp.Status = "Error";
				lp.Message = ex.Message;
				LogGreske("GET", apiUrl, sat, ex.Message);
			}

			return lp;
		}

		public async Task<Response> GetAPI(string apiUrl)
		{
			var httpClient = new HttpClient();
			var sat = System.Diagnostics.Stopwatch.StartNew();
			Response lp = new Response();
			HttpResponseMessage response;

			ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };

			httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
			try
			{
				response = await httpClient.GetAsync(apiUrl);
				string content = await response.Content.ReadAsStringAsync();
				JsonConvert.PopulateObject(content, lp);
			}
			catch (Exception ex)
			{
				lp.Status = "Error";
				lp.Message = ex.Message;
				LogGreske("GET", apiUrl, sat, ex.Message);
			}

			return lp;
		}

		public async Task<string?> PreuzmiSkriptAsync(string url)
		{
			using (HttpClient client = new HttpClient())
			{
				try
				{
					var response = await client.GetAsync(url);

					if (!response.IsSuccessStatusCode)
						return null;

					return await response.Content.ReadAsStringAsync();
				}
				catch (Exception ex)
				{
					Console.WriteLine("Greška: " + ex.Message);
					return null;
				}
			}
		}

		public async Task<ScriptResponse> GetScript(string apiUrl)
		{
			var httpClient = new HttpClient();
			var sat = System.Diagnostics.Stopwatch.StartNew();
			ScriptResponse lp = new ScriptResponse();
			HttpResponseMessage response;

			ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };

			httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
			try
			{
				response = await httpClient.GetAsync(apiUrl);
				string content = await response.Content.ReadAsStringAsync();
				JsonConvert.PopulateObject(content, lp);
			}
			catch (Exception ex)
			{
				lp.Name = "Error";
				lp.Script = ex.Message;
				LogGreske("GET", apiUrl, sat, ex.Message);
			}

			return lp;
		}
	}
}
