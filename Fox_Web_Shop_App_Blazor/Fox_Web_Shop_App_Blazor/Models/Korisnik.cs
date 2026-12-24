using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Fox_Web_Shop_App_Blazor.Models
{
	/// <summary>Vlasnik lanca prodavnica (tabela SifarnikVlasnika u bazi ChainShop).</summary>
	[Table("SifarnikVlasnika")]
	public class Korisnik
	{
		[Key]
		public int Sifra { get; set; }
		public string? Naziv { get; set; }

		/// <summary>Heš lozinke (ASP.NET Core PasswordHasher). Stari zapisi u čistom tekstu se automatski prevode pri prvoj prijavi.</summary>
		public string? Lozinka { get; set; }
	}
}
