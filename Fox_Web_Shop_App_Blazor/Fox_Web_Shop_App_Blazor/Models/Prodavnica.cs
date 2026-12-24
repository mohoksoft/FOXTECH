using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Fox_Web_Shop_App_Blazor.Models
{
	[Table("SifarnikProdavnica")]
	public class Prodavnica
	{
		[Key]
		public int Sifra { get; set; }
		public string? Naziv { get; set; }
		public int? SifraVlasnika { get; set; }
		public string? NazivVlasnika { get; set; }
		public string? IPAdresaWEBServera { get; set; }
		public string? Mesto { get; set; }
		public string? Adresa { get; set; }
		public string? PIB { get; set; }
		public string? MaticniBroj { get; set; }

		/// <summary>Naziv SQL baze prodavnice na istom serveru.</summary>
		public string? NazivBaze { get; set; }
	}
}
