using System.Globalization;
using System.Net.NetworkInformation;

namespace Fox_API_MP.Models
{
	public class Globals
	{
		public string? InternetOK { get; set; } = "OK";

		public static SetovanjaZaProdavnicu setZaProdavnicu { get; set; } = new SetovanjaZaProdavnicu();
		public static int VremeBekapaMinuti { get; set;} = 20;
		public static string TekucaVerzijaAplikacije { get; set; } = "8.0.4";	
		public static string KonekcijaAPI { get; set; } = string.Empty;
		public static int TekuciBrojPopisa { get; set; } = 0;	

		public static string NazivServera()
		{
			string resp = "MOHOK-NINO\\SQLEXPRESS";

			if (Environment.MachineName == "MOHOK-SERVER")
			{
				resp = "MOHOK-SERVER\\MOHOKSQL";
			}
			else
			{
				resp = Environment.MachineName + "\\SQLEXPRESS";
			}

			return resp;
		}

		public static string DajKonekcijuZaGlavnuBazu()
		{
			string srv = NazivServera();
			string resp = "Data Source=" + srv + ";Initial Catalog=ChainShop;TrustServerCertificate=True;Persist Security Info=True;User ID=fox;Password=TakiTasa032;MultipleActiveResultSets=True";

			return resp;
		}

		public static string DajKonekcijuZaBazuProdavnice(string nazivbaze)
		{
			string srv = NazivServera();
			string resp = "Data Source=" + srv + ";Initial Catalog=" + nazivbaze + ";TrustServerCertificate=True;Persist Security Info=True;User ID=fox;Password=TakiTasa032;MultipleActiveResultSets=True";

			return resp;
		}

		public static async Task<bool> PingHostAsync(string host, int timeout = 1000)
		{
			try
			{
				using var ping = new Ping();
				var reply = await ping.SendPingAsync(host, timeout);
				return reply.Status == IPStatus.Success;
			}
			catch
			{
				return false;
			}
		}

		public static string ParseDatumString(string input)
		{
			string[] formats =
			{
				"dd.MM.yyyy HH:mm:ss",
				"dd.MM.yyyy. HH:mm:ss",
				"dd.MM.yyyy HH:mm:ss tt",
				"dd.MM.yyyy. HH:mm:ss tt",
				"dd.MM.yyyy hh:mm:ss tt",
				"dd.MM.yyyy. hh:mm:ss tt",
				"dd.MM.yyyy. h:mm:ss tt",
				"dd.MM.yyyy. h:m:ss tt",
				"MM.dd.yyyy HH:mm:ss",
				"MM.dd.yyyy. HH:mm:ss",
				"MM.dd.yyyy HH:mm:ss tt",
				"MM.dd.yyyy. HH:mm:ss tt",
				"MM.dd.yyyy hh:mm:ss tt",
				"MM.dd.yyyy. hh:mm:ss tt",
				"dd.MM.yyyy",
				"dd.MM.yyyy.",
				"d.M.yy",
				"d.M.yy.",
				"MM.dd.yyyy",
				"M.d.yy",
				"yyyy-MM-dd",
				"dd-MM-yyyy",
				"dd/MM/yyyy",
				"d/M/yy",
				"MM/dd/yyyy",
				"M/d/yy",
				"dd-MMM-yyyy",
				"dd-MMM-yyyy.",
				"dd-MMM-yy HH:mm:ss"
			};

			if (DateTime.TryParseExact(input, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime result))
			{
				string datum = result.Date.ToString("yyyy-MM-dd");
				return datum;
			}

			throw new Exception($"Neispravan format datuma: {input}");
		}

		public static DateTime ParseDatumDate(string input)
		{
			string[] formats =
			{
				"dd.MM.yyyy HH:mm:ss",
				"dd.MM.yyyy. HH:mm:ss",
				"dd.MM.yyyy HH:mm:ss tt",
				"dd.MM.yyyy. HH:mm:ss tt",
				"dd.MM.yyyy hh:mm:ss tt",
				"dd.MM.yyyy. hh:mm:ss tt",
				"MM.dd.yyyy HH:mm:ss",
				"MM.dd.yyyy. HH:mm:ss",
				"MM.dd.yyyy HH:mm:ss tt",
				"MM.dd.yyyy. HH:mm:ss tt",
				"MM.dd.yyyy hh:mm:ss tt",
				"MM.dd.yyyy. hh:mm:ss tt",
				"dd.MM.yyyy. h:mm:ss tt",
				"dd.MM.yyyy. h:m:ss tt",
				"dd.MM.yyyy",
				"dd.MM.yyyy.",
				"d.M.yy",
				"d.M.yy.",
				"MM.dd.yyyy",
				"M.d.yy",
				"yyyy-MM-dd",
				"dd-MM-yyyy",
				"dd/MM/yyyy",
				"d/M/yy",
				"MM/dd/yyyy",
				"M/d/yy",
				"dd-MMM-yyyy",
				"dd-MMM-yyyy.",
				"dd-MMM-yy HH:mm:ss"
			};

			if (DateTime.TryParseExact(input, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime result))
			{
				return result.Date;
			}

			throw new Exception($"Neispravan format datuma: {input}");
		}
	}
}
