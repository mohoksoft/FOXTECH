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
	}
}
