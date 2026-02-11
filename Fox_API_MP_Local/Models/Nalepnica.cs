using Newtonsoft.Json.Linq;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Fox_API_MP_Local.Models
{
	public class Nalepnica
	{
		public int Broj { get; set; }
		public string? Datum { get; set; }
		public int Sifra { get; set; }
		public string? NazivSrpski { get; set; }
		public string? NazivKineski { get; set; }
		public decimal Cena { get; set; }
		public decimal KolicinaZaStampu { get; set; }
		public decimal KolicinaUlaz { get; set; }
		public string? Lokacija { get; set; }
		public string? Vreme { get; set; }
		public int Prodavnica { get; set; }
		public string? UserName { get; set; }

	}

	public class NalepnicaBekap
	{
		public int Broj { get; set; }
		public string? Datum { get; set; }
		public int Sifra { get; set; }
		public string? NazivSrpski { get; set; }
		public string? NazivKineski { get; set; }
		public decimal Cena { get; set; }
		public decimal KolicinaZaStampu { get; set; }
		public decimal KolicinaUlaz { get; set; }
		public string? Lokacija { get; set; }
		public string? Vreme { get; set; }
		public int Prodavnica { get; set; }
		public bool Bekap { get; set; }

	}

}
