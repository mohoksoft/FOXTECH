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

			return resp;
		}

		public async Task<Response> GetStatus(string apiUrl)
		{
			var httpClient = new HttpClient();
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
			}

			return lp;
		}

		public async Task<Response> GetAPI(string apiUrl)
		{
			var httpClient = new HttpClient();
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
			}

			return lp;
		}
	}
}
