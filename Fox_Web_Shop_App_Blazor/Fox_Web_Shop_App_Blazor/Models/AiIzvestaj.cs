using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Fox_Web_Shop_App_Blazor.Models
{
	/// <summary>Sačuvan AI izveštaj korisnika (tabela AiIzvestaji u bazi ChainShop, skripta Sql/AiIzvestaji.sql).</summary>
	[Table("AiIzvestaji")]
	public class AiIzvestaj
	{
		[Key]
		public int Id { get; set; }

		/// <summary>Šifra vlasnika (SifarnikVlasnika.Sifra); administrator ima KorisnikClaims.AdministratorId.</summary>
		public int Korisnik { get; set; }

		public string Naziv { get; set; } = "";

		/// <summary>Pitanje iz kog je upit nastao; koristi se kad upit treba ponovo napraviti preko AI.</summary>
		public string Pitanje { get; set; } = "";

		/// <summary>SQL koji je AI napravio i koji je uspešno izvršen.</summary>
		public string Upit { get; set; } = "";

		public DateTime Kreiran { get; set; }
		public DateTime? PoslednjePokretanje { get; set; }
		public int BrojPokretanja { get; set; }
	}
}
