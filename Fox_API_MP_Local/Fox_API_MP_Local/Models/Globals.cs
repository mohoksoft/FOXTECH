using System.Globalization;
using System.Net.NetworkInformation;

namespace Fox_API_MP_Local.Models
{
	public class Globals
	{
		public string? InternetOK { get; set; } = "OK";

		public static SetovanjaZaProdavnicu setZaProdavnicu { get; set; } = new SetovanjaZaProdavnicu();
		public static int VremeBekapaMinuti { get; set;} = 10;
		public static string TekucaVerzijaAplikacije { get; set; } = "9.4.1";	
		public static string KonekcijaAPI { get; set; } = string.Empty;
		public static int TekuciBrojPopisa { get; set; } = 0;	
		public static DateTime _lastExecutionDate {  get; set; } = DateTime.MinValue;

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
				"dd.MM.yyyy h:mm:ss tt",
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
				"dd-MMM-yy HH:mm:ss",
				"dd-MMM-yy",
				"dd-MMM-yy."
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
				"dd.MM.yyyy h:mm:ss tt",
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
				"dd-MMM-yy HH:mm:ss",
				"dd-MMM-yy",
				"dd-MMM-yy."
			};

			if (DateTime.TryParseExact(input, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime result))
			{
				return result.Date;
			}

			throw new Exception($"Neispravan format datuma: {input}");
		}

		public static string DajKonekcijuZaGlavnuBazu()
		{
			string srv = NazivServera();
			string resp = "Data Source=" + srv + ";Initial Catalog=FOXTECH_MP;TrustServerCertificate=True;Persist Security Info=True;User ID=fox;Password=TakiTasa032;MultipleActiveResultSets=True";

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

		public static string DajPrometHtml(List<Promet> promet,string datum)
		{
			if (promet == null) throw new ArgumentNullException(nameof(promet));


			string html = $@"
    <html>
    <head>
      <meta charset='UTF-8'>
      <style>
        body {{ font-family: Arial, Helvetica, sans-serif; background-color: #f4f4f4; }}
        .container {{ width: 600px; margin: 20px auto; background-color: #ffffff; padding: 20px; border-radius: 8px; }}
        .header {{ text-align: center; background-color: #2c3e50; padding: 15px; border-radius: 8px 8px 0 0; }}
        .header img {{ max-width: 150px; height: auto; display: block; margin: 0 auto 10px; }}
        .header h2 {{ color: #ffffff; margin: 0; font-size: 22px; }}
        .info p {{ margin: 5px 0; font-size: 14px; color: #333333; }}
        table {{ width: 100%; border-collapse: collapse; margin-top: 15px; }}
        th, td {{ border: 1px solid #ccc; padding: 8px; font-size: 14px; }}
        th {{ background-color: #ecf0f1; }}
        td.right {{ text-align: right; }}
        tfoot td {{ font-weight: bold; }}
        .footer {{ margin-top: 20px; font-size: 12px; color: #7f8c8d; text-align: center; }}
      </style>
    </head>
    <body>
      <div class='container'>
        <!-- HEADER -->


        <!-- INFO -->
        <div class='info'>
          <p><b>Dnevni promet za datum:</b> {datum:dd.MM.yyyy}</p>
        </div>

        <!-- TABELA STAVKI -->
        <table>
          <thead>
            <tr>
              <th>Kasa</th>
              <th>- fiskalizovano</th>
              <th>fiskalizovano</th>
              <th>Ukupno za kasu</th>
            </tr>
          </thead>
          <tbody>";

			if (promet != null)
			{
				foreach (var stavka in promet)
				{
					html += $@"
            <tr>
              <td>{stavka.Kasa}</td>
              <td class='right'>{stavka.ZbirNeFiskalizovano}</td>
              <td class='right'>{stavka.ZbirFiskalizovano}</td>
              <td class='right'>{stavka.UkupnoZaKasu}</td>
            </tr>";
				}
			}

			html += $@"
          </tbody>
          <tfoot>
            <tr>

            </tr>
          </tfoot>
        </table>

        <div class='footer'>
          © {DateTime.Now.Year} Mohok API servisi
        </div>
      </div>
    </body>
    </html>";

			return html;
		}

		public static string DajPrometZaKnjigovodjuHtml(string datum)
		{
			string html = $@"<html>
<head>
  <meta charset='UTF-8'>
  <style>
    body {{ font-family: Arial, Helvetica, sans-serif; background-color: #f4f4f4; }}
    .container {{ width: 600px; margin: 20px auto; background-color: #ffffff; padding: 20px; border-radius: 8px; }}
    .header {{ text-align: center; background-color: #2c3e50; padding: 15px; border-radius: 8px 8px 0 0; }}
    .header img {{ max-width: 150px; height: auto; display: block; margin: 0 auto 10px; }}
    .header h2 {{ color: #ffffff; margin: 0; font-size: 22px; }}
    .info p {{ margin: 5px 0; font-size: 14px; color: #333333; }}
    table {{ width: 100%; border-collapse: collapse; margin-top: 15px; }}
    th, td {{ border: 1px solid #ccc; padding: 8px; font-size: 14px; }}
    th {{ background-color: #ecf0f1; }}
    td.right {{ text-align: right; }}
    tfoot td {{ font-weight: bold; }}
    .footer {{ margin-top: 20px; font-size: 12px; color: #7f8c8d; text-align: center; }}
  </style>
</head>
<body>
  <div class='container'>
    <!-- HEADER -->


    <!-- INFO -->
    <div class='info'>
      <p><b>Dnevni promet za datum:</b> {datum:dd.MM.yyyy}</p>
	  <p><b>Excel tabela nalazi se u prilogu.</p>
    </div>


    <div class='footer'>
      © {DateTime.Now.Year} Mohok API servisi
    </div>
  </div>
</body>
</html>";

			return html;
		}
	}
}
