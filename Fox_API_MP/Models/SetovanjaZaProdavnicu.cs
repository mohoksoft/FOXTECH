namespace Fox_API_MP.Models
{
	public class SetovanjaZaProdavnicu
	{
		public int Prodavnica { get; set; }
		public string? NazivProdavnice { get; set; }
		public int SifraVlasnika { get; set; }
		public string? NazivVlasnika { get; set; }
		public string? IpAdresaWEBServera { get; set; }
		public string? Mesto { get; set; }
		public string? Adresa { get; set; }
		public string? Pib { get; set; }
		public string? MaticniBroj { get; set; }
		public string? NazivBaze { get; set; }
	}

	public class Kasa
	{
		public int Prodavnica { get; set; }	
		public int Sifra { get; set; }
		public string? Naziv { get; set; }
		public string? Lozinka { get; set; }
		public bool Pasivan { get; set; } = false;
	}

	public class Prodavnica
	{
		public int Sifra { get; set; }
		public string? Naziv { get; set; }
		public bool Pasivan { get; set; }
	}

	public class Vlasnik
	{
		public int Sifra { get; set; }
		public string? Naziv { get; set; }
		public string? Adresa { get; set; }
		public string? Mesto { get; set; }
	}
}
